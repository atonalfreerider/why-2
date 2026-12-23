using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// Wealth in the air: gold rises from every crown where money turns gold in small cut splinters that point up, as much of it as
    /// the crown has golden leaves, up to the ring and along it to those who own; loans and new shares rain back from there, most of it on the peak. Of one who
    /// steers and is picked, threads of light run down to the firms they hold. Drawn by Why/ChVapour; how bright each of it is says
    /// <see cref="ChainRing"/>.
    /// </summary>
    public sealed class ChainPlumesLayer : GraphLayer
    {
        public override int Order => 73;

        /// <summary>From how many crowns gold rises at most, the richest first, and how many of them are spoken of.</summary>
        const int Sources = 16, Spoken = 3;

        /// <summary>
        /// The measure of the gold in the air, and how much of it rises for a golden leaf, on a wide screen and on one held upright:
        /// a crown has of all splinters as large a part as its golden leaves are of so many.
        /// </summary>
        const int Grains = 2400;

        /// <summary>The splinters there are in all: few and large enough that one sees which way each of them points.</summary>
        const int Splinters = 220;

        const float PerLeaf = 1.05f, PerLeafUpright = 0.70f;

        /// <summary>The drops that rain back: few, each long and bright enough to be seen falling; and into how many pieces one springs up where it lands.</summary>
        const int Drops = 260, Pieces = 3;

        /// <summary>The most threads that run from one who steers, and the grains in each.</summary>
        internal const int Threads = 8;

        const int Strand = 170;

        /// <summary>How far on its way the gold of a year comes whose owners nobody looked up: not into the ring.</summary>
        const float Lost = 0.62f;

        /// <summary>Seconds until the first gold has come from its crown into the ring.</summary>
        const float Climbs = 4.5f;

        static readonly int FromId = Shader.PropertyToID("_HaFrom"), AirId = Shader.PropertyToID("_HaAir"), Air2Id = Shader.PropertyToID("_HaAir2"), HoldId = Shader.PropertyToID("_HaHold"),
            NamesId = Shader.PropertyToID("_HaNames"), WordsId = Shader.PropertyToID("_HaWords");

        /// <summary>
        /// Where the words of the ring's own view stand, each by its middle and half its size, as parts of the screen from its lower left
        /// corner: nothing passes behind them.
        /// </summary>
        internal static readonly Vector4[] Words = new Vector4[9];

        /// <summary>The names in the picture behind which nothing passes either; seconds in which one gets its room.</summary>
        const int Names = 32;

        const float Yields = 0.3f;

        sealed class Room
        {
            public LabelSpec Of;
            public Vector4 At;
            public float On;
            public bool Stands;
        }

        ChainNet net;
        Vector4[] at, more;
        int[] index;
        readonly Vector4[] from = new Vector4[Sources], hold = new Vector4[Threads];
        readonly List<ChainNet.Held> held = new List<ChainNet.Held>();
        readonly List<ChainNet.Node> gold = new List<ChainNet.Node>();
        readonly List<(LabelSpec spec, Rect letters, float em)> labels = new List<(LabelSpec, Rect, float)>();
        readonly Room[] rooms = new Room[Names];
        readonly Vector4[] names = new Vector4[Names];
        ChainOwners.Bead holds;
        int laid = -1;
        float threads, came, reach;

        /// <summary>From which crowns most gold rises in the year shown, the richest first; and what rises from all of them, in billions of dollars.</summary>
        public static readonly List<ChainNet.Node> Risen = new List<ChainNet.Node>();

        public static double Gold { get; private set; }

        /// <summary>How bright the white of being seen is: written by its own layer, read by the shader with the rest.</summary>
        internal static float White;

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            ChainVapour v = new ChainVapour();
            int fewer = Application.isMobilePlatform ? 3 : 1;
            for (int i = 0; i < Splinters / fewer; i++)
            {
                // which dollar of the year's profit it is, on which side of the ring: with whom that arrives says the year's table
                float dollar = (v.U < 0.5f ? -1 : 1) * Mathf.Max(1e-5f, v.U);
                v.Streak(0, 0, v.U, 1.2f, new Vector4(Mathf.Sqrt(v.U), v.U, dollar, Mathf.Lerp(0.5f, 1.6f, v.U)));
            }

            Rain(v, fewer);
            for (int k = 0; k < Threads; k++)
            {
                for (int i = 0; i < Strand / fewer; i++) v.Streak(3, k, (i + v.U) * fewer / Strand, 1.0f, new Vector4(Mathf.Sqrt(v.U), 6.2831853f * v.U, k * 1.7f, 0.9f + 0.8f * v.U));
            }

            (at, more, index) = v.Done();
        }

        /// <summary>Drops from the ring onto the crowns of the two highest steps that are given something, as many on each as it is given: that is nearly all there is.</summary>
        void Rain(ChainVapour v, int fewer)
        {
            List<(int node, double usd)> given = Given(net);
            double all = 0;
            foreach ((int _, double usd) in given) all += usd;
            if (all <= 0) return;
            for (int i = 0; i < Drops / fewer; i++)
            {
                double to = v.U * all;
                int n = 0;
                while (n < given.Count - 1 && to > given[n].usd) to -= given[n++].usd;
                Vector4 own = new Vector4(0, Mathf.Sqrt(v.U), 6.2831853f * v.U, Mathf.Lerp(0.55f, 1.25f, v.U));
                float when = v.U;
                v.Streak(1, given[n].node, when, 0.95f, own);
                // which piece it is and its light, in one number
                for (int k = 1; k <= Pieces; k++) v.Streak(1, given[n].node, when, 0.80f, new Vector4(own.x, own.y, own.z, 10 * k + 0.8f));
            }
        }

        /// <summary>What was given in the year of today, and counts: on all steps, or on the two highest only.</summary>
        internal static IEnumerable<ChainNet.Flow> Came(ChainNet net, bool top)
        {
            ChainNet.Moment now = net.Moments[net.Moments.Count - 1];
            foreach (ChainNet.Flow f in net.RainIn(net.Moments.Count - 1))
            {
                if (f.to >= 0 && f.usd > 0 && now.Facts[f.to] is ChainNet.Node to && to.usd > 0 && (!top || to.level > now.Top - 1.5f) && Lately(f.period, now.year)) yield return f;
            }
        }

        /// <summary>
        /// What was given in the year of today, by node, the most first. A sum for all who do a kind of work goes to the others among
        /// them where some have sums of their own beside it; where none has it is for all of them, and falls on each as its crown is
        /// large: that is judged, for nobody says who of them got how much.
        /// </summary>
        /// <param name="top">Only to those on the two highest steps.</param>
        /// <param name="told">Only what is known to have gone to that one firm.</param>
        internal static List<(int node, double usd)> Given(ChainNet net, bool top = true, bool told = false)
        {
            ChainNet.Node[] facts = net.Moments[net.Moments.Count - 1].Facts;
            Dictionary<int, double> sums = new Dictionary<int, double>();
            HashSet<string> apart = new HashSet<string>();
            void Add(int node, double usd)
            {
                sums.TryGetValue(node, out double sum);
                sums[node] = sum + usd;
            }

            foreach (ChainNet.Flow f in Came(net, top))
            {
                if (f.whole) continue;
                apart.Add(net.Nodes[f.to].kindOf ?? "");
                Add(f.to, f.usd);
            }

            foreach (ChainNet.Flow f in Came(net, top))
            {
                if (!f.whole || told) continue;
                string kind = net.Nodes[f.to].kindOf ?? "";
                double all = 0;
                for (int pass = 0; pass < 2 && !apart.Contains(kind); pass++)
                {
                    double of = all;
                    for (int i = 0; i < facts.Length; i++)
                    {
                        if (facts[i] == null || (net.Nodes[i].kindOf ?? "") != kind) continue;
                        if (pass == 0) all += Stays(facts[i]);
                        else if (of > 0) Add(i, f.usd * Stays(facts[i]) / of);
                    }
                }

                if (all <= 0) Add(f.to, f.usd);
            }

            List<(int, double)> given = new List<(int, double)>();
            foreach (KeyValuePair<int, double> s in sums) given.Add((s.Key, s.Value));
            given.Sort((a, b) => b.Item2.CompareTo(a.Item2));
            return given;
        }

        /// <summary>What stays with one in a year: so many leaves its crown has.</summary>
        static double Stays(ChainNet.Node n) => Math.Max(0, n.stays >= 0 ? n.stays : n.usd);

        /// <summary>No earlier year is named in the words of a period: of money that came over years nobody says how much came in this one.</summary>
        static bool Lately(string period, int year)
        {
            for (int i = 0; period != null && i < period.Length; i++)
            {
                int n = i;
                while (n < period.Length && char.IsDigit(period[n])) n++;
                if (n - i == 4 && int.Parse(period.Substring(i, 4)) < year) return false;
                i = n;
            }

            return true;
        }

        public override void Upload(GraphContext ctx)
        {
            Risen.Clear();
            White = 0;
            Array.Clear(Words, 0, Words.Length);
            for (int k = 0; k < Names; k++) rooms[k] = new Room();
            if (net == null || ChainForm.Now == null) return;
            transform.SetParent(ChainRoot.Transform, false);
            AddMesh("Wealth", ChainVapour.Make("ChainWealth", at, more, index), new Material(Shader.Find("Why/ChVapour")) { name = "ChainWealth", renderQueue = 3261 });
            (at, more, index) = (null, null, null);
        }

        /// <summary>From where gold rises in the year shown: as many grains as there are golden leaves.</summary>
        void Lay()
        {
            laid = ChainRoot.Version;
            gold.Clear();
            Risen.Clear();
            Gold = 0;
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!n.Here || n.gold <= 0) continue;
                gold.Add(n);
                Gold += n.gold;
            }

            gold.Sort((a, b) => b.gold.CompareTo(a.gold));
            float sum = 0, all = 0, each = (ChainRoot.Upright ? PerLeafUpright : PerLeaf) / Grains;
            foreach (ChainNet.Node n in gold) all += ChainForm.Now.Leaves(n).y;
            if (all * each > 1) each = 1 / all;
            for (int k = 0; k < Sources; k++)
            {
                if (k < gold.Count) sum += ChainForm.Now.Leaves(gold[k]).y * each;
                if (k < gold.Count && k < Spoken) Risen.Add(gold[k]);
                from[k] = new Vector4(k < gold.Count ? gold[k].Index : -1, sum, 0, 0);
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (net == null || !ChainRoot.Ready || ChainRoot.Shown <= 0.002f || ChainForm.Now == null) return;
            if (laid != ChainRoot.Version) Lay();
            Hold();
            // it starts in the crowns: one sees from where it comes before it is in the ring
            reach = ChainRing.Rising <= 0 ? 0 : Mathf.MoveTowards(reach, ChainRing.Known && ChainRing.Closed >= 1 ? 1 : Lost, GraphTime.Delta / Climbs);
            Shader.SetGlobalVectorArray(FromId, from);
            Shader.SetGlobalVectorArray(HoldId, hold);
            Yield(ctx, rig.Cam);
            Shader.SetGlobalVectorArray(WordsId, Words);
            Shader.SetGlobalVector(AirId, new Vector4(ChainRing.Rising, ChainRing.Raining, threads, White));
            Shader.SetGlobalVector(Air2Id, new Vector4(reach, holds?.Place ?? 0, (holds?.Size ?? 0) * ChainRing.Large, holds != null && holds.State ? 1 : 0));
        }

        /// <summary>Every name that stands in the picture gets its room, and gives it back when it goes: what flies there grows faint and comes again.</summary>
        void Yield(GraphContext ctx, Camera cam)
        {
            labels.Clear();
            ctx.Labels.Shown(labels);
            foreach (Room r in rooms) r.Stands = false;
            for (int i = 0; i < labels.Count; i++)
            {
                (LabelSpec spec, Rect at, float _) = labels[i];
                Room room = null;
                foreach (Room r in rooms)
                {
                    if (r.Of == spec) room = r;
                    else if (r.Of == null) room ??= r;
                    if (r.Of == spec) break;
                }

                if (room == null) continue;
                room.Of = spec;
                room.Stands = true;
                room.At = new Vector4(at.center.x / cam.pixelWidth, at.center.y / cam.pixelHeight, 0.5f * at.width / cam.pixelWidth, 0.5f * at.height / cam.pixelHeight);
            }

            for (int k = 0; k < Names; k++)
            {
                Room r = rooms[k];
                r.On = Mathf.MoveTowards(r.On, r.Stands ? 1 : 0, GraphTime.Delta / Yields);
                if (r.On <= 0 && !r.Stands) r.Of = null;
                names[k] = new Vector4(r.At.x, r.At.y, r.At.z * r.On, r.At.w * r.On);
            }

            Shader.SetGlobalVectorArray(NamesId, names);
        }

        /// <summary>The threads of whoever is picked: they come one after the other, the largest first.</summary>
        void Hold()
        {
            ChainOwners.Bead b = ChainRing.Bead;
            float dt = GraphTime.Delta;
            if (b != holds && (threads <= 0 || holds == null))
            {
                holds = b;
                came = 0;
                Array.Clear(hold, 0, hold.Length);
                held.Clear();
                if (b != null)
                {
                    foreach (ChainNet.Held h in b.Holder.holds)
                    {
                        if (h.node >= 0 && net.Nodes[h.node].Here) held.Add(h);
                    }

                    held.Sort((x, y) => ChainOwnerWords.Weight(y).CompareTo(ChainOwnerWords.Weight(x)));
                    float most = held.Count > 0 ? Mathf.Max(0.01f, ChainOwnerWords.Weight(held[0])) : 1;
                    for (int k = 0; k < held.Count && k < Threads; k++) hold[k] = new Vector4(held[k].node, Mathf.Sqrt(Mathf.Clamp01(Mathf.Max(0.05f, ChainOwnerWords.Weight(held[k])) / most)), 0, 0);
                }
            }

            threads = Mathf.MoveTowards(threads, b != null && b == holds ? 1 : 0, 2.5f * dt);
            came += dt;
            for (int k = 0; k < held.Count && k < Threads; k++) hold[k].z = Mathf.Clamp01((came - 0.5f - 0.16f * k) / 1.1f);
        }
    }

    /// <summary>The marks of Why/ChVapour: short streaks on a way. Any thread but for <see cref="Make"/>.</summary>
    sealed class ChainVapour
    {
        readonly List<Vector4> at = new List<Vector4>(), more = new List<Vector4>();
        readonly List<int> index = new List<int>();
        readonly System.Random chance = new System.Random(11);

        public float U => (float)chance.NextDouble();

        public float Normal => Mathf.Sqrt(-2 * Mathf.Log(1 - U)) * Mathf.Cos(6.2831853f * U);

        /// <param name="kind">What it is, as the shader counts it.</param>
        /// <param name="whose">The thread or the node it belongs to.</param>
        /// <param name="along">Where on its way it starts, 0 to 1.</param>
        public void Streak(int kind, int whose, float along, float pixels, Vector4 own)
        {
            int first = at.Count;
            for (int k = 0; k < 4; k++)
            {
                at.Add(new Vector4(4 * kind + k, whose, along, pixels));
                more.Add(own);
            }

            index.Add(first);
            index.Add(first + 1);
            index.Add(first + 2);
            index.Add(first + 1);
            index.Add(first + 3);
            index.Add(first + 2);
        }

        public (Vector4[] at, Vector4[] more, int[] index) Done() => (at.ToArray(), more.ToArray(), index.ToArray());

        public static Mesh Make(string name, Vector4[] at, Vector4[] more, int[] index)
        {
            Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertices(new Vector3[at.Length]);
            m.SetUVs(0, at);
            m.SetUVs(1, more);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }
    }
}
