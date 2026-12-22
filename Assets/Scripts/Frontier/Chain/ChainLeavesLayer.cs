using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The leaves of the tree: one for each billion dollars a year that stays with a thing as pay, profit and wear. A thing keeps the
    /// places of its leaves from year to year, so one mesh holds them all and going to another year only adds some and drops some.
    /// Why/ChLeaf puts them where their thing is this moment; Why/ChHull is the cut body they stand on, Why/ChGleam the soft light
    /// behind them, Why/ChStalk what holds them, for whoever comes near; Why/ChHollow is the faint body of a crowd without leaves.
    /// </summary>
    public sealed class ChainLeavesLayer : GraphLayer
    {
        public override int Order => 71;

        /// <summary>So many leaves one stands for where few can be drawn; it is as much larger, so that the crown looks the same.</summary>
        internal static int Few => SystemInfo.deviceType == DeviceType.Handheld ? 3 : 1;

        /// <summary>A corner of a leaf, as Why/ChLeaf reads it.</summary>
        [StructLayout(LayoutKind.Sequential)]
        struct Corner
        {
            public ushort X, Y, Z, W;
            public sbyte OutX, OutY, OutZ, Sky;
            public float Of, Before;
            public ushort High, Near, Chance, Lamp;
        }

        static readonly VertexAttributeDescriptor[] CornerIs =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float16, 4),
            new VertexAttributeDescriptor(VertexAttribute.Normal, VertexAttributeFormat.SNorm8, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.UNorm16, 4)
        };

        /// <summary>What a mesh of whole lobes is made from.</summary>
        sealed class Lobes
        {
            public readonly List<Vector3> At = new List<Vector3>(), Way = new List<Vector3>();
            public readonly List<Vector4> Of = new List<Vector4>(), Rank = new List<Vector4>();
            public readonly List<int> Index = new List<int>();
        }

        static readonly int CrownId = Shader.PropertyToID("_ChCrown");

        ChainNet net;
        int few;
        Corner[] today, before;
        Lobes hollow, gleam;
        ChainHull hull;
        MeshRenderer others, stalks, otherStalks;
        ChainLeafFate fate;
        int[] room;
        float leaf = 1, gold = 1;
        int told = -1;

        // ---- the leaves of a thing, the same for everyone who draws something of it

        static ChainPad[] pads, crowds;
        static ChainNet padsOf;
        static readonly object gate = new object();

        /// <summary>The leaves of a thing, as many as it has in the year in which it has most; null: it has none. Any thread.</summary>
        internal static ChainPad PadOf(ChainNet net, int node)
        {
            ChainPad[] all;
            lock (gate)
            {
                if (padsOf != net) (pads, crowds, padsOf) = (new ChainPad[net.Nodes.Count], new ChainPad[net.Nodes.Count], net);
                all = pads;
            }

            if (all[node] != null) return all[node];
            double most = 0;
            foreach (ChainNet.Moment m in net.Moments)
            {
                if (m.Facts[node] != null) most = Math.Max(most, ChainTreeLaw.Leaves(m.Facts[node]));
            }

            return most <= 0 ? null : all[node] = new ChainPad(node, Mathf.CeilToInt((float)most), InGround(net, node));
        }

        /// <summary>The people of a thing that has no leaves of its own stand together like one: a light for a leaf. Null: it has leaves, or nobody works there.</summary>
        internal static ChainPad CrowdOf(ChainNet net, int node)
        {
            int lights = PadOf(net, node) == null ? ChainFolkLayer.Lights(net, node) : 0;
            return lights == 0 ? null : crowds[node] ??= new ChainPad(700 + node, lights, false);
        }

        /// <summary>It comes out of the earth.</summary>
        internal static bool InGround(ChainNet net, int node)
        {
            for (int m = net.Moments.Count - 1; m >= 0; m--)
            {
                if (net.Moments[m].Facts[node] != null) return net.Moments[m].Facts[node].level < 1.3f;
            }

            return false;
        }

        // ---- meshes

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            few = Few;
            int nodes = net.Nodes.Count;
            Parallel.For(0, nodes, i =>
            {
                if (PadOf(net, i) == null) CrowdOf(net, i);
            });
            room = new int[nodes];
            for (int i = 0; i < nodes; i++) room[i] = Room(PadOf(net, i));
            Parallel.Invoke(Leaves, () => hollow = Hollows(), () => gleam = Gleams(), () => hull = Hulls());
        }

        /// <summary>The leaves there are today, and apart from them those that only other years have.</summary>
        void Leaves()
        {
            ChainNet.Node[] facts = net.Moments[net.Moments.Count - 1].Facts;
            int[] first = new int[facts.Length + 1], then = new int[facts.Length + 1];
            for (int i = 0; i < facts.Length; i++)
            {
                int all = Room(PadOf(net, i)), now = facts[i] != null ? Mathf.Min(all, Mathf.CeilToInt((float)ChainTreeLaw.Leaves(facts[i]) / few)) : 0;
                first[i + 1] = first[i] + now;
                then[i + 1] = then[i] + all - now;
            }

            today = new Corner[3 * first[facts.Length]];
            before = new Corner[3 * then[facts.Length]];
            Parallel.For(0, facts.Length, i =>
            {
                ChainPad pad = PadOf(net, i);
                int all = Room(pad), now = first[i + 1] - first[i];
                System.Random chance = new System.Random(800 + i);
                for (int j = 0; j < all; j++)
                {
                    Vector2 light = pad.Light(pad.At[j], pad.Out[j], pad.On[j]);
                    Corner c = new Corner
                    {
                        X = Mathf.FloatToHalf(pad.At[j].x), Y = Mathf.FloatToHalf(pad.At[j].y), Z = Mathf.FloatToHalf(pad.At[j].z),
                        OutX = Signed(pad.Out[j].x), OutY = Signed(pad.Out[j].y), OutZ = Signed(pad.Out[j].z), Sky = Signed(light.x),
                        W = Mathf.FloatToHalf((pad.At[j] - pad.Lobe[pad.On[j]]).magnitude),
                        Before = j, High = Part(pad.High[j]), Near = Part(pad.Near[j]), Chance = Part((float)chance.NextDouble()), Lamp = Part(light.y)
                    };
                    Corner[] to = j < now ? today : before;
                    int at = 3 * (j < now ? first[i] + j : then[i] + j - now);
                    for (int k = 0; k < 3; k++)
                    {
                        c.Of = 4 * i + k;
                        to[at + k] = c;
                    }
                }
            });
        }

        int Room(ChainPad pad) => pad == null ? 0 : (pad.At.Length + few - 1) / few;

        static sbyte Signed(float v) => (sbyte)Mathf.RoundToInt(127 * Mathf.Clamp(v, -1, 1));

        static ushort Part(float v) => (ushort)Mathf.RoundToInt(65535 * Mathf.Clamp01(v));

        /// <summary>A cut dome under the leaves of every thing.</summary>
        ChainHull Hulls()
        {
            ChainHull all = new ChainHull();
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                ChainPad pad = PadOf(net, i);
                if (pad != null) all.Add(i, pad, InGround(net, i));
            }

            return all;
        }

        /// <summary>A faint body in every crowd of people that has no leaves, a ball for each of its lobes.</summary>
        Lobes Hollows()
        {
            (Vector3[] ball, int[] faces) = Ball(few > 1 ? 0 : 1);
            Lobes g = new Lobes();
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                if (PadOf(net, i) != null) continue;
                ChainPad pad = CrowdOf(net, i);
                bool ground = InGround(net, i);
                for (int k = 0; pad != null && k < pad.Lobe.Length; k++)
                {
                    int start = g.At.Count;
                    float key = ChainMath01(i * 31 + k);
                    foreach (Vector3 d in ball)
                    {
                        // round on top and nearly flat below, as the leaves are: a lobe is an umbrella
                        Vector3 way = new Vector3(ChainPad.Broad * d.x, (!ground && d.y < 0 ? 0.30f : ChainPad.Flat) * d.y, ChainPad.Broad * d.z), at = pad.Lobe[k] + 0.84f * pad.Wide[k] * way;
                        Vector2 light = pad.Light(at, d, k), rank = pad.Ranks(at);
                        g.At.Add(pad.Lobe[k]);
                        g.Way.Add(way);
                        g.Of.Add(new Vector4(i, pad.Wide[k], pad.Lobe.Length, key));
                        g.Rank.Add(new Vector4(light.x, light.y, rank.x, rank.y));
                    }

                    foreach (int f in faces) g.Index.Add(start + f);
                }
            }

            return g;
        }

        /// <summary>A light behind every lobe.</summary>
        Lobes Gleams()
        {
            Lobes g = new Lobes();
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                ChainPad pad = PadOf(net, i);
                if (pad == null) continue;
                int m = pad.Lobe.Length;
                Vector3[] mean = new Vector3[m];
                for (int j = 0; j < pad.At.Length; j++) mean[pad.On[j]] += new Vector3(pad.High[j], pad.Near[j], 1);
                for (int k = 0; k < m; k++)
                {
                    if (mean[k].z <= 0) continue;
                    for (int c = 0; c < 3; c++)
                    {
                        g.Index.Add(g.At.Count);
                        g.At.Add(pad.Lobe[k]);
                        g.Of.Add(new Vector4(i, pad.Wide[k], c, m));
                        g.Rank.Add(new Vector4(mean[k].x / mean[k].z, mean[k].y / mean[k].z, mean[k].z / pad.At.Length, ChainMath01(i * 31 + k)));
                    }
                }
            }

            return g;
        }

        static float ChainMath01(int key) => Mathf.Repeat(key * 0.6180340f, 1);

        /// <summary>A ball of small faces: an icosahedron, each face cut in four as often as asked.</summary>
        static (Vector3[], int[]) Ball(int cuts)
        {
            float p = 0.5f * (1 + Mathf.Sqrt(5));
            List<Vector3> at = new List<Vector3>
            {
                new Vector3(-1, p, 0), new Vector3(1, p, 0), new Vector3(-1, -p, 0), new Vector3(1, -p, 0), new Vector3(0, -1, p), new Vector3(0, 1, p),
                new Vector3(0, -1, -p), new Vector3(0, 1, -p), new Vector3(p, 0, -1), new Vector3(p, 0, 1), new Vector3(-p, 0, -1), new Vector3(-p, 0, 1)
            };
            for (int i = 0; i < 12; i++) at[i] = at[i].normalized;
            List<int> face = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1
            };
            for (int c = 0; c < cuts; c++)
            {
                Dictionary<(int, int), int> middle = new Dictionary<(int, int), int>();
                int Between(int a, int b)
                {
                    (int, int) key = a < b ? (a, b) : (b, a);
                    if (middle.TryGetValue(key, out int m)) return m;
                    at.Add((at[a] + at[b]).normalized);
                    return middle[key] = at.Count - 1;
                }

                List<int> finer = new List<int>();
                for (int f = 0; f < face.Count; f += 3)
                {
                    int a = face[f], b = face[f + 1], d = face[f + 2], ab = Between(a, b), bd = Between(b, d), da = Between(d, a);
                    finer.AddRange(new[] { a, ab, da, b, bd, ab, d, da, bd, ab, bd, da });
                }

                face = finer;
            }

            // every face looks out
            for (int f = 0; f < face.Count; f += 3)
            {
                Vector3 a = at[face[f]], b = at[face[f + 1]], d = at[face[f + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, d - a), a + b + d) < 0) (face[f + 1], face[f + 2]) = (face[f + 2], face[f + 1]);
            }

            return (at.ToArray(), face.ToArray());
        }

        public override void Upload(GraphContext ctx)
        {
            if (net == null || !(ChainForm.Now is ChainTree)) return;
            transform.SetParent(ChainRoot.Transform, false);
            AddMesh("Hulls", hull.Mesh(), new Material(Shader.Find("Why/ChHull")) { name = "Chain hulls" });
            AddMesh("Hollows", MeshOf("Chain hollows", hollow), new Material(Shader.Find("Why/ChHollow")) { name = "Chain hollows" });
            Material leaf = new Material(Shader.Find("Why/ChLeaf")) { name = "Chain leaves" };
            Mesh now = MeshOf("Chain leaves", today), then = MeshOf("Chain leaves of other years", before);
            AddMesh("Leaves", now, leaf);
            others = AddMesh("Leaves of other years", then, leaf);
            Material stalk = new Material(Shader.Find("Why/ChStalk")) { name = "Chain stalks" };
            stalks = AddMesh("Stalks", now, stalk);
            otherStalks = AddMesh("Stalks of other years", then, stalk);
            AddMesh("Gleams", MeshOf("Chain gleams", gleam), new Material(Shader.Find("Why/ChGleam")) { name = "Chain gleams" });
            today = before = null;
            hollow = gleam = null;
            hull = null;
            fate = new ChainLeafFate(net, few);
            FrontierShots.Setting("crown", Look);
        }

        /// <summary>For the shot list: the camera before a crown, <c>crown=nvidia,1.2,35,5</c> (thing, distance, yaw, pitch).</summary>
        void Look(string v)
        {
            string[] part = v.Split(',');
            float Number(int i, float or) => i < part.Length ? float.Parse(part[i], CultureInfo.InvariantCulture) : or;
            ChainNet.Node of = net.Of(part[0]);
            if (of == null) Debug.LogError($"[Why] nobody knows the crown '{part[0]}'");
            else GraphRoot.Instance.Rig.SetPose(new CameraPose { Target = ChainRoot.Still(ChainGpu.Now.At[of.Index]), Distance = Number(1, 2), Yaw = Number(2, 0), Pitch = Number(3, ChainRoot.Pitch) });
        }

        static Mesh MeshOf(string name, Corner[] corners)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertexBufferParams(corners.Length, CornerIs);
            mesh.SetVertexBufferData(corners, 0, 0, corners.Length);
            int[] index = new int[corners.Length];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            mesh.UploadMeshData(true);
            return mesh;
        }

        static Mesh MeshOf(string name, Lobes g)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(g.At);
            if (g.Way.Count > 0) mesh.SetNormals(g.Way);
            mesh.SetUVs(0, g.Of);
            mesh.SetUVs(1, g.Rank);
            mesh.SetIndices(g.Index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            mesh.UploadMeshData(true);
            return mesh;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (others == null) return;
            if (ChainRoot.Shown <= 0.002f)
            {
                fate.Rest();
                return;
            }

            fate.Tick(GraphTime.Delta);
            Count();
            // leaves of other years are there while such a year is, and until the last of them has gone
            others.enabled = net.Now < net.Moments.Count - 1 || fate.Turning;
            stalks.enabled = Near(rig);
            otherStalks.enabled = stalks.enabled && others.enabled;
            (float leaf, float gold) want = Bright();
            leaf = Mathf.MoveTowards(leaf, want.leaf, 1.2f * GraphTime.Delta);
            gold = Mathf.MoveTowards(gold, want.gold, 1.2f * GraphTime.Delta);
            Shader.SetGlobalVector(CrownId, new Vector4(few, leaf, gold, ChainFolkLayer.Forward));
        }

        /// <summary>Once in every year shown: as many leaves hang on the tree as there are billions in its numbers.</summary>
        void Count()
        {
            if (told == net.Now || fate.Turning) return;
            told = net.Now;
            (double hang, double asked) = fate.Sum(room);
            if (Math.Abs(hang - asked) > 1 + 0.002 * asked) Debug.LogError($"[Why] {hang:0} leaves hang on the tree of {net.Moments[told].year}, and its numbers ask for {asked:0}");
        }

        /// <summary>The camera is so near to a crown that its leaves have stalks.</summary>
        bool Near(CameraRig rig)
        {
            if (rig.Cam == null) return false;
            ChainGpu gpu = ChainGpu.Now;
            Vector3 eye = ChainRoot.ToChain(rig.Cam.transform.position);
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                float reach = gpu.Reach[i], far = 0.18f * gpu.Leaf[i] * ChainRoot.PixelsAtOne + reach;
                if (reach > 1e-4f && (gpu.At[i] - eye).sqrMagnitude < far * far) return true;
            }

            return false;
        }

        /// <summary>How bright the leaves are, and the gold among them, beside what the question at the foot of the screen asks for.</summary>
        static (float leaf, float gold) Bright()
        {
            if (ChainState.Main != null || ChainState.Land >= 0 || ChainState.Shock != null || ChainScene.Now == Scene.Push) return (1, 1);
            switch (FrontierState.Lens)
            {
                case Lens.People: return ChainFolkLayer.Asked ? (0.20f, 0.24f) : (1, 1);
                case Lens.Money: return (0.45f, 1.25f);
                case Lens.Power:
                case Lens.Attention: return (0.50f, 0.50f);
                default: return (1, 1);
            }
        }

        void OnDestroy()
        {
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
            fate?.Clear();
        }
    }
}
