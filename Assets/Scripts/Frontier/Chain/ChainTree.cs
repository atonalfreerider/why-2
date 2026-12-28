using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The form of the Why mode: a tree. Everything stands on what it needs; from every leaf, a billion dollars a year that stays with
    /// a thing, a fibre runs down to the ground. <see cref="ChainTreeLaw"/> grows it, once for each year; this keeps those trees, and
    /// when something is picked it lets the part that hangs on it grow again round it, in front, while the rest steps back. Wood,
    /// leaves, sap and people are layers of their own that read the tables (<see cref="ChainGpu"/>).
    /// </summary>
    public sealed class ChainTree : ChainForm
    {
        /// <summary>How far the rest of the tree stands behind what is picked.</summary>
        internal static readonly Vector3 Behind = new Vector3(0, 0, 3.2f);

        ChainNet net;
        ChainPlaces places;
        readonly Dictionary<(int moment, bool upright), ChainTreeLaw> laws = new Dictionary<(int, bool), ChainTreeLaw>();
        Task<ChainTreeLaw> growing;

        /// <summary>The whole tree of the year and the screen shown.</summary>
        public static ChainTreeLaw Whole { get; private set; }

        /// <summary>What hangs on the picked thing, grown again round it; null while nothing is picked.</summary>
        public static ChainTreeLaw Part { get; private set; }

        /// <summary>How thick the wood of each thing is today, where it meets.</summary>
        internal static float[] Knots { get; private set; }

        public override IEnumerable<string> RequiredTexts => new[] { ChainPlaces.Path };

        static readonly string[] needs = { ChainNet.SharedKey };

        public override string[] Needs => needs;

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            places = new ChainPlaces(ctx.Text(ChainPlaces.Path));
            Knots = net != null ? LawOf(net.Moments.Count - 1, false).Knot : null;
        }

        /// <summary>The tree of a year for a shape of the screen; the first time it takes some tenths of a second. Any thread.</summary>
        ChainTreeLaw LawOf(int moment, bool upright)
        {
            lock (laws)
            {
                if (laws.TryGetValue((moment, upright), out ChainTreeLaw law)) return law;
                ChainTreeLaw later = moment + 1 < net.Moments.Count ? LawOf(moment + 1, upright) : null;
                return laws[(moment, upright)] = new ChainTreeLaw(net, moment, upright, later, places.Of(net, moment, upright));
            }
        }

        /// <summary>The whole tree of another year for the screen there is now. Main thread.</summary>
        internal static ChainTreeLaw In(int moment) => (Now as ChainTree)?.LawOf(moment, ChainRoot.Upright);

        /// <summary>The same for either shape of the screen. Any thread.</summary>
        internal static ChainTreeLaw In(int moment, bool upright) => (Now as ChainTree)?.LawOf(moment, upright);

        public override void Upload(GraphContext ctx)
        {
            Whole = Part = null;
            if (net == null || ChainState.Net == null) return;
            Now = this;
            transform.SetParent(ChainRoot.Transform, false);
            Laid();
            ChainState.PickedChanged += Regrow;
            ChainState.ShockChanged += Regrow;
            bool upright = ChainRoot.Upright;
            Task.Run(() =>
            {
                for (int m = net.Moments.Count - 1; m >= 0; m--) LawOf(m, upright);
            });
        }

        /// <summary>The whole tree for the year and the screen there is now.</summary>
        ChainTreeLaw Laid()
        {
            if (Whole != null && Whole.Moment == net.Now && Whole.Upright == ChainRoot.Upright) return Whole;
            Part = null;
            Whole = LawOf(net.Now, ChainRoot.Upright);
            Rank();
            Shine();
            return Whole;
        }

        // ---- a picked thing

        /// <summary>What belongs to the picked thing grows round it; when nothing is picked, or something stops, it takes its place in the whole again.</summary>
        void Regrow()
        {
            grownUpright = ChainRoot.Upright;
            growing = null;
            ChainNet.Node of = ChainState.Main;
            if (of == null || ChainState.Chain.Count == 0)
            {
                if (Part == null) return;
                Part = null;
                ChainRoot.LayAgain();
                return;
            }

            ChainTreeLaw whole = Laid();
            List<int> things = new List<int>(), away = new List<int>();
            foreach (ChainNet.Node n in ChainState.Middle)
            {
                things.Add(n.Index);
                away.Add(0);
            }

            int picked = things.Count;
            for (int i = 0; i < net.Nodes.Count; i++)
            {
                if (things.IndexOf(i, 0, picked) >= 0 || ChainState.Cause[i] <= 0 && ChainState.Effect[i] <= 0) continue;
                things.Add(i);
                away.Add(ChainState.Cause[i] > 0 ? -Math.Max(1, ChainState.Away[i]) : Math.Max(1, ChainState.Away[i]));
            }

            List<ChainNet.Link> links = new List<ChainNet.Link>(ChainState.Chain);
            growing = Task.Run(() => whole.Around(things, away, links, picked));
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (net == null || Whole == null) return;
            // the screen was turned: what is picked grows round itself again, for the new shape
            if (grownUpright != ChainRoot.Upright) Regrow();
            ring = Mathf.Lerp(ring, High(), 1 - Mathf.Exp(-GraphTime.Delta / 0.5f));
            if (growing == null || !growing.IsCompleted) return;
            Task<ChainTreeLaw> done = growing;
            growing = null;
            if (done.IsFaulted) Debug.LogException(done.Exception);
            else if (done.Result.Moment == net.Now && done.Result.Upright == ChainRoot.Upright)
            {
                Part = done.Result;
                ChainRoot.LayAgain();
            }
        }

        // ---- the form

        public override Body Of(ChainNet.Node node)
        {
            ChainTreeLaw law = Laid();
            int i = node.Index;
            if (Part != null && Part.Grows[i]) law = Part;
            Vector3 back = Part != null && law != Part ? Behind : Vector3.zero;
            return new Body { At = law.At[i] + back, Foot = law.Foot[i] + back, Broad = law.Broad[i], Tall = law.Tall[i], Knot = law.Knot[i], Leaf = law.Leaf, Fibre = law.Fibre };
        }

        bool InPart(ChainNet.Link link) => Part != null && Part.Way[link.Index] != null;

        public override Vector3[] WayOf(ChainNet.Link link)
        {
            Laid();
            if (InPart(link)) return Part.Way[link.Index];
            Vector3[] way = Whole.Way[link.Index];
            if (Part == null || way == null) return way;
            way = (Vector3[])way.Clone();
            Vector3 foot = Foot(link);
            for (int s = 0; s < way.Length; s++) way[s] += Behind + s * s / ((way.Length - 1f) * (way.Length - 1f)) * foot;
            return way;
        }

        /// <summary>While something has stopped what stands behind keeps the limb that holds it, though what this grew out of has gone to the front.</summary>
        static bool Leads(ChainNet.Link link) => ChainState.Shock != null && Part.Grows[link.from] && !Part.Grows[link.to] && Whole.Shows[link.Index];

        /// <summary>How far the foot of such a limb moves: it runs on into the trunk, the lower the farther it has to go, and at least down to where other limbs still are, or it would end in the air.</summary>
        static Vector3 Foot(ChainNet.Link link)
        {
            if (!Leads(link)) return Vector3.zero;
            Vector3 foot = Whole.Foot[link.from];
            float low = Mathf.Min(Mathf.Min(foot.y, Whole.Foot[link.to].y) - 0.35f * Mathf.Abs(foot.x), Mathf.Lerp(Whole.Space.Ground, foot.y, 0.5f));
            return new Vector3(-foot.x, Mathf.Max(Whole.Space.Ground + 0.1f, low) - foot.y, -foot.z);
        }

        /// <summary>One place on the way of a link that has wood, without a copy of the whole way.</summary>
        internal static Vector3 On(ChainNet.Link link, int step)
        {
            if (Part != null && Part.Way[link.Index] is Vector3[] own) return own[step];
            if (!(Whole.Way[link.Index] is Vector3[] way)) return Vector3.zero;
            float down = step / (way.Length - 1f);
            return Part == null ? way[step] : way[step] + Behind + down * down * Foot(link);
        }

        public override float Thick(ChainNet.Link link)
        {
            Laid();
            if (InPart(link)) return Part.Thick[link.Index];
            // what hangs on a thing that has gone to the front would hang in the air
            if (Part != null && (Part.Grows[link.from] || Part.Grows[link.to]) && !Leads(link)) return 0;
            return Whole.Shows[link.Index] || ChainState.LinkLit[link.Index] > 0 && ChainState.Shock != null ? Whole.Thick[link.Index] : 0;
        }

        public override Vector4 Made(ChainNet.Link link) => Laid().Made[link.Index];

        /// <summary>Its leaves, how many of them are gold, how much light there is on them (<see cref="Shine"/>); and 1 where it stands in the ground.</summary>
        public override Vector4 Leaves(ChainNet.Node node)
        {
            double own = Laid().Own[node.Index];
            bool root = Part != null && Part.Grows[node.Index] ? Part.Root[node.Index] : Whole.Root[node.Index];
            return new Vector4((float)own, (float)Math.Min(own, node.usd > 0 ? Math.Max(0, node.gold) * node.Size / node.usd : 0), suns[node.Index], root ? 1 : 0);
        }

        /// <summary>How much light there is on the leaves of each thing in the year shown, 0 to 1.</summary>
        float[] suns = Array.Empty<float>();

        /// <summary>
        /// A leaf is as bright as the money a year for each person at work there. Every year is measured by itself: what the thing in
        /// the middle has for each of them is half light, a seventh of that is dark, seven times as much is full light. Where nobody
        /// counted the people it is as bright as the firms of its kind on average, and where there are none a little under the middle:
        /// not known is not poor.
        /// </summary>
        void Shine()
        {
            const float Dark = -0.87f, Full = 0.88f, Unknown = 0.25f;
            suns = new float[net.Nodes.Count];
            List<double> heads = new List<double>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && n.people > 0 && n.usd > 0) heads.Add(n.usd / n.people);
            }

            heads.Sort();
            double middle = heads.Count > 0 ? heads[heads.Count / 2] : 1;
            Dictionary<string, (float sum, int of)> firms = new Dictionary<string, (float, int)>();
            foreach (ChainNet.Node n in net.Nodes)
            {
                suns[n.Index] = n.people > 0 && n.usd > 0 ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Dark, Full, Mathf.Log10((float)(n.usd / n.people / middle)))) : -1;
                if (suns[n.Index] < 0 || !n.Here || n.kind != "company" || n.kindOf == null) continue;
                firms.TryGetValue(n.kindOf, out (float sum, int of) all);
                firms[n.kindOf] = (all.sum + suns[n.Index], all.of + 1);
            }

            foreach (ChainNet.Node n in net.Nodes)
            {
                if (suns[n.Index] < 0) suns[n.Index] = n.kindOf != null && firms.TryGetValue(n.kindOf, out (float sum, int of) all) ? all.sum / all.of : Unknown;
            }
        }

        public override IReadOnlyList<ChainNet.Link> Stair => Laid().Stair;

        public override IReadOnlyList<int> Steps => Laid().Line;

        public override int Peak => Laid().Peak;

        public override bool Regrows => true;

        public override bool Busy => growing != null;

        public override float Ground => Laid().Space.Ground;

        /// <summary>The ring of those who own hangs close over the highest leaves of its year; round a picked thing it makes room.</summary>
        public override Vector3 Crown => new Vector3(0, ring > 0 ? ring : High(), 0);

        float ring;
        bool grownUpright;

        static float High()
        {
            float today = Today(ChainRoot.Upright);
            // between the two there has to be room for a name, and on a phone names are larger
            return Whole == null || Part != null || ChainState.Net.Today ? today : Mathf.Min(today, Whole.Top + (ChainRoot.Upright ? 1.05f : 0.72f));
        }

        /// <summary>Where the ring will hang when it has come to rest.</summary>
        internal static Vector3 Over => new Vector3(0, High(), 0);

        static float Today(bool upright) => upright ? 9.75f : 6.78f;

        public override float RingRadius => 2.35f;

        public override void Corners(bool upright, List<Vector3> into)
        {
            // the same view in every year: that of today's tree with the ring over it
            ChainTreeLaw.Room room = ChainTreeLaw.Room.Of(upright);
            float half = 6.2f * room.Wide / 12.2f, low = room.Ground - room.Dig - 0.4f;
            into.Add(new Vector3(-half, 0.5f * room.High, 0));
            into.Add(new Vector3(half, 0.5f * room.High, 0));
            into.Add(new Vector3(-0.6f * half, low, 0));
            into.Add(new Vector3(0.6f * half, low, 0));
            // on a wide screen the near rim of the ring reaches highest
            // on a tall screen the ring stays clear of a sentence of three lines at the top
            into.Add(upright ? new Vector3(0, 10.9f, 0) : new Vector3(0, Today(false) + 0.34f, -RingRadius));
        }

        /// <summary>
        /// What one leaf is worth in the year shown, dollars, in two figures: in every year as large a part of all that was made, so in a
        /// year of the past it was less. Where only few can be drawn one stands for several.
        /// </summary>
        public static double LeafWorth
        {
            get
            {
                IReadOnlyList<ChainNet.Moment> moments = ChainState.Net.Moments;
                double worth = 1e9 * ChainLeavesLayer.Few * moments[ChainState.Net.Now].gdp / moments[moments.Count - 1].gdp, unit = Math.Pow(10, Math.Floor(Math.Log10(worth)) - 1);
                return unit * Math.Round(worth / unit);
            }
        }

        /// <summary>What one leaf stands for, in words.</summary>
        public override string Light
        {
            get
            {
                Say();
                return light;
            }
        }

        /// <summary>Of whom the Tree of the year speaks: from 2015 to today it changes from one land to the whole world, and that is said as large as the year.</summary>
        internal static string Land => ChainYearsLayer.Open ? "" : ChainCrossing.Name ?? Standing;

        static string Standing => ChainState.Net == null ? "" : ChainState.Net.Today ? "The world" : ChainState.Net.Moments[ChainState.Net.Now].land == "USA" ? "United States" : ChainWords.Place(ChainState.Net);

        string light = "";
        int told = -1;

        void Say()
        {
            if (net == null || told == net.Now) return;
            told = net.Now;
            light = $"One plate is ${ChainWords.Count(LeafWorth)} that {(net.Today ? "stays there in a year" : "stayed there in the year")}";
        }

        // ---- the names of the first glance

        readonly Dictionary<int, float> firsts = new Dictionary<int, float>();

        public override float Weight(ChainNet.Node node)
        {
            Laid();
            return firsts.TryGetValue(node.Index, out float first) ? first : Mathf.Clamp(Mathf.Sqrt((float)Whole.Own[node.Index]), 0.01f, 700);
        }

        /// <summary>
        /// Always there, and first: the peak, the three narrowest places on the way down from it, what carries most, and the strongest
        /// root of the mind. Then the largest crowns, and the strongest roots of matter and of life: so far at rest. Closer the richest,
        /// the next crowns, and the rest of the way down.
        /// </summary>
        void Rank()
        {
            firsts.Clear();
            float next = 1000;
            void Name(int i)
            {
                if (i >= 0 && !firsts.ContainsKey(i)) firsts[i] = next--;
            }

            List<int> all = new List<int>();
            for (int i = 0; i < Whole.Grows.Length; i++)
            {
                // people at work have their firms' and trades' names, but for those everything stands on
                if (Whole.Grows[i] && (net.Nodes[i].kind != "class" || Whole.Root[i])) all.Add(i);
            }

            List<int> Most(Func<int, bool> which, Func<int, double> of)
            {
                List<int> most = all.FindAll(i => which(i) && of(i) > 0);
                most.Sort((a, b) => of(b) != of(a) ? of(b).CompareTo(of(a)) : a.CompareTo(b));
                return most;
            }

            void Names(List<int> of, int from, int to)
            {
                for (int k = from; k < to && k < of.Count; k++) Name(of[k]);
            }

            // the root through which most matter (0), life (1) or knowledge (2) comes up
            void Root(int of) => Names(Most(i => Whole.Root[i], i => Whole.Load[i] * net.Nodes[i].works[of]), 0, 1);
            List<int> large = Most(i => !Whole.Root[i], i => Whole.Own[i]), rich = Most(i => true, i => net.Nodes[i].gold);
            Name(Whole.Peak);
            Names(new List<int>(Whole.Line).FindAll(i => i != Whole.Peak && net.Nodes[i].gate > 0.6f && !Whole.Root[i]), 0, 3);
            Name(Whole.Trunk);
            Root(2);
            Names(large, 0, 6);
            Root(0);
            Root(1);
            Names(rich, 0, 2);
            Names(large, 6, 8);
            Names(rich, 2, 4);
            foreach (int i in Whole.Line) Name(i);
            Names(Most(i => Whole.Root[i], i => Whole.Load[i]), 1, 4);
        }
    }
}
