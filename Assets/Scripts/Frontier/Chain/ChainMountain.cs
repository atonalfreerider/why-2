using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The form of the Why mode: a mountain. Whoever pays stands higher than whoever is paid, so money falls from pool to pool like
    /// water, and where nobody can go round, gold gathers. <see cref="ChainLaw"/> says where everything stands; this layer keeps the
    /// laws of all years and lays the rock and the pools, which the shaders hang on the nodes' table (Why/ChRock). The streams, the
    /// halo and the figures are layers of their own that read <see cref="Law"/>.
    /// </summary>
    public sealed class ChainMountain : ChainForm
    {
        const int Middle = -2, ShoreRow = -1;

        static readonly int RockId = Shader.PropertyToID("_ChRock"), Rock2Id = Shader.PropertyToID("_ChRock2");

        /// <summary>How many steps what has stopped sinks, and how far its bed tips (degrees).</summary>
        public const float Sinks = 0.55f, Tips = 24f;

        /// <summary>How bright a body is at the first glance when it is not on the stair.</summary>
        const float Calm = 0.55f;

        ChainNet net;
        readonly Dictionary<(int moment, bool upright, float high), ChainLaw> laws = new Dictionary<(int, bool, float), ChainLaw>();
        readonly Dictionary<int, Vector3[]> ways = new Dictionary<int, Vector3[]>();
        readonly HashSet<int> onStair = new HashSet<int>();
        int laid = -1;
        Vector3[] at;
        int[] index;

        /// <summary>The law of the year and the screen shown.</summary>
        public static ChainLaw Law { get; private set; }

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            Parallel.Invoke(() => LawOf(net.Moments.Count - 1, false, ChainRoot.HighWide), Shape);
        }

        /// <summary>The law of a year for a shape of the screen; the first time it takes some hundredths of a second. Any thread.</summary>
        ChainLaw LawOf(int moment, bool upright, float high)
        {
            lock (laws)
            {
                if (laws.TryGetValue((moment, upright, high), out ChainLaw law)) return law;
                ChainLaw later = moment + 1 < net.Moments.Count ? LawOf(moment + 1, upright, high) : null;
                return laws[(moment, upright, high)] = new ChainLaw(net, moment, upright, high, later);
            }
        }

        public override void Upload(GraphContext ctx)
        {
            if (net == null || ChainState.Net == null) return;
            Now = this;
            transform.SetParent(ChainRoot.Transform, false);
            Lay();
            Material rock = new Material(Shader.Find("Why/ChRock")) { name = "ChainRock", renderQueue = 2010 };
            AddMesh("Rock", RockMesh(), rock);
            bool upright = ChainRoot.Upright;
            float high = ChainRoot.High;
            Task.Run(() =>
            {
                for (int m = net.Moments.Count - 1; m >= 0; m--) LawOf(m, upright, high);
            });
        }

        // ---- the bodies

        /// <summary>All bodies as one surface: for each a disc of water and rings of rock down to the floor (direction, steps under the shore, node).</summary>
        void Shape()
        {
            List<Vector3> v = new List<Vector3>();
            List<int> t = new List<int>();
            List<float> rows = new List<float>();
            bool small = Application.isMobilePlatform;
            foreach (ChainNet.Node n in net.Nodes)
            {
                // its widest and its highest in any year
                double most = 0;
                float level = 1;
                foreach (ChainNet.Moment m in net.Moments)
                {
                    ChainNet.Node of = m.Facts[n.Index];
                    if (of == null) continue;
                    most = Math.Max(most, of.Size);
                    level = Mathf.Max(level, of.level);
                }

                rows.Clear();
                rows.Add(ShoreRow);
                rows.Add(0);
                for (int k = 0; k < Mathf.CeilToInt(level) + 1; k++)
                {
                    for (int j = 1; j <= (small ? 2 : 4); j++) rows.Add(k + ChainLaw.Wall * j / (small ? 2f : 4f));
                    rows.Add(k + 1);
                }

                int round = Mathf.Clamp(Mathf.RoundToInt((small ? 0.6f : 1f) * (40 + 60 * Mathf.Sqrt((float)most * 2.3e-4f / Mathf.PI) + 4 * level)), 32, 128);
                int middle = v.Count;
                v.Add(new Vector3(0, Middle, n.Index));
                foreach (float row in rows)
                {
                    for (int a = 0; a <= round; a++) v.Add(new Vector3(6.2831853f * a / round - Mathf.PI, row, n.Index));
                }

                for (int a = 0; a < round; a++)
                {
                    t.Add(middle);
                    t.Add(middle + 1 + a);
                    t.Add(middle + 2 + a);
                }

                for (int k = 0; k + 1 < rows.Count; k++)
                {
                    int here = middle + 1 + k * (round + 1), below = here + round + 1;
                    for (int a = 0; a < round; a++)
                    {
                        t.Add(here + a);
                        t.Add(below + a);
                        t.Add(below + a + 1);
                        t.Add(here + a);
                        t.Add(below + a + 1);
                        t.Add(here + a + 1);
                    }
                }
            }

            at = v.ToArray();
            index = t.ToArray();
        }

        Mesh RockMesh()
        {
            Mesh m = new Mesh { name = "ChainRock", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(at);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            at = null;
            index = null;
            return m;
        }

        // ---- the form

        void Lay()
        {
            laid = ChainRoot.Version;
            ChainLaw law = Law = LawOf(net.Now, ChainRoot.Upright, ChainRoot.High);
            onStair.Clear();
            foreach (int i in law.Steps) onStair.Add(i);
            foreach (ChainNet.Link l in law.Stair) onStair.Add(-1 - l.Index);
            Rank(law);
            ways.Clear();
            Vector3[][] of = new Vector3[net.Links.Count][];
            Parallel.For(0, net.Links.Count, i =>
            {
                if (net.Links[i].Moment == net.Now) of[i] = law.Way(net.Links[i]);
            });
            for (int i = 0; i < of.Length; i++)
            {
                if (of[i] != null) ways[i] = of[i];
            }

            Shader.SetGlobalVector(RockId, new Vector4(law.Step, law.Tread, ChainLaw.Wall, 1f / ChainLaw.NoiseTile));
            Shader.SetGlobalVector(Rock2Id, new Vector4(law.Scale, Sinks, Tips * Mathf.Deg2Rad, 0));
        }

        ChainLaw Laid()
        {
            if (laid != ChainRoot.Version) Lay();
            return Law;
        }

        public override Vector3 Stand(ChainNet.Node node) => Laid().At[node.Index];

        public override float Reach(ChainNet.Node node) => Laid().Body(node.Index);

        public override Vector3[] WayOf(ChainNet.Link link)
        {
            Laid();
            return ways[link.Index];
        }

        public override float Quiet(ChainNet.Node node) => onStair.Contains(node.Index) ? 1 : Calm;

        public override float Quiet(ChainNet.Link link) => onStair.Contains(-1 - link.Index) ? 1 : 0;

        public override IReadOnlyList<ChainNet.Link> Stair => Laid().Stair;

        /// <summary>At least so far apart on the screen, heights of it, must two bodies stand to be told apart.</summary>
        const float Apart = 0.05f;

        public override bool Clear(ChainNet.Node node, bool room)
        {
            ChainLaw law = Laid();
            CameraPose front = ChainRoot.Opening();
            if (!law.Seen(node.Index, ChainRoot.EyeOf(front))) return false;
            if (!room) return true;
            Vector2 here = ChainRoot.OnScreen(law.At[node.Index], front);
            foreach (int i in law.Steps)
            {
                if (i != node.Index && (ChainRoot.OnScreen(law.At[i], front) - here).sqrMagnitude < Apart * Apart) return false;
            }

            return true;
        }

        /// <summary>First the steps of the stair from the top down (but for the smallest), then the two largest pools beside it, then by money and by how hard they are to go round.</summary>
        public override float Weight(ChainNet.Node node)
        {
            Laid();
            return firsts.TryGetValue(node.Index, out float first) ? first : Mathf.Min(800, base.Weight(node));
        }

        readonly Dictionary<int, float> firsts = new Dictionary<int, float>();

        void Rank(ChainLaw law)
        {
            firsts.Clear();
            int least = -1;
            for (int k = 1; k + 1 < law.Steps.Length; k++)
            {
                if (law.Radius[law.Steps[k]] > 0 && (least < 0 || law.Radius[law.Steps[k]] < law.Radius[least])) least = law.Steps[k];
            }

            for (int k = 0; k < law.Steps.Length; k++)
            {
                if (law.Radius[law.Steps[k]] > 0 && law.Steps[k] != least) firsts[law.Steps[k]] = 1000 - k;
            }

            for (int two = 0; two < 2; two++)
            {
                int most = -1;
                for (int i = 0; i < law.At.Length; i++)
                {
                    if (law.Here(i) && !onStair.Contains(i) && !firsts.ContainsKey(i) && (most < 0 || law.Radius[i] > law.Radius[most])) most = i;
                }

                if (most >= 0) firsts[most] = 900 - two;
            }
        }

        public override string Light => "A pool is as large as the money a year";

        /// <summary>The corners of today's mountain with the ring over it: what the first view must hold in every year.</summary>
        public override void Corners(bool upright, List<Vector3> into)
        {
            ChainLaw law = LawOf(net.Moments.Count - 1, upright, ChainRoot.High);
            for (int i = 0; i < law.At.Length; i++)
            {
                if (!law.Here(i)) continue;
                float r = law.Radius[i], low = r + 0.6f * law.Tread * (law.At[i].y / law.Step + 1);
                Vector3 p = law.At[i];
                into.Add(p + new Vector3(-r, 0, 0));
                into.Add(p + new Vector3(r, 0, 0));
                into.Add(new Vector3(p.x - low, 0, p.z));
                into.Add(new Vector3(p.x + low, 0, p.z));
                into.Add(new Vector3(p.x, 0, p.z - low));
            }

            into.Add(Crown(law) + new Vector3(0, 1.2f, 0));
        }

        /// <summary>The radius of the ring over the peak, and how far it stands above the highest pool.</summary>
        public static float RingRadius => ChainRoot.Upright ? 1.7f : 1.9f;

        /// <summary>The middle of the ring over the peak.</summary>
        public static Vector3 Crown(ChainLaw law)
        {
            float z = 0, y = 0;
            int n = 0;
            for (int i = 0; i < law.At.Length; i++)
            {
                if (law.Here(i)) y = Mathf.Max(y, law.At[i].y);
            }

            for (int i = 0; i < law.At.Length; i++)
            {
                if (!law.Here(i) || law.At[i].y < y - 0.01f) continue;
                z += law.At[i].z;
                n++;
            }

            return new Vector3(0, y + (law.Upright ? 1.35f : 1.25f), z / Mathf.Max(1, n) - 0.2f);
        }
    }
}
