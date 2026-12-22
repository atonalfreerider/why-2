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

        /// <summary>How finely a limb is made, by how thick it is among all that are drawn, first the thickest: how many times round it, and along it.</summary>
        static readonly (int upTo, int sides, int rings)[] Fine = { (14, 40, 95), (70, 18, 64), (180, 9, 48), (ChainGpu.MostLimbs, 6, 48) },
            Coarse = { (14, 14, 36), (70, 9, 30), (150, 6, 24) };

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
        List<Vector4> of, more;
        List<int> index;

        /// <summary>A phone, or any screen as small, draws fewer places on each limb, one octave of bark and no air.</summary>
        bool small;

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            places = new List<Vector3>();
            of = new List<Vector4>();
            more = new List<Vector4>();
            index = new List<int>();
        }

        // ---- knots, twigs, roots, rings

        /// <summary>
        /// The knot of a thing, where its limbs meet, a twig for each lobe of its leaves, and the fingers of its root: many for what comes out
        /// of the earth today, a few for any other, should it stand on nothing else in some year or in some part of the tree.
        /// </summary>
        void Parts(ChainTree form, int i)
        {
            Tube(i, 0, Vector3.zero, Vector4.zero, 13, 16);
            bool earth = ChainLeavesLayer.InGround(net, i), root = earth || form.Leaves(net.Nodes[i]).w > 0.5f;
            float knot = root && ChainTree.Knots != null ? ChainTree.Knots[i] : 0;
            int fingers = root ? Mathf.Clamp(Mathf.RoundToInt(3 + 42 * knot), 3, 8) : 5;
            for (int j = 0; j < fingers; j++)
            {
                Tube(i, 2, Vector3.zero, new Vector4(j, fingers, 0, 70 + i * 13 + j), root ? 20 : 15, knot > 0.08f ? 12 : root ? 7 : 5);
                for (int b = 1; b <= (root ? 1 : 0); b++) Tube(i, 2, Vector3.zero, new Vector4(j, fingers, b, 70 + i * 13 + j + 0.31f * b), 12, knot > 0.08f ? 8 : 5);
            }

            ChainPad pad = earth ? null : ChainLeavesLayer.PadOf(net, i);
            for (int j = 0; pad != null && j < pad.Lobe.Length; j++) Tube(i, 1, pad.Lobe[j], new Vector4(j, pad.Lobe.Length, pad.Share[j], j), 8, pad.Lobe.Length > 12 ? 7 : 5);
        }

        void Tube(int node, int what, Vector3 at, Vector4 which, int rings, int sides)
        {
            if (small && what != 3) (rings, sides) = (Mathf.Max(5, 2 * rings / 3), Mathf.Max(4, 2 * sides / 3));
            int first = places.Count;
            for (int r = 0; r < rings; r++)
            {
                for (int s = 0; s <= sides; s++)
                {
                    places.Add(at);
                    of.Add(new Vector4(node, what, r / (rings - 1f), s / (float)sides));
                    more.Add(which);
                }
            }

            Skin(index, first, rings, sides);
        }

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
            for (int j = 0; j < ChainSap.Rings; j++) Tube(j, 3, Vector3.zero, Vector4.zero, 25, 8);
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
            of = more = null;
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
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            made.Add(mesh);
            AddMesh(name, mesh, material);
            places.Clear();
            of.Clear();
            more.Clear();
            index.Clear();
        }

        /// <summary>Each limb is a tube with two round ends, so that none stands open wherever it ends.</summary>
        void Limbs()
        {
            int slot = 0;
            foreach ((int upTo, int sides, int rings) in small ? Coarse : Fine)
            {
                int round = sides > 12 ? 3 : 1;
                for (; slot < upTo; slot++)
                {
                    int first = places.Count, all = rings + 2 * round;
                    for (int r = 0; r < all; r++)
                    {
                        float along = r < round ? (r - round) / (float)round : r >= rings + round ? 1 + (r - rings - round + 1f) / round : (r - round) / (rings - 1f);
                        for (int s = 0; s <= sides; s++) places.Add(new Vector3(slot, along, s / (float)sides));
                    }

                    Skin(index, first, all, sides);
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
        /// The ground as on the clock, a green line on a red one, and under it the rock, cut open: a few layers and loose grain, all of it
        /// gone toward both sides and toward the deep.
        /// </summary>
        void Soil()
        {
            System.Random chance = new System.Random(51);
            float One() => (float)chance.NextDouble();
            float Off() => 2 * One() - 1;
            List<Vector3> at = new List<Vector3>();
            List<Vector4> corner = new List<Vector4>(), light = new List<Vector4>();
            List<int> tri = new List<int>();
            void Grain(float y, float z, Color c, float b, float px, float units)
            {
                float x = Off(), luck = One();
                x *= Mathf.Pow(Mathf.Abs(x), 0.2f);
                for (int k = 0; k < 3; k++)
                {
                    tri.Add(at.Count);
                    at.Add(new Vector3(x, y, z));
                    corner.Add(new Vector4(k == 1 ? 3 : -1, k == 2 ? 3 : -1, px, units));
                    light.Add(new Vector4(c.r * b, c.g * b, c.b * b, luck));
                }
            }

            int part = small ? 3 : 1;
            for (int tier = 1; tier >= 0; tier--)
            {
                for (int i = 0; i < 5200 / part; i++)
                {
                    float z = 0.9f * Off();
                    Grain((tier == 1 ? 0.022f : -0.040f) + 0.005f * Off(), 0.18f * z, tier == 1 ? GraphStyle.Life : GraphStyle.Matter, (tier == 1 ? 0.48f : 0.66f) * Mathf.Exp(-z * z / 0.3f) * Mathf.Pow(One(), 1.2f), 0.65f, 0.0022f);
                }
            }

            float deep = 0.05f;
            for (int layer = 0; layer < 7; layer++)
            {
                deep += 0.10f + 0.035f * layer;
                for (int i = 0; i < (1300 - 110 * layer) / part; i++) Grain(-deep + (0.006f + 0.004f * layer) * Off() * One(), 0.35f + 0.05f * Off(), GraphStyle.Matter, 0.38f * Mathf.Exp(-1.3f * deep) * Mathf.Pow(One(), 1.1f), 0.65f, 0.0022f);
            }

            for (int i = 0; i < 3600 / part; i++)
            {
                float d = 1.4f * Mathf.Pow(One(), 1.3f);
                Grain(-0.07f - d, Mathf.Lerp(-1, 1.6f, One()), GraphStyle.Matter, 0.15f * Mathf.Exp(-0.9f * d) * One(), 0.65f, 0.0022f);
            }

            Mesh mesh = new Mesh { name = "Chain soil", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, light);
            mesh.SetIndices(tri, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            made.Add(mesh);
            soil = new Material(Shader.Find("Why/ChGrain")) { name = "Chain soil" };
            soil.EnableKeyword("CH_SOIL");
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
            behind.EnableKeyword("CH_BEHIND");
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
