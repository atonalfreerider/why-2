using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The people in the tree: one light for each million at work, among the leaves of what they work at; work that has no leaves of its
    /// own is a cloud of such lights. Asked who does the work, they come forward and the leaves step back: most of the light is then
    /// at the foot of the tree, hardly any at its top. From close by a light is somebody standing there (Why/ChFolk).
    /// </summary>
    public sealed class ChainFolkLayer : GraphLayer
    {
        public override int Order => 72;

        /// <summary>People at work behind one light.</summary>
        const double Each = 1e6;

        /// <summary>Who can write, once: they are not at work there.</summary>
        static readonly HashSet<string> NotAtWork = new HashSet<string>(StringComparer.Ordinal) { "writing-and-pictures", "code" };

        static readonly int FolkId = Shader.PropertyToID("_ChFolk");

        /// <summary>Just after the lights of the crowns: the bodies of those who are near enough to be seen as people.</summary>
        const int Bodies = (int)RenderQueue.Transparent - 71;

        /// <summary>What is said while they stand in front: the line of the question itself, which else waits until something was picked.</summary>
        const string Line = "Somebody does every piece of this work.\n<b><cspace=-0.04em><color=#FFFFFF>Where would you stand?</color></cspace></b>";

        /// <summary>Somebody asked who does the work: at the first glance, which has the same question, the tree is there as a whole.</summary>
        public static bool Asked { get; internal set; }

        /// <summary>Nothing is picked, stopped or on the stage: asked for, the people come forward.</summary>
        static bool Alone => ChainState.Main == null && ChainState.Land < 0 && ChainState.Shock == null && ChainScene.Now == Scene.None;

        /// <summary>
        /// The Tree as one comes to it shows what stays, in plates of money, and answers none of the five words: none is lit until somebody
        /// asks, nor on a page or a push, which show the plates though the people were asked for. A person has words of their own.
        /// </summary>
        public static bool Unasked => !(Asked && (Alone || FrontierWalk.Running)) && FrontierState.Lens == Lens.People && ChainRoot.Shown > 0.5f && !(PersonState.Self != null && PersonRoot.Stage != null && PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving);

        /// <summary>How far the people have come forward, 0 to 1.</summary>
        public static float Forward { get; private set; }

        ChainNet net;
        Vector3[] at, way;
        Vector4[] of;
        MeshRenderer folk;
        ModeWords words;
        Func<string> leaf;
        string several, both;
        int saidOf = -1;
        bool figures;

        /// <summary>The most lights a thing has in any year. Any thread.</summary>
        internal static int Lights(ChainNet net, int node)
        {
            double most = 0;
            foreach (ChainNet.Moment m in net.Moments)
            {
                ChainNet.Node n = m.Facts[node];
                if (n != null && !NotAtWork.Contains(n.id)) most = Math.Max(most, n.people);
            }

            return (int)Math.Ceiling(most / Each);
        }

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            List<Vector3> places = new List<Vector3>(), ways = new List<Vector3>();
            List<Vector4> marks = new List<Vector4>();
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                int lights = Lights(net, i);
                if (lights == 0) continue;
                ChainPad leaves = ChainLeavesLayer.PadOf(net, i), pad = leaves ?? ChainLeavesLayer.CrowdOf(net, i);
                bool ground = ChainLeavesLayer.InGround(net, i);
                System.Random chance = new System.Random(900 + i);
                int stands = 0;
                for (int j = 0; j < lights; j++)
                {
                    // each on a leaf of its own, as long as there are enough of them, and on top of it
                    int k = j % pad.At.Length;
                    for (int tries = 0; leaves != null && tries < 12; tries++)
                    {
                        k = (int)(Mathf.Repeat(++stands * 0.6180340f, 1) * pad.At.Length);
                        if (ground || pad.Out[k].y > 0.05f) break;
                    }

                    // on its plate: what stands out past the rim would fray the shell
                    float own = (float)chance.NextDouble(), out01 = leaves != null ? 0 : -1;
                    for (int c = 0; c < 3; c++)
                    {
                        places.Add(pad.At[k]);
                        ways.Add(pad.Out[k]);
                        marks.Add(new Vector4(4 * i + c, j, own, out01));
                    }
                }
            }

            (at, way, of) = (places.ToArray(), ways.ToArray(), marks.ToArray());
        }

        public override void Upload(GraphContext ctx)
        {
            Asked = false;
            Forward = 0;
            if (net == null || at.Length == 0 || !(ChainForm.Now is ChainTree)) return;
            transform.SetParent(ChainRoot.Transform, false);
            Mesh mesh = new Mesh { name = "Chain folk", indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetNormals(way);
            mesh.SetUVs(0, of);
            int[] index = new int[at.Length];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            mesh.UploadMeshData(true);
            Shader shader = Shader.Find("Why/ChFolk");
            Material light = new Material(shader) { name = "Chain folk" }, body = new Material(shader) { name = "Chain folk, bodies", renderQueue = Bodies };
            body.SetFloat("_ChFirm", 1);
            folk = AddMesh("Folk", mesh, light);
            folk.sharedMaterials = new[] { light, body };
            at = way = null;
            of = null;
            FrontierState.LensChanged += Ask;
            FrontierState.LensAsked += Ask;
            ChainWords.Before.Add(Say);
            words = FrontierMode.Words[(int)Mode.Why];
            if (words == null) return;
            leaf = words.Light;
            words.Light = () => Forward > 0.5f ? "One light is 1 million people at work" : Said();
        }

        /// <summary>
        /// What one leaf stands for, and one head where one sees them. Where few leaves are drawn one is several billion, and the line says
        /// so; in a past year it is as much of that year's money.
        /// </summary>
        string Said()
        {
            int few = ChainLeavesLayer.Few;
            if (few == 1 && !figures) return leaf?.Invoke();
            if (saidOf != net.Now)
            {
                saidOf = net.Now;
                string worth = net.Today ? $"One plate is ${few} billion" : $"One plate is ${ChainWords.Count(few * 1e9 * net.Moments[net.Now].gdp / net.Moments[net.Moments.Count - 1].gdp)}";
                several = worth + (net.Today ? " that stays there in a year" : " that stayed there in the year");
                both = worth + " a year, one head 1 million people at work";
            }

            // over one moat from near only the plates are drawn
            return figures && ChainScene.Now != Scene.Moat ? both : several;
        }

        static void Ask(Lens lens) => Asked |= !FrontierWalk.Running; // the walk asks for itself

        /// <summary>A past year keeps its own sentence.</summary>
        static string Say() => Forward > 0.5f && ChainState.Net.Today ? Line : null;

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (folk == null) return;
            if (ChainRoot.Shown <= 0.002f)
            {
                // whoever comes again sees the whole tree first
                Asked = false;
                Forward = 0;
                return;
            }

            // beside a person the crowns keep one look, whatever was asked there or before: the lights of people at work belong to the Tree alone
            if (PersonState.Self != null && PersonRoot.Stage != null && PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving) Asked = false;
            Forward = Mathf.MoveTowards(Forward, Asked && Alone && !FrontierWalk.Running && FrontierState.Lens == Lens.People ? 1 : 0, 1.2f * GraphTime.Delta);
            Shader.SetGlobalVector(FolkId, new Vector4((float)Each, Mathf.SmoothStep(0, 1, Forward), 0, 0));
            figures = Stand(rig, figures ? 11 : 14);
        }

        /// <summary>Somebody in the middle of the picture stands there so large, pixels of a screen 1080 high, that one sees that it is a person.</summary>
        bool Stand(CameraRig rig, float tall)
        {
            if (rig.Cam == null) return false;
            ChainGpu gpu = ChainGpu.Now;
            Transform eye = rig.Cam.transform;
            float scale = Mathf.Max(1, Mathf.Min(Screen.width, Screen.height) / 1080f);
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                ChainNet.Node a = net.Nodes[i];
                if (!a.Here || a.people < 0.5 * Each || NotAtWork.Contains(a.id)) continue;
                Vector3 to = ChainRoot.Transform.TransformPoint(gpu.At[i]) - eye.position;
                float ahead = Vector3.Dot(to, eye.forward), near = Mathf.Max(0.05f, ahead - 0.7f * gpu.Reach[i]);
                if (ahead <= 0 || 3 * gpu.Leaf[i] * ChainRoot.PixelsAtOne < tall * scale * near) continue;
                if ((to - ahead * eye.forward).magnitude < 0.45f * ahead + gpu.Reach[i]) return true;
            }

            return false;
        }

        void OnDestroy()
        {
            FrontierState.LensChanged -= Ask;
            FrontierState.LensAsked -= Ask;
            ChainWords.Before.Remove(Say);
            if (words != null) words.Light = leaf;
            if (!folk) return;
            Destroy(folk.GetComponent<MeshFilter>().sharedMesh);
            foreach (Material m in folk.sharedMaterials) Destroy(m);
        }
    }
}
