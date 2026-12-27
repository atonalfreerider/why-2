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
    /// The plates of the tree: one for each billion dollars a year that stays with a thing as pay, profit and wear (in the names here a
    /// "leaf"). A thing keeps the places of its plates from year to year, so one mesh holds them all and going to another year only adds
    /// some at the rim and drops some. Why/ChLeaf lays them into the shell of their thing as it stands this moment (ChainPad.cs).
    /// </summary>
    public sealed class ChainLeavesLayer : GraphLayer
    {
        public override int Order => 71;

        /// <summary>So many billions one plate stands for where few can be drawn; it is as much larger, so that the crown looks the same.</summary>
        internal static int Few => SystemInfo.deviceType == DeviceType.Handheld ? 3 : 1;

        /// <summary>A corner of a plate, as Why/ChLeaf reads it: its place in the mosaic and a chance of its own.</summary>
        [StructLayout(LayoutKind.Sequential)]
        internal struct Corner
        {
            public Vector2 Cell;
            public float Chance, Of, Before;
        }

        internal static readonly VertexAttributeDescriptor[] CornerIs =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 2)
        };

        static readonly int CrownId = Shader.PropertyToID("_ChCrown");

        ChainNet net;
        int few;
        Corner[] today, before;
        MeshRenderer others;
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

            return most <= 0 ? null : all[node] = new ChainPad(node, Mathf.CeilToInt((float)most / Few), InGround(net, node));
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
            Leaves();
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
                    Corner c = new Corner { Cell = pad.Cell[j], Before = j, Chance = (float)chance.NextDouble() };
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

        static int Room(ChainPad pad) => pad == null ? 0 : pad.At.Length;

        public override void Upload(GraphContext ctx)
        {
            if (net == null || !(ChainForm.Now is ChainTree)) return;
            transform.SetParent(ChainRoot.Transform, false);
            Material plate = new Material(Shader.Find("Why/ChLeaf")) { name = "Chain plates" };
            AddMesh("Leaves", MeshOf("Chain plates", today), plate);
            others = AddMesh("Leaves of other years", MeshOf("Chain plates of other years", before), plate);
            today = before = null;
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
            if (Math.Abs(hang - asked) > 1 + 0.002 * asked) Debug.LogError($"[Why] {hang:0} plates hang on the tree of {net.Moments[told].year}, and its numbers ask for {asked:0}");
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
