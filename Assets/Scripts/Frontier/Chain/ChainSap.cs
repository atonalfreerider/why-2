using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the shaders of the wood read beside the tables of the chain (ChSap.hlsl): for each limb how far its sap has fallen, how
    /// bright and how broad it is and how much of it still runs, where nobody can go round and the wood is drawn together, and from
    /// where its turns are counted. When a year or a pick changes, all of it glides from what it was. Main thread.
    /// </summary>
    public sealed partial class ChainSap
    {
        /// <summary>How many necks have a ring of steel at the first glance.</summary>
        public const int Rings = 7;

        /// <summary>How many necks are found for that, whoever draws the steel round them.</summary>
        const int Necks = 7;

        const int Rows = 13, Steps = ChainGpu.WaySteps, Finer = 4;

        /// <summary>Seconds a drop needs from who pays to who is paid: of the shortest limb, and of a long one.</summary>
        const float Shortest = 6, Longest = 12;

        /// <summary>The sap is counted anew after so many lengths: every pattern in it fits a whole number of times.</summary>
        const double Round = 3072;

        /// <summary>
        /// How bright the sap is at the first glance: on the way down from the peak, where most money falls, elsewhere in the crown of the
        /// tree, and in all others.
        /// </summary>
        const float OnTheWay = 1, Much = 0.62f, High = 0.32f, Least = 0.22f;

        /// <summary>
        /// How broad the money is that falls in a limb where nobody has counted it, as a part of the limb: a middle one of all that are known.
        /// </summary>
        const float Uncounted = 0.25f;

        /// <summary>How bright the bark is at the first glance, in the crown of the tree and below it.</summary>
        const float Crown = 1.5f, Below = 1;

        /// <summary>How broad a limb is over who is paid and under who pays, as a part of what the form says (ChBreadth).</summary>
        const float Foot = 1.10f, Top = 0.74f;

        /// <summary>How far a limb is still drawn together at its very foot under the narrowest neck (ChWrist).</summary>
        const float Narrow = 0.48f;

        /// <summary>How much of its breadth a limb has at its foot at least, on something thinner than it is, and at most, on something thicker.</summary>
        const float Narrowest = 0.55f, Widest = 1.3f;

        /// <summary>Months the end of the sap needs from the top of a limb to its foot when it runs dry.</summary>
        const float Runs = 2;

        /// <summary>Seconds in which the twigs, the knot and the root of a thing come and go.</summary>
        const float Goes = 0.3f;

        /// <summary>
        /// When a year or a pick changes, as parts of the time that takes (ChainState.Settled01): until <see cref="Early"/> what is gone draws
        /// back, and from then on what is new grows; what stays changes from its old limb to its new one when it has nearly come to its
        /// place. One limb takes so long, and the longest row of limbs one on the other; the twigs of a crown go before its limb does.
        /// </summary>
        const float Early = 0.40f, Late = 0.55f, One = 0.22f, Most = 0.42f, Twig = 0.13f;

        /// <summary>Coming from the map, the wood has reached the last crown after this part of the way.</summary>
        const float Grows = 0.84f;

        /// <summary>
        /// Seconds after which everything has glided to where it shall be. From then on nothing is written but how long that is ago: the
        /// shaders reckon themselves how far the drops have fallen since. After so many seconds it is all written once more.
        /// </summary>
        const float Settles = 3.5f, Rests = 60;

        static readonly int SapId = Shader.PropertyToID("_ChSap"), WayId = Shader.PropertyToID("_ChSapWay"), SinceId = Shader.PropertyToID("_ChSapSince");

        /// <summary>The one in use (null: no wood).</summary>
        public static ChainSap Now { get; private set; }

        /// <summary>
        /// The necks a state can close, the strongest first, at most <see cref="Necks"/>: the limb, and how far along it the neck is, 0 at who
        /// pays, 1 at who is paid. Of each thing whose trade a state can stop (an export control, a sanction, a licence, a strait) the
        /// strength of that gate times how hard it is to go round the thing decides; the neck is on the thickest limb out of it that is one.
        /// </summary>
        public IReadOnlyList<(ChainNet.Link limb, float at)> Closable => closable;

        /// <summary>What there is to know of a limb: as it shall be, and as it is on the way there.</summary>
        struct Limb
        {
            public float Whole, Shine, Band, Neck, Low, High, Tip, Root, Gate, Under, Goods, Tone;
            public Vector3 Hold, Wood, Sap;
            public Vector4 Lean;

            public static void Glide(ref Limb a, in Limb to, float near)
            {
                a.Whole = Mathf.Lerp(a.Whole, to.Whole, near);
                a.Shine = Mathf.Lerp(a.Shine, to.Shine, near);
                a.Band = Mathf.Lerp(a.Band, to.Band, near);
                a.Neck = Mathf.Lerp(a.Neck, to.Neck, near);
                a.Low = Mathf.Lerp(a.Low, to.Low, near);
                a.High = Mathf.Lerp(a.High, to.High, near);
                a.Tip = Mathf.Lerp(a.Tip, to.Tip, near);
                a.Root = Mathf.Lerp(a.Root, to.Root, near);
                a.Gate = Mathf.Lerp(a.Gate, to.Gate, near);
                a.Under = Mathf.Lerp(a.Under, to.Under, near);
                a.Goods = Mathf.Lerp(a.Goods, to.Goods, near);
                a.Tone = Mathf.Lerp(a.Tone, to.Tone, near);
                a.Hold = Vector3.Lerp(a.Hold, to.Hold, near);
                a.Wood = Vector3.Lerp(a.Wood, to.Wood, near);
                a.Sap = Vector3.Lerp(a.Sap, to.Sap, near);
                a.Lean = Vector4.Lerp(a.Lean, to.Lean, near);
            }
        }

        /// <summary>
        /// What has been reckoned from the way of a limb, and for which way, how thick a limb and which crowns at its ends that was: as long as
        /// they stay it holds, also where all of it is only moved. When a stop begins few limbs are new, and behind what is picked none.
        /// </summary>
        struct Kept
        {
            public Vector3[] Way;
            public float Thick, Whole, Clear, Under;
            public Vector3 Hold;
            public Vector3 Paid, Pays;
            public Vector4 Size, Rings;

            public bool Same(in Kept o) =>
                Way == o.Way && Thick == o.Thick && Size == o.Size && (Paid - o.Paid).sqrMagnitude < 1e-9f && (Pays - o.Pays).sqrMagnitude < 1e-9f;
        }

        readonly ChainNet net;
        readonly Kept[] kept;
        readonly Limb[] now, to;
        readonly double[] fallen;
        readonly Vector4[] flow;
        readonly Vector2[] dry;
        readonly bool[] had;
        readonly List<int> live = new List<int>();
        readonly float[] glided, begins, lasts, begun, lengths, carried, free, leaves;
        readonly Vector4[] texels;
        readonly Vector4[] before;
        readonly Texture2D table, ways;
        readonly List<(ChainNet.Link limb, float at)> closable = new List<(ChainNet.Link, float)>();
        readonly Vector3[] tangents = new Vector3[Steps];
        readonly float[] along = new float[Steps], rooms = new float[Steps];
        readonly float[] above, feet, tops, knot, below, most, there, comes, sunk, falls, bends = new float[Steps];
        readonly Vector3[] grain, over, under, wood;
        readonly bool[] rooted, stood, stands, borne, fresh;

        // which limb is the thickest under each thing, and the thickest on it (-1: none); the chance the pattern of each limb is made from; whose
        // strands run on into it and into the knot of each thing, and how much of that is there; how thick it is
        readonly int[] stem, bears, mark, runsOn, joins;
        readonly float[] running, joined, broad;
        readonly float[] dense = new float[(Steps - 1) * Finer + 1], wrists = new float[(Steps - 1) * Finer], ends = new float[(Steps - 1) * Finer];
        readonly int width;
        int laid = -1, crown = -1, year = -1;
        float pace, awake, turned;
        double clock, since;

        public ChainSap(ChainNet net)
        {
            this.net = net;
            int l = width = Mathf.Max(1, net.Links.Count, net.Nodes.Count);
            kept = new Kept[l];
            now = new Limb[l];
            to = new Limb[l];
            fallen = new double[l];
            flow = new Vector4[l];
            dry = new Vector2[l];
            had = new bool[l];
            begins = new float[l];
            lasts = new float[l];
            above = new float[Mathf.Max(1, net.Nodes.Count)];
            feet = new float[above.Length];
            tops = new float[above.Length];
            knot = new float[above.Length];
            below = new float[above.Length];
            most = new float[above.Length];
            there = new float[above.Length];
            comes = new float[above.Length];
            sunk = new float[l];
            falls = new float[l];
            fresh = new bool[l];
            wood = new Vector3[above.Length];
            grain = new Vector3[above.Length];
            over = new Vector3[above.Length];
            under = new Vector3[above.Length];
            rooted = new bool[above.Length];
            stood = new bool[above.Length];
            stands = new bool[above.Length];
            borne = new bool[above.Length];
            stem = new int[above.Length];
            bears = new int[above.Length];
            joins = new int[above.Length];
            joined = new float[above.Length];
            mark = new int[l];
            runsOn = new int[l];
            running = new float[l];
            broad = new float[l];
            for (int i = 0; i < l; i++) mark[i] = i;
            Array.Fill(runsOn, -1);
            Array.Fill(joins, -1);
            begun = new float[l];
            lengths = new float[above.Length];
            carried = new float[above.Length];
            free = new float[above.Length];
            leaves = new float[above.Length];
            glided = new float[Mathf.Max(1, net.Nodes.Count)];
            Array.Fill(glided, 1f);
            texels = new Vector4[l * Rows];
            before = new Vector4[l * Steps];
            table = Make("ChainSap", l, Rows, TextureFormat.RGBAFloat);
            ways = Make("ChainSapWays", Steps, l, TextureFormat.RGBAFloat);
            Now = this;
        }

        static Texture2D Make(string name, int w, int h, TextureFormat format) =>
            new Texture2D(w, h, format, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        public void Clear()
        {
            UnityEngine.Object.Destroy(table);
            UnityEngine.Object.Destroy(ways);
            if (Now == this) Now = null;
        }

        // ---- when something is laid out anew

        void Lay(ChainForm form)
        {
            laid = ChainRoot.Version;
            // out of sight everything is at once where it shall be
            turned = ChainGpu.Now.Glided[0] < 1 ? 0 : 1;
            for (int i = 0; i < stood.Length; i++) stood[i] = There(i);
            // how thick all is together that comes down to a thing from above, and the thickest of it; how thick the wood is that it stands on;
            // which way the wood runs there (on from the thickest limb over it into the thickest under it), and what it is made of: the same as
            // the thickest of all
            Array.Clear(above, 0, above.Length);
            Array.Clear(feet, 0, feet.Length);
            Array.Clear(tops, 0, tops.Length);
            Array.Clear(below, 0, below.Length);
            Array.Clear(most, 0, most.Length);
            Array.Clear(grain, 0, grain.Length);
            Array.Clear(over, 0, over.Length);
            Array.Clear(under, 0, under.Length);
            Array.Fill(stem, -1);
            Array.Fill(bears, -1);
            foreach (ChainNet.Link l in net.Links)
            {
                if (!Drawn(form, l) || !(Way(form, l) is Vector3[] way)) continue;
                float all = form.Thick(l), thick = Foot * all * (1 - Narrow * Gate(l.Gate, all, form.Of(l.From).Fibre));
                above[l.from] = Mathf.Sqrt(above[l.from] * above[l.from] + thick * thick);
                Made(l.from, all, form.Made(l));
                Made(l.to, all, form.Made(l));
                if (thick > feet[l.from])
                {
                    feet[l.from] = thick;
                    bears[l.from] = l.Index;
                    grain[l.from] += (way[Steps - 1] - way[Steps - 4]).normalized - over[l.from];
                    over[l.from] = (way[Steps - 1] - way[Steps - 4]).normalized;
                }

                if (all <= below[l.to]) continue;
                below[l.to] = all;
                stem[l.to] = l.Index;
                grain[l.to] += (way[3] - way[0]).normalized - under[l.to];
                under[l.to] = (way[3] - way[0]).normalized;
            }

            foreach (ChainNet.Link l in net.Links)
            {
                int i = l.Index, k = i * Steps;
                // one that is still growing goes on from there
                fresh[i] &= had[i];
                if (fresh[i]) begun[i] = texels[10 * width + i].x;
                if (!Drawn(form, l) || !(Way(form, l, out Vector3[] lain) is Vector3[] way)) continue;
                int o = ChainGpu.Now.Took[i];
                if (!had[i] && o >= 0 && (had[o] || lasts[o] > 0))
                {
                    // it goes on from the one between the same two in another year, or from itself where it had not quite gone yet
                    (now[i], fallen[i], falls[i], flow[i], dry[i], mark[i], runsOn[i], running[i]) = (now[o], fallen[o], falls[o], flow[o], dry[o], mark[o], runsOn[o], running[o]);
                    (had[o], lasts[o], had[i]) = (false, 0, true);
                    kept[i] = default;
                    if (o != i) Array.Copy(before, o * Steps, before, k, Steps);
                    begun[i] = texels[10 * width + o].x;
                    fresh[i] = begun[i] < 1;
                }

                ChainForm.Body paid = form.Of(l.From), pays = form.Of(l.To);
                float thick = broad[i] = form.Thick(l);
                Kept wants = new Kept { Way = lain, Thick = thick, Paid = paid.At - way[0], Pays = pays.At - way[0], Size = new Vector4(paid.Broad, paid.Tall, pays.Broad, pays.Tall) };
                ref Kept lie = ref kept[i];
                bool same = had[i] && lie.Same(wants);
                if (!same)
                {
                    lie = wants;
                    (lie.Whole, lie.Hold, lie.Clear, lie.Under) = (Measure(way), Hold(), Over(paid, way), Under(pays, way));
                    Room(thick);
                }

                for (int s = 0; s < Steps; s++)
                {
                    Vector4 b = before[k + s];
                    float want = s / (Steps - 1f), part = Mathf.Lerp(glided[l.to], glided[l.from], want), at = same ? b.y : along[s] / lie.Whole, room = same ? b.w % 1 / 0.999f : rooms[s];
                    float was = had[i] ? Mathf.Lerp(Mathf.Floor(b.w) / 1023, b.w % 1 / 0.999f, part) : room;
                    before[k + s] = new Vector4(had[i] ? Mathf.Lerp(b.x, b.y, part) : at, at, same ? b.z : want, Mathf.Round(1023 * was) + 0.999f * Mathf.Min(room, 0.9999f));
                }

                Vector4 made = form.Made(l);
                Limb a = new Limb { Whole = lie.Whole, Hold = lie.Hold, Wood = made, Sap = Paid(l) };
                // the neck lies just over the crown of who is paid, or over the stone, and takes no more room than there is
                float swell = Swell(paid.Fibre), whole = lie.Whole, clear = lie.Clear, open = Mathf.Max(0, whole - lie.Under - clear);
                a.Low = Mathf.Min(0.17f * swell + 1.2f * thick, 0.15f * whole, Mathf.Max(0.45f * open, 0.03f * swell));
                a.Neck = Mathf.Min(Mathf.Max(clear + a.Low, 1.8f * a.Low), 0.9f * whole);
                a.High = Mathf.Max(0.15f * swell + 0.45f * thick, 0.22f * whole);
                // its upper end runs out into what stands on it: the twigs of a crown, and the limbs that come down there
                a.Gate = Gate(l.Gate, thick, paid.Fibre);
                a.Under = Gate(l.To.gate, thick, paid.Fibre);
                float open_ = (whole - a.Neck) / a.Low, end = Mathf.Max(1e-5f, Top * thick * (1 - 0.78f * a.Gate * Mathf.Exp(-0.28f * open_ * open_)) * (1 - 0.38f * a.Under));
                a.Tip = Mathf.Clamp(Mathf.Max(above[l.to], Twigs(form, l.To)) / end, 0.3f, thick < below[l.to] ? 1 : Mathf.Max(Mathf.Clamp(above[l.to] / end, 1, 1.4f), Mathf.Min(feet[l.to] / end, 2)));
                Vector3 off = form.Of(l.To).Foot - way[0];
                off *= Mathf.Max(0, 1 - Mathf.Max(0, above[l.to] - 0.5f * a.Tip * end) / Mathf.Max(off.magnitude, 1e-5f));
                a.Lean = new Vector4(off.x, off.y, off.z, Mathf.Min(0.5f * whole, Mathf.Max(3 * thick, 4 * off.magnitude)));
                tops[l.to] = Mathf.Max(tops[l.to], Mathf.Min(a.Tip * end, 1.2f * (before[k].w % 1 / 0.999f) * thick));
                to[i] = a;
                Vector4 rings = new Vector4(a.Neck, a.Low, a.High, a.Gate);
                if (!same || lie.Rings != rings)
                {
                    if (same) Measure(way);
                    lie.Rings = rings;
                    Spread(l);
                }

                if (!had[i])
                {
                    fresh[i] = turned < 1;
                    begun[i] = 0;
                    now[i] = a;
                    running[i] = 0;
                    runsOn[i] = -1;
                    flow[i] = Vector4.one;
                    fallen[i] = Round * ((i * 0.6180339887) % 1);
                    had[i] = true;
                }
            }

            // the foot of a limb runs into what it stands on: where that is thinner it is, where it is thicker the thickest limb on it flares
            foreach (ChainNet.Link l in net.Links)
            {
                if (!Drawn(form, l) || !had[l.Index]) continue;
                // the limb whose strands run on into it may have been handed on to this year
                if (stem[l.from] >= 0 && runsOn[l.Index] == Under(ChainGpu.Now.Took[stem[l.from]])) runsOn[l.Index] = Under(stem[l.from]);
                float root = tops[l.from] > 0 ? Mathf.Clamp(tops[l.from] / Mathf.Max(1e-5f, Foot * form.Thick(l) * (1 - Narrow * to[l.Index].Gate)), Narrowest, bears[l.from] == l.Index ? Widest : 1) : 1;
                to[l.Index].Root = root;
                if (now[l.Index].Root <= 0) now[l.Index].Root = root;
            }

            foreach (ChainNet.Node n in net.Nodes)
            {
                int i = n.Index;
                if (stem[i] >= 0 && joins[i] == Under(ChainGpu.Now.Took[stem[i]])) joins[i] = Under(stem[i]);
                if (stem[i] < 0 && bears[i] >= 0 && joins[i] == On(ChainGpu.Now.Took[bears[i]])) joins[i] = On(bears[i]);
                stands[i] = n.Here && (tops[i] > 0 || feet[i] > 0 || form.Leaves(n).x > 0.5f);
                // where limbs meet the wood is as thick as they are; where they turn sharply it is their elbow
                knot[i] = Mathf.Max(tops[i], tops[i] > 0 ? Narrowest * feet[i] : feet[i]) * (tops[i] > 0 ? Mathf.Lerp(1, 0.92f, Mathf.InverseLerp(0.3f, 0.9f, Vector3.Dot(over[i], under[i]))) : 0.92f);
                // what stands on nothing else stands in the ground
                rooted[i] = n.Here && knot[i] > 0 && (form.Leaves(n).w > 0.5f || below[i] <= 0 && form.Of(n).Foot.y < form.Ground + 0.2f);
                if (n.Here && knot[i] <= 0) knot[i] = 0.55f * Twigs(form, n);
                grain[i] = grain[i].sqrMagnitude > 0.01f ? grain[i].normalized : Vector3.down;
                if (n.Here && most[i] <= 0) wood[i] = new Vector3(n.works[0], n.works[1], n.works[2]);
            }

            live.Clear();
            foreach (ChainNet.Link l in net.Links)
            {
                int i = l.Index;
                bool here = had[i] || lasts[i] > 0;
                begins[i] = lasts[i] = 0;
                if (!here) continue;
                live.Add(i);
                if (Drawn(form, l)) continue;
                // it goes as it is, also when it had not quite grown yet, or was going already
                had[i] = false;
                begun[i] = texels[10 * width + i].x;
                to[i] = now[i];
                for (int s = 0, k = i * Steps; s < Steps; s++, k++)
                {
                    Vector4 b = before[k];
                    b.x = b.y = Mathf.Lerp(b.x, b.y, Mathf.Lerp(glided[l.to], glided[l.from], s / (Steps - 1f)));
                    before[k] = b;
                }
            }

            ways.SetPixelData(before, 0);
            ways.Apply(false, false);
            Come(form);
            Rank(form);
            Close(form);
            awake = Settles;
        }

        /// <summary>A knot is of the same wood as the thickest limb that meets others there.</summary>
        void Made(int node, float thick, Vector3 works)
        {
            if (thick <= most[node]) return;
            most[node] = thick;
            wood[node] = works;
        }

        bool Drawn(ChainForm form, ChainNet.Link l) => l.Moment == net.Now && form.Thick(l) > 0;

        /// <summary>
        /// When everything comes and goes. From the map the wood grows out of the ground everywhere equally fast, and a limb begins where the
        /// one under it has just arrived (<see cref="comes"/>, parts of the way). After a change new wood grows from what was there before
        /// out to its tips, and what is gone draws back from its tips; whoever stays is carried all the time, for an old limb goes only when
        /// the new one has come.
        /// </summary>
        void Come(ChainForm form)
        {
            pace = Grows / Paths(form, comes, Row.All);
            for (int i = 0; i < comes.Length; i++) comes[i] *= pace;
            Array.Clear(carried, 0, carried.Length);
            Array.Clear(free, 0, free.Length);
            bool another = year >= 0 && year != net.Now;
            float late = another ? Late : 0;
            year = net.Now;
            // a crown that stood there without any wood gets its limb first of all
            Array.Clear(borne, 0, borne.Length);
            foreach (int i in live) borne[net.Links[i].to] |= !fresh[i] || !had[i];
            float all = Paths(form, lengths, Row.New), fast = Mathf.Clamp(0.08f * all, One, Most) / all;
            foreach (int i in live)
            {
                if (!fresh[i]) continue;
                ChainNet.Link l = net.Links[i];
                lasts[i] = stood[l.to] ? One : Mathf.Min(One, fast * to[i].Whole);
                // one that had begun to grow before goes on at once, as fast
                begins[i] = begun[i] > 0 ? -begun[i] * lasts[i] : Mathf.Min(1 - lasts[i], stood[l.from] && stood[l.to] ? borne[l.to] ? late : 0 : Early + fast * lengths[l.from]);
                if (form.Thick(l) >= below[l.to]) carried[l.to] = begins[i] + lasts[i];
            }

            if (another) FromTheGround(form);

            all = Paths(form, lengths, Row.Gone);
            fast = Mathf.Clamp(0.08f * all, One, Early - Twig) / all;
            for (int pass = 0; pass <= net.Top; pass++)
            {
                foreach (int i in live)
                {
                    if (had[i]) continue;
                    ChainNet.Link l = net.Links[i];
                    bool stays = stands[l.to];
                    lasts[i] = stays ? One : Mathf.Max(0.05f, fast * to[i].Whole);
                    // not before what it carries has another limb, or everything that stands on that has gone; at once if it carries nothing yet
                    float from = begun[i] < 1 || !stood[l.to] ? 0 : stays ? carried[l.to] > 0 ? Mathf.Max(free[l.to], carried[l.to] - 0.04f) : free[l.to] : Mathf.Max(free[l.to], Twig + fast * (all - lengths[l.from] - to[i].Whole));
                    begins[i] = from = Mathf.Min(0.93f, from);
                    lasts[i] = Mathf.Min(lasts[i], 0.98f - from);
                    free[l.from] = Mathf.Max(free[l.from], begins[i] + lasts[i]);
                }
            }

            Array.Copy(free, leaves, free.Length);
            foreach (int i in live)
            {
                if (!had[i]) leaves[net.Links[i].to] = 0;
            }

            foreach (int i in live)
            {
                if (!had[i]) leaves[net.Links[i].to] = Mathf.Max(leaves[net.Links[i].to], begins[i] - Twig);
            }
        }

        /// <summary>By when the wood has come up to each thing, as a part of the time a year takes to change; on the way from the ground, 0.</summary>
        float[] reached = Array.Empty<float>();

        /// <summary>So much of that time the longest way of new wood takes, and no limb comes later than this.</summary>
        const float Rising = 0.62f, Last = 0.78f;

        /// <summary>
        /// Another year grows from the ground up: no new limb begins before the wood under it has arrived, the trunk and the limbs first,
        /// and whoever stands at the end of one opens then (<see cref="Comes"/>). So nothing ever hangs in the air.
        /// </summary>
        void FromTheGround(ChainForm form)
        {
            if (reached.Length != carried.Length) reached = new float[carried.Length];
            Array.Clear(reached, 0, reached.Length);
            float longest = Paths(form, lengths, Row.All);
            for (int pass = 0; pass <= 2 * net.Top + 2; pass++)
            {
                bool any = false;
                foreach (int i in live)
                {
                    if (!had[i]) continue;
                    ChainNet.Link l = net.Links[i];
                    float ends = reached[l.from];
                    if (fresh[i])
                    {
                        lasts[i] = Mathf.Clamp(Rising * to[i].Whole / longest, 0.05f, 0.30f);
                        begins[i] = begun[i] > 0 ? -begun[i] * lasts[i] : Mathf.Min(reached[l.from], Last - lasts[i]);
                        ends = begins[i] + lasts[i];
                    }

                    if (form.Thick(l) < below[l.to] || ends <= reached[l.to] + 1e-4f) continue;
                    reached[l.to] = ends;
                    any = true;
                }

                if (!any) break;
            }

            // a thing to which no new wood comes is there already; 0 would say that it is not known
            for (int i = 0; i < carried.Length; i++) carried[i] = reached[i] > 0 ? reached[i] : 0.02f;
        }

        /// <summary>Which limbs stand one on the other in a row: the thickest under each thing, only those that bring up something new, or those that are gone.</summary>
        enum Row { All, New, Gone }

        /// <summary>How much wood lies under each thing in such a row; the most of all.</summary>
        float Paths(ChainForm form, float[] under, Row row)
        {
            Array.Clear(under, 0, under.Length);
            float most = 1e-4f;
            for (int pass = 0; pass <= net.Top; pass++)
            {
                bool any = false;
                foreach (int i in live)
                {
                    ChainNet.Link l = net.Links[i];
                    if (row == Row.Gone ? had[i] || stands[l.to] : !had[i] || form.Thick(l) < below[l.to] || row == Row.New && (!fresh[i] || stood[l.to])) continue;
                    float at = under[l.from] + to[i].Whole;
                    if (at <= under[l.to] + 1e-4f) continue;
                    under[l.to] = at;
                    most = Mathf.Max(most, at);
                    any = true;
                }

                if (!any) break;
            }

            return most;
        }

        /// <summary>How far the wood is drawn together, 0 to 1, for how hard it is to go round someone: a mighty limb less than a thin one.</summary>
        static float Gate(float gate, float thick, float fibre) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.40f, 0.95f, gate)) * Mathf.Lerp(1, 0.7f, Mathf.InverseLerp(0.05f, 0.11f, thick / Swell(fibre)));

        /// <summary>How thick the twigs of a crown are together.</summary>
        static float Twigs(ChainForm form, ChainNet.Node n)
        {
            float leaves = form.Leaves(n).x;
            return leaves > 0 ? 1.2f * form.Of(n).Fibre * Mathf.Sqrt(leaves) + 0.002f : 0;
        }

        /// <summary>
        /// How much of its breadth a limb can have at each of its places: where it turns sharply it would lie in itself, and is thinner; and
        /// a short one is never a ball.
        /// </summary>
        void Room(float thick)
        {
            float broad = Mathf.Max(1.2f * thick, 1e-5f), most = Mathf.Min(1, 0.25f * along[Steps - 1] / broad);
            for (int s = 0, a = 0, b = 0; s < Steps; s++)
            {
                while (a < s && along[s] - along[a] > broad) a++;
                b = Mathf.Max(b, s);
                while (b < Steps - 1 && along[b] - along[s] < broad) b++;
                float turn = Vector3.Angle(tangents[a], tangents[b]) * Mathf.Deg2Rad;
                rooms[s] = Mathf.Min(most, 0.85f * (along[b] - along[a]) / Mathf.Max(turn, 1e-3f) / broad);
            }

            // it grows thicker again softly on both sides
            for (int s = 1; s < Steps; s++) rooms[s] = Mathf.Min(rooms[s], rooms[s - 1] + 0.5f * (along[s] - along[s - 1]) / broad);
            for (int s = Steps - 2; s >= 0; s--) rooms[s] = Mathf.Min(rooms[s], rooms[s + 1] + 0.5f * (along[s + 1] - along[s]) / broad);
        }

        /// <summary>
        /// Where along the limb just measured its rings stand (0 at who pays): closer where it bends, where it is drawn together and under who
        /// pays, as far down as the cup of who pays reaches.
        /// </summary>
        void Spread(ChainNet.Link l)
        {
            Limb a = to[l.Index];
            float sink = sunk[l.Index] = ChainGpu.Now.More[l.to].x;
            int all = dense.Length - 1;
            float turns = 1e-4f, necks = 1e-6f, tops = 1e-6f, whole = Mathf.Max(1e-4f, along[Steps - 1]);
            for (int s = 0; s < Steps - 1; s++) turns += bends[s] = Vector3.Angle(tangents[s], tangents[s + 1]) * Mathf.Deg2Rad;

            // first how much of each there is, then how much of all lies before each place
            for (int j = 0; j < all; j++)
            {
                int s = j / Finer;
                float step = (along[s + 1] - along[s]) / Finer, from = along[s] + step * (j % Finer + 0.5f);
                // over the narrowest place it opens more slowly than under it (ChWrist)
                float x = (whole - from - a.Neck) / (1.7f * a.Low), y = Mathf.Max(0, from - sink) / a.High;
                x *= x * (x > 0 ? 0.28f : 1);
                necks += wrists[j] = x < 8 ? step * Mathf.Exp(-x) : 0;
                tops += ends[j] = y < 3 ? step * Mathf.Exp(-y * y) : 0;
            }

            for (int j = 0; j < all; j++)
            {
                int s = j / Finer;
                dense[j + 1] = dense[j] + 0.45f * (along[s + 1] - along[s]) / Finer / whole + 0.40f * Mathf.Min(1, turns / 2) * bends[s] / Finer / turns + 0.25f * Mathf.Min(1, 4 * a.Gate) * wrists[j] / necks + 0.10f * ends[j] / tops;
            }

            for (int s = 0, j = 0; s < Steps; s++)
            {
                float want = dense[all] * s / (Steps - 1);
                while (j < all - 1 && dense[j + 1] < want) j++;
                before[l.Index * Steps + s].z = (j + Mathf.InverseLerp(dense[j], dense[j + 1], want)) / all;
            }
        }

        internal static float Swell(float fibre) => Mathf.Pow(Mathf.Max(fibre, 1e-5f) / 0.002f, 0.55f);

        /// <summary>What the money is paid for: the works of who is paid, the strongest of them still stronger.</summary>
        static Vector3 Paid(ChainNet.Link l)
        {
            Vector3 w = new Vector3(Mathf.Pow(l.From.works[0], 2.4f), Mathf.Pow(l.From.works[1], 2.4f), Mathf.Pow(l.From.works[2], 2.4f));
            return w / Mathf.Max(1e-5f, w.x + w.y + w.z);
        }

        /// <summary>Units from who is paid to where a limb has come out of the crown it starts under.</summary>
        float Over(in ChainForm.Body b, Vector3[] way)
        {
            for (int s = 0; s < Steps; s++)
            {
                if (Inside(b, way[s])) return along[Steps - 1] - along[s];
            }

            return 0;
        }

        /// <summary>Units from who pays to where a limb has left the crown it ends under.</summary>
        float Under(in ChainForm.Body b, Vector3[] way)
        {
            for (int s = Steps - 1; s >= 0; s--)
            {
                if (Inside(b, way[s])) return along[s];
            }

            return 0;
        }

        static bool Inside(in ChainForm.Body b, Vector3 q)
        {
            Vector3 d = q - b.At;
            float r = Mathf.Max(b.Broad, 1e-4f), h = Mathf.Max(b.Tall, 1e-4f);
            return (d.x * d.x + d.z * d.z) / (r * r) + d.y * d.y / (h * h) < 1.3f;
        }

        /// <summary>How long a way is, and where it goes at each of its places.</summary>
        float Measure(Vector3[] way)
        {
            along[0] = 0;
            for (int s = 1; s < Steps; s++) along[s] = along[s - 1] + (way[s] - way[s - 1]).magnitude;
            for (int s = 0; s < Steps; s++) tangents[s] = (way[Mathf.Min(s + 1, Steps - 1)] - way[Mathf.Max(s - 1, 0)]).normalized;
            return Mathf.Max(1e-4f, along[Steps - 1]);
        }

        /// <summary>
        /// The direction that the way just measured never runs along: turns counted from there do not twist the bark. Away from the viewer
        /// where that will do.
        /// </summary>
        Vector3 Hold()
        {
            Vector3 best = Vector3.forward;
            float least = float.PositiveInfinity;
            for (int c = 0; c < 26; c++)
            {
                float y = c / 26f, turn = c * 2.39996323f, r = Mathf.Sqrt(1 - y * y), most = 0;
                Vector3 e = c == 0 ? Vector3.forward : new Vector3(r * Mathf.Cos(turn), r * Mathf.Sin(turn), y);
                for (int s = 0; s < Steps; s += 2) most = Mathf.Max(most, Mathf.Abs(Vector3.Dot(tangents[s], e)));
                most += 0.25f * (1 - Mathf.Abs(e.z));
                if (c == 0 && most < 0.8f) return e;
                if (most < least) (least, best) = (most, e);
            }

            return best;
        }

        readonly List<ChainNet.Link> all = new List<ChainNet.Link>();
        float[] first = Array.Empty<float>();

        /// <summary>How bright the sap of each limb is at the first glance: a few shine, all others only glow.</summary>
        void Rank(ChainForm form)
        {
            if (first.Length != now.Length) first = new float[now.Length];
            all.Clear();
            crown = form.Peak >= 0 ? net.Nodes[form.Peak].chain : -1;
            foreach (ChainNet.Link l in net.Links)
            {
                first[l.Index] = l.To.chain == crown ? High : Least;
                if (Drawn(form, l)) all.Add(l);
            }

            all.Sort((a, b) => b.Size.CompareTo(a.Size));
            for (int k = 0; k < all.Count; k++) first[all[k].Index] = Mathf.Lerp(first[all[k].Index], Much, Mathf.Pow(0.88f, Mathf.Max(0, k - 5)));
            foreach (ChainNet.Link l in form.Stair) first[l.Index] = OnTheWay;
        }

        /// <summary>The seven necks that a state can close.</summary>
        void Close(ChainForm form)
        {
            closable.Clear();
            List<(float value, int node)> gates = new List<(float, int)>();
            foreach (ChainNet.Gate g in net.Gates)
            {
                if (g.node < 0 || !net.Nodes[g.node].Here || !(g.kind == "export control" || g.kind == "sanction" || g.kind == "licence" || g.kind == "strait")) continue;
                float value = g.strength * net.Nodes[g.node].gate;
                int at = gates.FindIndex(o => o.node == g.node);
                if (at < 0) gates.Add((value, g.node));
                else if (value > gates[at].value) gates[at] = (value, g.node);
            }

            gates.Sort((a, b) => b.value.CompareTo(a.value));
            foreach ((float _, int node) in gates)
            {
                ChainNet.Link best = null;
                foreach (ChainNet.Link l in net.Nodes[node].Feeds)
                {
                    if (form.Thick(l) <= 0) continue;
                    if (best == null || Seen(form, l) > Seen(form, best)) best = l;
                }

                if (best == null) continue;
                // the place along it that lies as far over who is paid as its neck
                int i = best.Index * Steps;
                float want = 1 - to[best.Index].Neck / to[best.Index].Whole;
                int s = 0;
                while (s < Steps - 2 && before[i + s + 1].y < want) s++;
                closable.Add((best, (s + Mathf.InverseLerp(before[i + s].y, before[i + s + 1].y, want)) / (Steps - 1)));
                if (closable.Count == Necks) return;
            }
        }

        /// <summary>How well one sees that a limb is drawn together.</summary>
        static float Seen(ChainForm form, ChainNet.Link l) => form.Thick(l) * l.Gate * l.Gate;

        // ---- each frame

        /// <summary>How much of the sap of a limb still runs, <paramref name="part"/> of the way down from who pays.</summary>
        static float Flows(ChainShock shock, ChainNet.Link l, float part)
        {
            float month = ChainState.Month - Runs * part;
            return month < 0 ? 1 : shock.Made(l.to, month) * shock.Made(l.from, month);
        }

        /// <summary>How far a limb has grown, from who is paid up to who pays: on the way from the map, and after a change (<see cref="Come"/>).</summary>
        float Grown(ChainNet.Link l)
        {
            int i = l.Index;
            float part = Mathf.Clamp01((turned - begins[i]) / Mathf.Max(0.01f, lasts[i]));
            if (!had[i]) return begun[i] * (1 - part);
            float way = ChainRoot.Shown, from = Mathf.Max(comes[l.from], 0.56f * l.From.level / Mathf.Max(1, net.Top));
            float grown = way >= 1 ? 1 : Mathf.Clamp01((way - from) / Mathf.Max(0.05f, Mathf.Min(1 - from, pace * to[i].Whole)));
            if (!fresh[i]) return grown;
            fresh[i] = part < 1;
            return Mathf.Min(grown, part);
        }

        /// <summary>Whether anything of a thing is seen: its knot, or the twigs of its crown.</summary>
        public bool There(int node) => there[node] > 0;

        /// <summary>When the wood has grown up to a thing that is new, as a part of the time a change takes.</summary>
        public float Comes(int node) => carried[node] > 0 ? carried[node] : 0.7f * Early;

        /// <summary>Whether a limb of another year is still seen: it stays as thick and as bright as it was until it has drawn back.</summary>
        public bool Stays(int link) => had[link] || turned < begins[link] + lasts[link];

        /// <summary>Whether what has stopped has brought up a limb that is not drawn otherwise.</summary>
        bool Missing(ChainForm form)
        {
            for (int i = 0; i < net.Links.Count; i++)
            {
                if (!had[i] && Drawn(form, net.Links[i])) return true;
            }

            return false;
        }


        /// <summary>One frame.</summary>
        public void Write(ChainForm form)
        {
            if (laid != ChainRoot.Version || ChainState.Shock != null && Missing(form)) Lay(form);
            else turned = ChainState.Settled01;

            float dt = GraphTime.Delta;
            since += Math.Min(0.35, Math.Max(0, FlowClock.Seconds - clock));
            clock = FlowClock.Seconds;
            awake = Aim(form) || ChainState.Shock != null || ChainRoot.Shown < 1 ? Settles : awake - dt;
            if (awake > 0 || since > Rests)
            {
                Glide(dt);
                since = 0;
            }

            Shader.SetGlobalFloat(SinceId, (float)since);
        }

        /// <summary>How bright the bark of a thing is, and of the limbs that carry it: all alike when something is picked or has stopped.</summary>
        float Tone(ChainNet.Node n) => ChainState.Main != null || ChainState.Land >= 0 || ChainState.Shock != null ? 1 : n.chain == crown ? Crown : Below;

        /// <summary>What each limb shall become with what is picked and with the cup over it; true while any of that changes.</summary>
        bool Aim(ChainForm form)
        {
            ChainGpu gpu = ChainGpu.Now;
            bool any = ChainState.Main != null || ChainState.Land >= 0 || ChainState.Shock != null, changed = false, moved = false;
            foreach (int i in live)
            {
                ChainNet.Link a = net.Links[i];
                // what is picked: the further from it, the fainter
                float lit = ChainState.LinkLit[i] > 0 ? Mathf.Pow(0.80f, Mathf.Max(0, Mathf.Max(ChainState.Away[a.from], ChainState.Away[a.to]) - 1)) : 0;
                float shine = any ? Mathf.Max(0.9f * lit, Least) : first[i], goods = any ? lit : 0, tone = Tone(a.To);
                float band = a.Size > 0 ? 0.75f * gpu.Fibre[a.from] * Mathf.Sqrt((float)a.Size) : Uncounted * broad[i];
                ref Limb t = ref to[i];
                changed |= shine != t.Shine || goods != t.Goods || tone != t.Tone || band != t.Band || gpu.Glided[a.to] < 1 || gpu.Glided[a.from] < 1;
                (t.Shine, t.Goods, t.Tone, t.Band) = (shine, goods, tone, band);
                // the cup round its upper end has grown or gone: the rings go with it
                if (!had[i] || Mathf.Abs(gpu.More[a.to].x - sunk[i]) <= 0.3f * t.High || !(Way(form, a) is Vector3[] way)) continue;
                Measure(way);
                Spread(a);
                moved = true;
            }

            if (moved)
            {
                ways.SetPixelData(before, 0);
                ways.Apply(false, false);
            }

            return changed || moved;
        }

        /// <summary>A limb whose strands run on, up from its top or down from its foot; -1: none.</summary>
        static int Under(int limb) => limb < 0 ? -1 : 2 * limb;

        static int On(int limb) => limb < 0 ? -1 : 2 * limb + 1;

        /// <summary>
        /// How the strands of another limb run on into a limb or a knot (ChJoint): which one that is and how much of it is there, how far the
        /// turns differ, and where the middle of the one lies beside the middle of the other. When it shall be another one, they first draw
        /// back. at, down: where the limb or the knot begins and which way it goes there, downward; half: half its breadth.
        /// </summary>
        Vector4 Joint(ref int of, ref float much, int want, float dt, Vector3 at, Vector3 down, Vector3 hold, float half)
        {
            if (of != want && much <= 0.01f) of = want;
            much = Mathf.MoveTowards(much, of == want && of >= 0 ? 1 : 0, 4 * dt);
            if (of < 0 || much <= 0) return Vector4.zero;
            ChainGpu gpu = ChainGpu.Now;
            int i = of / 2, last = Steps - 1;
            bool foot = of % 2 == 1;
            Vector3 end = foot ? gpu.Way(i, last) : gpu.Way(i, 0) + (Vector3)now[i].Lean, its = (foot ? end - gpu.Way(i, last - 1) : gpu.Way(i, 1) - gpu.Way(i, 0)).normalized;
            down = down.normalized;
            Vector3 side = Vector3.Cross(its, now[i].Hold).normalized, back = Vector3.Cross(side, its), off = (at - end) / Mathf.Max(half, 1e-5f);
            float turn = 0;
            if (!foot)
            {
                Vector3 mine = Vector3.Cross(down, hold).normalized, turned = Quaternion.FromToRotation(its, down) * side;
                turn = Mathf.Atan2(Vector3.Dot(turned, Vector3.Cross(mine, down)), Vector3.Dot(turned, mine)) / (2 * Mathf.PI);
            }

            return new Vector4((foot ? -1 : 1) * (i + 0.999f * much), turn, Vector3.Dot(off, side), Vector3.Dot(off, back));
        }

        void Glide(float dt)
        {
            ChainGpu gpu = ChainGpu.Now;
            ChainShock shock = ChainState.Shock;
            float near = 1 - Mathf.Exp(-3.5f * dt);
            int l = width;
            for (int k = live.Count - 1; k >= 0; k--)
            {
                int i = live[k];
                ChainNet.Link a = net.Links[i];
                bool here = a.Moment == net.Now;
                Limb.Glide(ref now[i], to[i], near);
                Vector4 f = flow[i], want = shock == null || !here ? Vector4.one : new Vector4(ChainState.Runs(a, 0), ChainState.Runs(a, 1 / 3f), ChainState.Runs(a, 2 / 3f), ChainState.Runs(a, 1));
                // when it runs again it comes back from below
                for (int j = 0; j < 4; j++) f[j] = Mathf.MoveTowards(f[j], want[j], dt * (want[j] < f[j] ? 4 : 0.7f + 0.6f * j));
                flow[i] = f;
                dry[i] = new Vector2(Mathf.MoveTowards(dry[i].x, 1 - Mathf.Sqrt(want.x), 1.2f * dt), Mathf.MoveTowards(dry[i].y, 1 - Mathf.Sqrt(want.w), 1.2f * dt));

                fallen[i] = (fallen[i] + since * falls[i]) % Round;
                float whole = now[i].Whole / Swell(gpu.Fibre[a.from]);
                falls[i] = whole / Mathf.Lerp(Shortest, Longest, Mathf.Clamp01((whole - 0.5f) / 4.5f));
                texels[i] = new Vector4((float)fallen[i], now[i].Whole, now[i].Shine, now[i].Band);
                texels[l + i] = f;
                texels[2 * l + i] = new Vector4(now[i].Hold.x, now[i].Hold.y, now[i].Hold.z, now[i].Neck);
                texels[3 * l + i] = new Vector4(now[i].Gate, now[i].Under, dry[i].x, dry[i].y);
                texels[4 * l + i] = new Vector4(now[i].Wood.x, now[i].Wood.y, now[i].Wood.z, now[i].Goods);
                texels[5 * l + i] = new Vector4(now[i].Sap.x, now[i].Sap.y, now[i].Sap.z, now[i].Tone);
                (texels[6 * l + i].y, texels[6 * l + i].z, texels[6 * l + i].w) = (now[i].Low, now[i].High, now[i].Tip);
                texels[7 * l + i] = now[i].Lean;
                texels[10 * l + i] = new Vector4(Grown(a), now[i].Root, falls[i], mark[i]);
                Vector3 foot = gpu.Way(i, Steps - 1);
                texels[11 * l + i] = Joint(ref runsOn[i], ref running[i], had[i] ? Under(stem[a.from]) : runsOn[i], dt, foot, foot - gpu.Way(i, Steps - 2), now[i].Hold, Foot * broad[i] * now[i].Root * (1 - Narrow * now[i].Gate));
                if (had[i] || turned < begins[i] + lasts[i]) continue;
                lasts[i] = 0;
                live.RemoveAt(k);
            }

            for (int i = 0; i < knot.Length; i++)
            {
                // what is gone stays as it is until its own limb goes, or if it has none those that stood on it
                if (!stands[i] && turned < leaves[i]) continue;
                texels[6 * l + i].x = Mathf.Lerp(texels[6 * l + i].x, knot[i], near);
                // its knot and its twigs come with the wood and with its crown
                there[i] = !stands[i] && turned >= 1 ? 0 : Mathf.MoveTowards(there[i], !stands[i] ? 0 : stood[i] ? 1 : Mathf.Clamp01(3 * gpu.Glided[i]), dt / Goes);
                texels[8 * l + i].x = there[i] * (ChainRoot.Shown >= 1 ? 1 : Mathf.SmoothStep(0, 1, (ChainRoot.Shown - comes[i]) / 0.08f));
                texels[8 * l + i].y = Mathf.MoveTowards(texels[8 * l + i].y, rooted[i] ? 1 : 0, dt / Goes);
                texels[8 * l + i].z = Mathf.Lerp(texels[8 * l + i].z, wood[i].x, near);
                texels[8 * l + i].w = Mathf.Lerp(texels[8 * l + i].w, wood[i].y, near);
                Vector4 runs = grain[i];
                runs.w = Tone(net.Nodes[i]);
                texels[9 * l + i] = runs = texels[9 * l + i] == Vector4.zero ? runs : Vector4.Lerp(texels[9 * l + i], runs, near);
                // from where the turns of a knot are counted: Why/ChWood
                Vector3 hold = Mathf.Abs(runs.z) > 0.75f * ((Vector3)runs).magnitude ? new Vector3(0.98f, 0, 0.2f) : new Vector3(0.2f, 0, 0.98f);
                texels[12 * l + i] = Joint(ref joins[i], ref joined[i], stem[i] >= 0 ? Under(stem[i]) : On(bears[i]), dt, gpu.Foot[i], runs, hold, texels[6 * l + i].x);
            }

            Array.Copy(gpu.Glided, glided, glided.Length);
            table.SetPixelData(texels, 0);
            table.Apply(false, false);
            Shader.SetGlobalTexture(SapId, table);
            Shader.SetGlobalTexture(WayId, ways);
        }
    }
}
