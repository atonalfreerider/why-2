using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The wood of the tree: limbs with the sap that falls in them, knots, twigs and roots, the goods that climb along them, rings of
    /// steel where a state can close the way, the ground it stands in and a trace of light behind it. The meshes only say which limb,
    /// how far along and how far round; Why/ChWood and Why/ChSap find the place each frame, so wood grows, bends into another year and
    /// gathers round what is picked without being built again.
    /// </summary>
    public sealed class ChainWoodLayer : GraphLayer
    {
        public override int Order => 70;

        /// <summary>How a limb is cut, by how thick it is among all that are drawn, first the thickest: how many long faces, and how many straight pieces.</summary>
        static readonly (int upTo, int faces, int pieces)[] Fine = { (14, 8, 14), (70, 8, 11), (180, 6, 9), (ChainGpu.MostLimbs, 6, 8) },
            Coarse = { (14, 8, 11), (70, 6, 8), (150, 6, 6) };

        /// <summary>How many goods climb along one limb at most, and how many limbs, the thickest first, have air beside them and goods.</summary>
        const int Goods = 24, Airy = 240;

        static readonly int RingId = Shader.PropertyToID("_ChRing"), BroadId = Shader.PropertyToID("_Broad");

        readonly Vector4[] ring = new Vector4[ChainSap.Rings + 1];
        readonly List<Mesh> made = new List<Mesh>();
        ChainNet net;
        ChainSap sap;
        int laid = -1;
        float reach, broad;
        Material part, soil;
        List<Vector3> places;
        List<Vector4> of, more, cut, on;
        List<int> index;

        /// <summary>A phone, or any screen as small, cuts each limb into fewer pieces and draws no air.</summary>
        bool small;

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            places = new List<Vector3>();
            of = new List<Vector4>();
            more = new List<Vector4>();
            cut = new List<Vector4>();
            on = new List<Vector4>();
            index = new List<int>();
        }

        // ---- knots, twigs, roots, rings

        /// <summary>
        /// The knot of a thing, where its limbs meet, the limbs into which that parts under its plates, and the fingers of its root: many for what
        /// comes out of the earth today, a few for any other, should it stand on nothing else in some year or in some part of the tree.
        /// </summary>
        void Parts(ChainTree form, int i)
        {
            Tube(i, 0, Vector3.zero, Vector4.zero, 5, 6);
            bool earth = ChainLeavesLayer.InGround(net, i), root = earth || form.Leaves(net.Nodes[i]).w > 0.5f;
            float knot = root && ChainTree.Knots != null ? ChainTree.Knots[i] : 0;
            int fingers = root ? Mathf.Clamp(Mathf.RoundToInt(3 + 42 * knot), 3, 8) : 5;
            for (int j = 0; j < fingers; j++)
            {
                Tube(i, 2, Vector3.zero, new Vector4(j, fingers, 0, 70 + i * 13 + j), root ? 9 : 7, knot > 0.08f ? 6 : root ? 5 : 4);
                for (int b = 1; b <= (root ? 1 : 0); b++) Tube(i, 2, Vector3.zero, new Vector4(j, fingers, b, 70 + i * 13 + j + 0.31f * b), 6, knot > 0.08f ? 5 : 4);
            }

            ChainPad pad = earth ? null : ChainLeavesLayer.PadOf(net, i);
            for (int j = 0; pad != null && j < pad.Limbs.Length; j++) Tube(i, 1, pad.Limbs[j].To, new Vector4(j, pad.Limbs.Length, pad.Limbs[j].Share, j), 3, 5, pad.Limbs[j].On);
        }

        /// <summary>A small body of flat faces along a way: rings times round it, each face two triangles of its own.</summary>
        void Tube(int node, int what, Vector3 at, Vector4 which, int rings, int sides, Vector4 from = default)
        {
            for (int r = 0; r < rings - 1; r++)
            {
                for (int k = 0; k < sides; k++)
                {
                    for (int code = 0; code < 6; code++)
                    {
                        Corner(code, out int a, out int b);
                        index.Add(places.Count);
                        places.Add(at);
                        of.Add(new Vector4(node, what, (r + b) / (rings - 1f), (k + a) / (float)sides));
                        more.Add(which);
                        cut.Add(new Vector4(k, sides, code, r));
                        on.Add(from);
                    }
                }
            }
        }

        /// <summary>Which side of its face (0, 1) and which end a corner is, as ChCorner in WhyChain.hlsl has them.</summary>
        internal static void Corner(int code, out int a, out int b)
        {
            int tri = code / 3, c = code % 3;
            a = tri == 0 ? (c == 1 ? 1 : 0) : (c == 2 ? 0 : 1);
            b = tri == 0 ? (c == 2 ? 1 : 0) : (c == 0 ? 0 : 1);
        }

        /// <summary>A grid of places, rings by sides, into triangles.</summary>
        static void Skin(List<int> index, int first, int rings, int sides)
        {
            for (int r = 0; r < rings - 1; r++)
            {
                for (int s = 0; s < sides; s++)
                {
                    int a = first + r * (sides + 1) + s, b = a + sides + 1;
                    index.Add(a);
                    index.Add(b);
                    index.Add(a + 1);
                    index.Add(a + 1);
                    index.Add(b);
                    index.Add(b + 1);
                }
            }
        }

        // ---- meshes

        public override void Upload(GraphContext ctx)
        {
            if (net == null || !(ChainForm.Now is ChainTree form)) return;
            transform.SetParent(ChainRoot.Transform, false);
            small = SystemInfo.deviceType == DeviceType.Handheld || Mathf.Min(Display.main.systemWidth, Display.main.systemHeight) < 720;
            sap = new ChainSap(net);
            for (int i = 0; i < net.Nodes.Count; i++) Parts(form, i);
            for (int j = 0; j < ChainSap.Rings; j++) Tube(j, 3, Vector3.zero, Vector4.zero, 11, 4);
            part = Wood("Chain knots, twigs and roots");
            part.EnableKeyword("CH_PARTS");
            Add("Knots, twigs and roots", part);
            Limbs();
            Add("Limbs", Wood("Chain limbs"));
            if (!small)
            {
                Air();
                Add("Air", new Material(Shader.Find("Why/ChSap")) { name = "Chain air" });
            }

            Climbers();
            Material goods = new Material(Shader.Find("Why/ChSap")) { name = "Chain goods" };
            goods.EnableKeyword("CH_GOODS");
            Add("Goods", goods);
            places = null;
            of = more = cut = on = null;
            index = null;
            Soil();
            Behind();
        }

        Material Wood(string name)
        {
            Material m = new Material(Shader.Find("Why/ChWood")) { name = name };
            if (small) m.EnableKeyword("CH_LITE");
            return m;
        }

        /// <summary>Makes a mesh of what has been written down, and begins anew.</summary>
        void Add(string name, Material material)
        {
            Mesh mesh = new Mesh { name = "Chain " + name.ToLowerInvariant(), indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(places);
            if (of.Count > 0) mesh.SetUVs(0, of);
            if (more.Count > 0) mesh.SetUVs(1, more);
            if (cut.Count > 0) mesh.SetUVs(2, cut);
            if (on.Count > 0) mesh.SetUVs(3, on);
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            made.Add(mesh);
            AddMesh(name, mesh, material);
            places.Clear();
            of.Clear();
            more.Clear();
            cut.Clear();
            on.Clear();
            index.Clear();
        }

        /// <summary>Each limb is a row of straight pieces with flat faces and a point at both ends, so that none stands open wherever it ends.</summary>
        void Limbs()
        {
            int slot = 0;
            foreach ((int upTo, int faces, int pieces) in small ? Coarse : Fine)
            {
                for (; slot < upTo; slot++)
                {
                    for (int j = -1; j <= pieces; j++)
                    {
                        for (int k = 0; k < faces; k++)
                        {
                            for (int code = 0; code < 6; code++)
                            {
                                index.Add(places.Count);
                                places.Add(new Vector3(slot, j, k));
                                of.Add(new Vector4(code, pieces, faces, 0));
                            }
                        }
                    }
                }
            }
        }

        /// <summary>A strip on both sides of a limb.</summary>
        void Air()
        {
            for (int slot = 0; slot < Airy; slot++)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    int first = places.Count;
                    for (int r = 0; r < ChainGpu.WaySteps; r++)
                    {
                        places.Add(new Vector3(slot, r / (ChainGpu.WaySteps - 1f), side));
                        places.Add(new Vector3(slot, r / (ChainGpu.WaySteps - 1f), 2 * side));
                    }

                    Skin(index, first, ChainGpu.WaySteps, 1);
                }
            }
        }

        void Climbers()
        {
            for (int slot = 0; slot < (small ? Airy / 3 : Airy); slot++)
            {
                for (int g = 0; g < Goods; g++)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        index.Add(places.Count);
                        places.Add(new Vector3(slot, g, k));
                    }
                }
            }
        }

        // ---- the ground

        /// <summary>Half the breadth of the ground at most, on a wide screen and on an upright one, units.</summary>
        const float Broad = 6.6f, Upright = 3.2f;

        /// <summary>
        /// The ground as on the clock, green on red, and under it the rock, cut open: flat facets, a thin layer of each, and a few layers of
        /// loose slivers below, all of it gone toward both sides and toward the deep. Why/ChStrata draws it.
        /// </summary>
        void Soil()
        {
            System.Random chance = new System.Random(51);
            float One() => (float)chance.NextDouble();
            float Off() => 2 * One() - 1;
            List<Vector3> at = new List<Vector3>(), look = new List<Vector3>();
            List<Vector4> of = new List<Vector4>(), side = new List<Vector4>();
            List<int> tri = new List<int>();

            // one flat face: three corners (x from -1 to 1 over the breadth of the ground, height, depth), where it looks, how much of each side shows light
            void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 way, int tier, float bright, Vector3 lit)
            {
                way = (way + 0.55f * new Vector3(Off(), Off(), Off())).normalized;
                float own = One();
                Vector3[] p = { a, b, c };
                for (int k = 0; k < 3; k++)
                {
                    tri.Add(at.Count);
                    at.Add(p[k]);
                    look.Add(way);
                    of.Add(new Vector4(k, tier, bright, own));
                    side.Add(lit);
                }
            }

            // a band of faces along the whole breadth, point up and point down in turn; its two edges wander, the upper one lit
            void Band(int across, float y0, float y1, float z0, float z1, float rough, Vector3 way, int tier, float bright, float crest)
            {
                float[] x = new float[across + 2], upY = new float[across + 2], downY = new float[across + 2];
                for (int i = 0; i <= across + 1; i++)
                {
                    x[i] = Mathf.Clamp(-1 + 2f * (i + 0.7f * Off() * (i > 0 && i <= across ? 1 : 0)) / (across + 1), -1, 1);
                    upY[i] = y0 + 0.35f * rough * Off();
                    downY[i] = y1 + rough * Off();
                }

                x[0] = -1;
                x[across + 1] = 1;
                for (int i = 0; i <= across; i++)
                {
                    Vector3 a = new Vector3(x[i], upY[i], z0), b = new Vector3(x[i + 1], upY[i + 1], z0), c = new Vector3(x[i], downY[i], z1), d = new Vector3(x[i + 1], downY[i + 1], z1);
                    if (i % 2 == 0)
                    {
                        Face(a, b, c, way, tier, bright, new Vector3(0, 0, crest));
                        Face(b, d, c, way, tier, bright, new Vector3(0, 0, 0));
                    }
                    else
                    {
                        Face(a, b, d, way, tier, bright, new Vector3(0, 0, crest));
                        Face(a, d, c, way, tier, bright, new Vector3(0, 0, 0));
                    }
                }
            }

            int across = small ? 46 : 96;
            Vector3 front = new Vector3(0, 0.25f, -1), top = Vector3.up;
            // life: what one stands on, and its cut edge; matter under it
            Band(across, 0.028f, 0.026f, 0.10f, -0.15f, 0.004f, top, 1, 0.85f, 0);
            Band(across, 0.026f, -0.006f, -0.15f, -0.16f, 0.006f, front, 1, 1, 1);
            Band(across, -0.012f, -0.072f, -0.16f, -0.17f, 0.014f, front, 0, 1.25f, 0.8f);
            float deep = 0.06f;
            for (int layer = 0; layer < 6; layer++)
            {
                deep += 0.11f + 0.040f * layer;
                float thick = 0.022f - 0.0015f * layer;
                for (int i = 0; i < across * 2 / 3 - 6 * layer; i++)
                {
                    // slivers of a layer, with gaps: a long thin face lying in it
                    float x = Off(), half01 = 0.008f + 0.022f * One() * One(), y = -deep + 0.012f * Off();
                    x *= Mathf.Pow(Mathf.Abs(x), 0.15f);
                    Face(new Vector3(x - half01, y, 0.1f), new Vector3(x + half01, y + 0.006f * Off(), 0.1f), new Vector3(x + half01 * Off(), y - thick * (0.5f + One()), 0.1f), front, 0,
                        0.95f * Mathf.Exp(-0.8f * deep) * (0.4f + 0.6f * One()), new Vector3(0, 0, 0.6f));
                }
            }

            Mesh mesh = new Mesh { name = "Chain soil", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetNormals(look);
            mesh.SetUVs(0, of);
            mesh.SetUVs(1, side);
            mesh.SetIndices(tri, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            made.Add(mesh);
            soil = new Material(Shader.Find("Why/ChStrata")) { name = "Chain soil" };
            AddMesh("Soil", mesh, soil);
        }

        /// <summary>A trace of light in the air behind the tree.</summary>
        void Behind()
        {
            Mesh mesh = new Mesh { name = "Chain air behind" };
            Vector3 middle = new Vector3(0, 3.4f, 1.8f);
            mesh.SetVertices(new[] { middle, middle, middle });
            mesh.SetUVs(0, new[] { new Vector4(-1, -1, 8.5f, 5.5f), new Vector4(3, -1, 8.5f, 5.5f), new Vector4(-1, 3, 8.5f, 5.5f) });
            mesh.SetIndices(new[] { 0, 1, 2 }, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            made.Add(mesh);
            // before the dark beside the limbs, which lies on it too
            Material behind = new Material(Shader.Find("Why/ChGrain")) { name = "Chain air behind", renderQueue = (int)RenderQueue.Transparent - 60 };
            AddMesh("Behind", mesh, behind);
        }

        /// <summary>Half the breadth of the ground: a little more than the tree of this year reaches.</summary>
        float Reach(ChainForm form)
        {
            float far = 0;
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                if (!net.Nodes[i].Here) continue;
                ChainForm.Body b = form.Of(net.Nodes[i]);
                far = Mathf.Max(far, Mathf.Abs(b.At.x) + b.Broad);
            }

            return Mathf.Clamp(1.4f * far, 2, ChainRoot.Upright ? Upright : Broad);
        }

        // ---- each frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (sap == null || ChainGpu.Now == null || ChainRoot.Shown <= 0.002f || !(ChainForm.Now is ChainTree form)) return;
            sap.Write(form);
            for (int j = 0; j < ChainSap.Rings; j++)
            {
                bool there = j < sap.Closable.Count;
                float want = there ? 1 : 0;
                Vector4 r = ring[j];
                if (there && (int)r.x != sap.Closable[j].limb.Index && r.z > 0.02f) want = 0;
                else if (there) (r.x, r.y) = (sap.Closable[j].limb.Index, sap.Closable[j].at);
                r.z = Mathf.MoveTowards(r.z, want, 2 * GraphTime.Delta);
                ring[j] = r;
            }

            part.SetVectorArray(RingId, ring);
            if (laid != ChainRoot.Version) reach = Reach(form);
            laid = ChainRoot.Version;
            broad = broad <= 0 ? reach : Mathf.Lerp(broad, reach, 1 - Mathf.Exp(-2 * GraphTime.Delta));
            soil.SetFloat(BroadId, broad);
        }

        void OnDestroy()
        {
            sap?.Clear();
            foreach (Mesh m in made)
            {
                if (m) Destroy(m);
            }
        }
    }
}
