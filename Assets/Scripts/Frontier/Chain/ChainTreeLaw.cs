using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// How the Tree grows, in one year and for one shape of the screen. One law makes it: a leaf is a billion dollars a year that stays
    /// with a thing, and everything hangs on the one thing it could least do without, down to the ground, so the wood is as thick as all
    /// the leaves above it weigh. Height is counted, not chosen: how many steps of work lie beneath a thing
    /// (<see cref="ChainNet.Node.level"/>). Nobody names the trunk: it is what carries most. What carries something and stands on
    /// nothing known stands in the ground itself. What else a thing needs shows when it is picked.
    ///
    /// Where a bough goes is found by trying (<see cref="Boughs"/>, in the small trees of the past <see cref="Few"/>): out of the fork,
    /// outward, up to the light, no crown grown into another, no wood before a crown it does not belong to, both sides carrying. Firms
    /// of one trade that hang on the same thing run up as one limb and open like a hand; through a knot without leaves wood goes on as
    /// it came. In the middle stands the crown of whoever stands highest (<see cref="OpenCrown"/>), and through it the way down from the
    /// peak that is hardest to go round. What lives through the years keeps its place from the year after, as near as it can, the large
    /// before the small. The best trees found are kept (<see cref="ChainPlaces"/>) and only settled here.
    ///
    /// <see cref="Around"/> grows what hangs together with one picked thing as an hourglass: the thing in the middle, over it what needs
    /// it, under it what it needs. Plain arithmetic on what never changes after loading: any thread, and the same tree every time.
    /// </summary>
    public sealed partial class ChainTreeLaw
    {
        /// <summary>Places along a limb: 0 at who needs, the last at who delivers, as the money goes.</summary>
        public const int Steps = ChainGpu.WaySteps;

        /// <summary>
        /// The room a tree has: its breadth; the heights of the ground, of the fork, of the wood of the second step and of the highest;
        /// how much of it is covered by leaves; how broad a fibre is beside a leaf; how much broader than tall a large crown is; how deep
        /// the roots go; the breadth of the crown in the middle; half the breadth no crown goes beyond.
        /// </summary>
        public struct Room
        {
            public float Wide, Ground, Fork, First, High, Cover, Wood, Flat, Dig, Crook, Crown, Largest;

            public static Room Of(bool upright) => upright
                ? new Room { Wide = 6.9f, Ground = 1.20f, Fork = 3.0f, First = 3.0f, High = 8.8f, Cover = 0.25f, Wood = 0.150f, Flat = 0.9f, Dig = 1.7f, Crook = 1, Crown = 2.9f, Largest = 0.90f }
                : new Room { Wide = 12.2f, Ground = 0.55f, Fork = 1.75f, First = 1.85f, High = 5.7f, Cover = 0.235f, Wood = 0.150f, Flat = 1.7f, Dig = 1.25f, Crook = 1, Crown = 4.6f, Largest = 1.02f };
        }

        public readonly int Moment;
        public readonly bool Upright;
        public readonly Room Space;

        /// <summary>How high its highest leaves are.</summary>
        public float Top
        {
            get
            {
                float most = 0;
                foreach (int i in all) most = Mathf.Max(most, At[i].y + Tall[i]);
                return most;
            }
        }

        /// <summary>The breadth of a pad of n leaves is <see cref="Leaf"/> · √n, that of a limb with n fibres <see cref="Fibre"/> · √n.</summary>
        public readonly float Leaf, Fibre;

        /// <summary>The same for the limbs round a picked one.</summary>
        readonly float limb;

        /// <summary>By <see cref="ChainNet.Node.Index"/>. It grows on this tree.</summary>
        public readonly bool[] Grows;

        /// <summary>Its own leaves, and all that its wood carries, in billions of dollars a year.</summary>
        public readonly double[] Own, Load;

        /// <summary>The middle of its leaves, half their breadth and half their height; where its wood meets, and how thick that is.</summary>
        public readonly Vector3[] At, Foot;

        public readonly float[] Broad, Tall, Knot;

        /// <summary>It stands in the ground: what comes out of the earth.</summary>
        public readonly bool[] Root;

        /// <summary>By <see cref="ChainNet.Link.Index"/>: how thick its limb is, whether it shows when nothing is picked, and its way (null: none).</summary>
        public readonly float[] Thick;

        public readonly bool[] Shows;
        public readonly Vector3[][] Way;

        /// <summary>How long each way is.</summary>
        public readonly float[] Length;

        /// <summary>What the wood of a limb is made of: the matter, life and knowledge in all that runs through it, adding up to 1.</summary>
        public readonly Vector3[] Made;

        /// <summary>The thing that carries most, and the highest firm whose way down is hardest to go round; -1: none.</summary>
        public readonly int Trunk = -1, Peak = -1;

        /// <summary>The way down from the peak, the highest link first, and the things on it.</summary>
        public readonly ChainNet.Link[] Stair = Array.Empty<ChainNet.Link>();

        public readonly int[] Line = Array.Empty<int>();

        /// <summary>The half breadth of the trunk where it stands in the ground.</summary>
        public float Girth => girth;

        readonly ChainNet net;
        readonly ChainNet.Node[] facts;
        readonly List<ChainNet.Link> links = new List<ChainNet.Link>();
        readonly List<int> all = new List<int>();
        readonly double[] weight;
        readonly float[] level;
        readonly int[] chain, support;

        /// <summary>Who stands on nothing that is known: whose limb it grows out of, that of whoever needs it most, or of its own trade; -1: nobody's.</summary>
        readonly int[] graft, trade;
        readonly float top;
        readonly int crown = -1, heart = -1;
        float girth;

        // ---- one year

        /// <param name="later">The tree of the year after: what stood there keeps its place as near as it can.</param>
        /// <param name="kept">Where its boughs stood when it was tried out best (<see cref="ChainPlaces"/>); null: it is tried out here.</param>
        /// <param name="start">Which tries these are: others begin elsewhere, or look for something better near what is kept.</param>
        public ChainTreeLaw(ChainNet net, int moment, bool upright, ChainTreeLaw later = null, Vector2[] kept = null, int start = 0)
        {
            this.net = net;
            Moment = moment;
            Upright = upright;
            Space = Room.Of(upright);
            facts = net.Moments[moment].Facts;
            int n = facts.Length, l = net.Links.Count;
            Grows = new bool[n];
            Own = new double[n];
            Load = new double[n];
            At = new Vector3[n];
            Foot = new Vector3[n];
            Broad = new float[n];
            Tall = new float[n];
            Knot = new float[n];
            Root = new bool[n];
            Thick = new float[l];
            Shows = new bool[l];
            Way = new Vector3[l][];
            Length = new float[l];
            Made = new Vector3[l];
            weight = new double[l];
            level = new float[n];
            chain = new int[n];
            support = new int[n];
            graft = new int[n];
            Array.Fill(support, -1);
            Array.Fill(graft, -1);
            bool Tied(int i) => facts[i] != null && facts[i].Needs.Count + facts[i].Feeds.Count > 0;
            for (int i = 0; i < n; i++)
            {
                chain[i] = facts[i]?.chain ?? -1;
                if (facts[i] == null) continue;
                Own[i] = Leaves(facts[i]);
                // a firm of which only its trade is known grows with that
                int with = Tied(i) || Own[i] <= 0 ? -1 : net.Of(facts[i].kindOf)?.Index ?? -1;
                if (with == i || with >= 0 && !Tied(with)) with = -1;
                Grows[i] = Tied(i) || with >= 0;
                if (!Grows[i])
                {
                    Own[i] = 0;
                    continue;
                }

                graft[i] = with;
                all.Add(i);
                level[i] = Mathf.Max(1, facts[i].level);
            }

            trade = (int[])graft.Clone();
            foreach (ChainNet.Link k in net.Links)
            {
                if (k.Moment == moment && !k.Daily && k.from != k.to && Grows[k.from] && Grows[k.to]) links.Add(k);
            }

            foreach (int i in all) Root[i] = level[i] < 1.3f;

            // a leaf is as large in every year: the year with most of them sets it; so is a step of work as high
            double most = 1;
            foreach (ChainNet.Moment m in net.Moments)
            {
                double sum = 0;
                foreach (ChainNet.Node a in m.Facts) sum += a != null ? Leaves(a) : 0;
                most = Math.Max(most, sum);
            }

            top = Mathf.Max(3, net.Moments[net.Moments.Count - 1].Top);
            Leaf = Mathf.Sqrt((float)(Space.Cover * Space.Wide * (Space.High - Space.Ground) / Math.PI / most));
            Fibre = Leaf * Space.Wood;
            foreach (int i in all) Size(i, Space.Flat);
            Weigh(false);
            foreach (int i in all)
            {
                if (!Root[i] && (Trunk < 0 || Load[i] > Load[Trunk])) Trunk = i;
            }

            // the crown is the chain of whoever stands highest; what carries most stands at the fork, if it stands so low
            int head = -1;
            foreach (int i in all)
            {
                if (chain[i] >= 0 && (head < 0 || level[i] > level[head] + 0.01f || Mathf.Abs(level[i] - level[head]) <= 0.01f && Own[i] > Own[head])) head = i;
            }

            crown = head >= 0 ? chain[head] : -1;
            heart = Trunk >= 0 && level[Trunk] < 2.6f ? Trunk : -1;
            Supports();
            if (Ground())
            {
                Trunk = -1;
                Weigh(false);
                foreach (int i in all)
                {
                    if (!Root[i] && (Trunk < 0 || Load[i] > Load[Trunk])) Trunk = i;
                }

                heart = Trunk >= 0 && level[Trunk] < 2.6f ? Trunk : -1;
            }

            Weigh(true);
            foreach (int i in all) Knot[i] = Fibre * Mathf.Sqrt((float)Math.Max(0.4, Load[i]));
            (Stair, Line, Peak) = Descend();
            // at the fork stands only what carries more than its own leaves
            if (heart >= 0 && Array.IndexOf(Line, heart) < 0 && Load[heart] < 2 * Own[heart]) heart = -1;

            // of a year of the past only some things are known: they stand as those round a picked one do
            bool few = moment < net.Moments.Count - 1;
            if (few) crown = heart = -1;
            Kin(few);
            OpenCrown();
            if (few) Few(later, kept, start);
            else Boughs(later, kept, start);
            Twigs();
            Deepen();
            Roots(later);
            Limbs();
        }

        /// <summary>What stays with a thing in a year, billions of dollars as today's part of all that is made: its leaves.</summary>
        internal static double Leaves(ChainNet.Node a) => a.usd > 0 ? Math.Max(0, a.stays >= 0 ? a.stays : 0.4 * a.usd) * a.Size / a.usd : 0;

        void Size(int i, float flat) => Pad(Leaf, Own[i], Space.Largest * (Root[i] ? 0.5f : 1), flat, out Broad[i], out Tall[i]);

        /// <summary>
        /// The law by which a crown of so many leaves, each as large as <paramref name="leaf"/> says, is broad and high; for whoever else
        /// draws crowns (<see cref="ChainWoodlandLayer"/>).
        /// </summary>
        internal static void Pad(float leaf, double leaves, float largest, float flat, out float broad, out float tall)
        {
            // the few giants of the past crowd their leaves rather than fill the picture
            float r = leaf * Mathf.Sqrt((float)Math.Max(0.3, leaves));
            r /= Mathf.Pow(1 + Mathf.Pow(r / largest, 4), 0.25f);
            float q = Mathf.Sqrt(1.25f + flat * Mathf.Clamp01(r / 0.8f));
            broad = r * q;
            tall = r / q;
        }

        /// <summary>How far over the place where its wood meets the middle of its leaves is.</summary>
        float Lift(int i) => 1.35f * Tall[i];

        /// <summary>The height of a step of work: where the wood of what stands there meets.</summary>
        public float Y(float step) => step < 2
            ? Mathf.Lerp(Space.Ground - 0.4f * Space.Dig, Space.First, Mathf.Clamp01(step - 1))
            : Space.First + Mathf.Pow((step - 2) / (top - 2), 0.85f) * (Space.High - Space.First);

        // ---- weight

        /// <summary>
        /// Where the leaves of every thing are carried: down along each need, by how much of all its needs that is. A loop (power needs
        /// copper, copper needs power) is cut where it runs downhill. With supports everything leans on its one limb.
        /// </summary>
        void Weigh(bool supported)
        {
            int count = links.Count;
            double[] share = new double[count], legs = new double[facts.Length], next = new double[facts.Length];
            for (int k = 0; k < count; k++)
            {
                ChainNet.Link a = links[k];
                share[k] = supported ? support[a.to] == a.Index ? 1 : 0 : level[a.from] <= level[a.to] + 0.35f ? Math.Max(0.02, a.need) : 0;
                legs[a.to] += share[k];
            }

            for (int k = 0; k < count; k++) share[k] /= Math.Max(1e-9, legs[links[k].to]);
            Array.Copy(Own, Load, Own.Length);
            for (int round = 0; round < (supported ? 40 : 160); round++)
            {
                Array.Copy(Own, next, Own.Length);
                for (int k = 0; k < count; k++) next[links[k].from] += share[k] * Load[links[k].to];
                if (supported) Array.Copy(next, Load, next.Length);
                else
                {
                    for (int i = 0; i < next.Length; i++) Load[i] = 0.5 * Load[i] + 0.5 * Math.Min(next[i], 1e7);
                }
            }

            for (int k = 0; k < count; k++) weight[links[k].Index] = share[k] * Load[links[k].to];
        }

        /// <summary>
        /// The one limb each thing hangs on: what it could least do without, of its own trade first and what it pays most for, never
        /// from far below if something near will do, and only what stands on the ground itself.
        /// </summary>
        void Supports()
        {
            List<int> order = new List<int>(all);
            order.Sort((a, b) => level[a] != level[b] ? level[a].CompareTo(level[b]) : Own[a] > 0 != Own[b] > 0 ? (Own[a] > 0).CompareTo(Own[b] > 0) : a.CompareTo(b));
            bool[] stands = new bool[facts.Length];
            foreach (int i in order)
            {
                stands[i] = Root[i];
                if (Root[i]) continue;
                double best = 0;
                bool firm = false;
                foreach (ChainNet.Link a in facts[i].Needs)
                {
                    int f = a.from;
                    if (!Grows[f] || f == i) continue;
                    // lower than it, or a knot on the way: of the same step, with no leaves of its own
                    if (level[f] > level[i] - 0.6f && !(level[f] <= level[i] + 0.01f && Own[f] <= 0 && Own[i] > 0)) continue;
                    double hold = a.Gate + 0.02 * a.need + (a.usd > 0 && facts[i].usd > 0 ? 0.3 * Math.Min(1, 3 * a.usd / facts[i].usd) : 0);
                    if (chain[f] == chain[i] && chain[i] >= 0) hold *= 1.25;
                    float far = level[i] - Mathf.Max(2, level[f]) - 5;
                    if (far > 0) hold *= Math.Pow(0.75, far);
                    // the machines that think stand in the middle, whatever else they could not do without
                    if (level[i] > top - 1.6f && chain[f] == crown && level[f] > 5.5f) hold *= 4;
                    if (support[i] >= 0 && (firm && !stands[f] || firm == stands[f] && hold <= best)) continue;
                    best = hold;
                    firm = stands[f];
                    support[i] = a.Index;
                }

                stands[i] = support[i] >= 0 ? firm : level[i] < 2.5f;
            }

            bool[] carries = new bool[facts.Length];
            foreach (int i in all)
            {
                if (support[i] >= 0) carries[net.Links[support[i]].from] = true;
            }

            // what stands on nothing we know of, and carries nothing, grows out of the wood of whoever needs it most
            foreach (int i in all)
            {
                if (Root[i] || support[i] >= 0 || carries[i] || Own[i] <= 0 || graft[i] >= 0) continue;
                double best = 0;
                foreach (ChainNet.Link a in facts[i].Feeds)
                {
                    if (!Grows[a.to] || Root[a.to] || support[a.to] < 0) continue;
                    double hold = (a.Gate + 0.02 * a.need) * (1 + 0.01 * a.usd) * (level[a.to] > level[i] ? 1 : 0.3);
                    if (hold > best) (best, graft[i]) = (hold, a.to);
                }
            }
        }

        /// <summary>What carries something and stands on nothing that is known stands in the ground itself: teachers, a system for phones. True: there was one.</summary>
        bool Ground()
        {
            bool any = false;
            for (int round = 0; round < 4; round++)
            {
                List<int> bare = all.FindAll(i => !Root[i] && support[i] < 0 && all.Exists(j => support[j] >= 0 && From(j) == i));
                if (bare.Count == 0) break;
                any = true;
                foreach (int i in bare)
                {
                    level[i] = 1;
                    Root[i] = true;
                    Size(i, Space.Flat);
                }

                Array.Fill(support, -1);
                Array.Copy(trade, graft, graft.Length);
                Supports();
            }

            return any;
        }

        /// <summary>
        /// It ends in the fingers of a root in every year: in the last one in which there was such a thing it came out of the earth, or
        /// it stood low, on nothing that is known, and others needed it. Any thread.
        /// </summary>
        internal static bool Rooted(ChainNet net, int node)
        {
            for (int m = net.Moments.Count - 1; m >= 0; m--)
            {
                ChainNet.Node[] facts = net.Moments[m].Facts;
                ChainNet.Node a = facts[node];
                if (a == null) continue;
                if (a.level < 1.3f || a.level > 2.6f || a.Feeds.Count == 0) return a.level < 1.3f;
                foreach (ChainNet.Link l in a.Needs)
                {
                    // the same that can hold a limb (Supports)
                    if (facts[l.from] is ChainNet.Node b && (b.level <= a.level - 0.6f || b.level <= a.level + 0.01f && Leaves(b) <= 0 && Leaves(a) > 0)) return false;
                }

                return true;
            }

            return false;
        }

        /// <summary>The way down along the supports, from the highest firm of the crown whose way is hardest to go round.</summary>
        (ChainNet.Link[], int[], int) Descend()
        {
            int peak = Moment < net.Moments.Count - 1 ? Remembered() : Hardest();
            List<ChainNet.Link> down = new List<ChainNet.Link>();
            List<int> line = new List<int>();
            for (int at = peak; at >= 0 && !line.Contains(at);)
            {
                line.Add(at);
                if (support[at] < 0) break;
                down.Add(net.Links[support[at]]);
                at = net.Links[support[at]].from;
            }

            return (down.ToArray(), line.ToArray(), peak);
        }

        /// <summary>The top of a year of the past, as the words over it have it: of what stands highest first what the year is remembered for, then the largest.</summary>
        int Remembered()
        {
            ChainNet.Moment m = net.Moments[Moment];
            int peak = -1, place = int.MaxValue;
            foreach (int i in all)
            {
                if (facts[i].level < m.Top - 0.5f) continue;
                int at = Array.IndexOf(m.peaks, i);
                if (at < 0) at = m.peaks.Length;
                if (peak >= 0 && (at > place || at == place && facts[i].usd <= facts[peak].usd)) continue;
                peak = i;
                place = at;
            }

            return peak;
        }

        int Hardest()
        {
            bool Mine(int i) => crown >= 0 && chain[i] == crown && !Root[i] && i != heart;
            float head = 0;
            foreach (int i in all) head = Mine(i) && facts[i].kind == "company" && Own[i] > 0 ? Mathf.Max(head, level[i]) : head;
            int peak = -1;
            double best = -1;
            foreach (int i in all)
            {
                if (!Mine(i) || head > 0 && facts[i].kind != "company" || level[i] < head - 0.3f) continue;
                double worth = 0;
                int at = i;
                for (int s = 0; support[at] >= 0 && s < 20; s++)
                {
                    ChainNet.Link a = net.Links[support[at]];
                    worth += a.Gate + 0.02;
                    at = a.from;
                }

                if (peak >= 0 && worth < best - 1e-6 || peak >= 0 && worth < best + 1e-6 && Own[i] <= Own[peak]) continue;
                best = worth;
                peak = i;
            }

            if (peak < 0)
            {
                foreach (int i in all)
                {
                    if (peak < 0 || level[i] > level[peak] || level[i] == level[peak] && Own[i] > Own[peak]) peak = i;
                }
            }

            return peak;
        }

        // ---- who belongs to whom

        List<int>[] kids, grafts;

        /// <summary>The first thing of the bough each belongs to, over the root or the trunk; -1 for those.</summary>
        int[] bough;

        /// <summary>It stands in the crown in the middle.</summary>
        bool[] inner;

        int From(int i) => support[i] >= 0 ? net.Links[support[i]].from : -1;

        List<int> Kids(int i) => kids[i] ??= new List<int>();

        void Kin(bool few)
        {
            int n = facts.Length;
            kids = new List<int>[n];
            grafts = new List<int>[n];
            bough = new int[n];
            inner = new bool[n];
            double[] theirs = new double[n], whole = new double[n];
            Array.Fill(bough, -1);
            foreach (int i in all)
            {
                if (support[i] >= 0) Kids(From(i)).Add(i);
                if (Root[i] || i == heart || graft[i] >= 0) continue;
                int t = i;
                for (int f = From(t); f >= 0 && !Root[f] && f != heart; f = From(t)) t = f;
                bough[i] = t;
                whole[t] += Own[i] + 0.01;
                if (chain[i] == crown) theirs[t] += Own[i] + 0.01;
            }

            int lined = Line.Length > 0 && Peak >= 0 && !Root[Peak] ? bough[Peak] : -1;
            foreach (int i in all)
            {
                int t = bough[i];
                inner[i] = !few && t >= 0 && (t == lined || theirs[t] > 0.5 * whole[t] || level[t] > 5.5f);
            }

            foreach (int i in all)
            {
                if (graft[i] < 0) continue;
                bough[i] = bough[graft[i]];
                inner[i] = inner[graft[i]];
                (grafts[graft[i]] ??= new List<int>()).Add(i);
            }
        }

        // ---- the crown in the middle

        /// <summary>Where the wood of each thing meets, seen from the front, and which way it comes in there.</summary>
        Vector2[] place, tip;

        /// <summary>How far the leaves of a thing stand beside the end of its limb: what carries others lets their limbs pass.</summary>
        float[] aside;

        /// <summary>For what stands in the crown: where its limb passes each row between it and what it hangs on.</summary>
        List<float>[] gaps;

        /// <summary>The lowest row in which limbs make way for what stands there.</summary>
        int lowest = 3;

        static readonly List<int> none = new List<int>();

        /// <summary>
        /// The crown from side to side: rows of equals, each over its own branch; the way down from the peak in the very middle, beside
        /// it where most money turns gold, and both sides carrying. A limb that passes a row is given a gap in it. The higher, the
        /// wider: it opens toward the light.
        /// </summary>
        void OpenCrown()
        {
            int n = facts.Length;
            place = new Vector2[n];
            tip = new Vector2[n];
            aside = new float[n];
            gaps = new List<float>[n];
            stem = new Vector2[n];
            Array.Fill(tip, Vector2.up);
            List<int> tops = new List<int>(), mine = new List<int>();
            foreach (int i in all)
            {
                if (!inner[i]) continue;
                mine.Add(i);
                if (bough[i] == i) tops.Add(i);
            }

            if (mine.Count == 0) return;
            bool[] lined = new bool[n];
            foreach (int i in Line) lined[i] = inner[i];

            // firms of one trade that hang on the same thing run up side by side as one limb, and open like a hand under their own step
            int[] lead = new int[n];
            List<int>[] hand = new List<int>[n];
            Array.Fill(lead, -1);
            foreach (int i in mine)
            {
                if (hand[i] != null || lead[i] >= 0 || !Loose(i)) continue;
                List<int> like = mine.FindAll(j => j != i && lead[j] < 0 && hand[j] == null && Loose(j) && From(j) == From(i) && facts[j].kindOf == facts[i].kindOf);
                if (like.Count < 2) continue;
                like.Add(i);
                like.Sort((a, b) => Own[a] != Own[b] ? Own[b].CompareTo(Own[a]) : a.CompareTo(b));
                int first = like[0];
                like.RemoveAt(0);
                hand[first] = like;
                foreach (int j in like) lead[j] = first;
            }

            bool Loose(int i) => graft[i] < 0 && grafts[i] == null && !lined[i] && !string.IsNullOrEmpty(facts[i].kindOf) && Kids(i).Count == 0;
            double[] mass = new double[n], caught = new double[n];
            void Sum(int i)
            {
                mass[i] = Own[i] + 3;
                caught[i] = facts[i].gold;
                foreach (int k in hand[i] ?? none)
                {
                    mass[i] += Own[k] + 3;
                    caught[i] += facts[k].gold;
                }

                foreach (int k in Kids(i))
                {
                    if (lead[k] >= 0) continue;
                    Sum(k);
                    mass[i] += mass[k];
                    caught[i] += caught[k];
                }
            }

            tops.RemoveAll(i => lead[i] >= 0);
            foreach (int i in tops) Sum(i);

            // the way down first, then where the gold is; the next always on the lighter side
            (List<int> fan, int middle) Fan(List<int> of)
            {
                List<int> o = new List<int>(of), left = new List<int>(), right = new List<int>();
                double Worth(int i) => (lined[i] ? 1e9 : 0) + caught[i] + 0.1 * mass[i];
                o.Sort((a, b) => Worth(b) != Worth(a) ? Worth(b).CompareTo(Worth(a)) : a.CompareTo(b));
                double l = 0, r = 0;
                for (int k = 0; k < o.Count; k++)
                {
                    if (k == 0 || r < l)
                    {
                        right.Add(o[k]);
                        r += k == 0 && lined[o[k]] ? 0 : mass[o[k]];
                    }
                    else
                    {
                        left.Insert(0, o[k]);
                        l += mass[o[k]];
                    }
                }

                int middle = left.Count;
                left.AddRange(right);
                return (left, middle);
            }

            int[] turn = new int[n];
            int count = 0;
            void Walk(int i)
            {
                (List<int> k, int middle) = Fan(Kids(i).FindAll(j => lead[j] < 0));
                for (int j = 0; j < middle; j++) Walk(k[j]);
                // what grows out of its limb, or goes up with it: in turn on its left and right
                List<int> with = grafts[i] ?? hand[i] ?? none;
                for (int j = (with.Count - 1) | 1; j > 0; j -= 2)
                {
                    if (j < with.Count) turn[with[j]] = count++;
                }

                turn[i] = count++;
                for (int j = 0; j < with.Count; j += 2) turn[with[j]] = count++;
                for (int j = middle; j < k.Count; j++) Walk(k[j]);
            }

            foreach (int i in Fan(tops).fan) Walk(i);

            // all that stands or passes in a row, from left to right: its order, half its room, its place
            int most = Mathf.CeilToInt(top) + 1;
            List<(int turn, float room, int id)>[] rows = new List<(int, float, int)>[most + 1];
            List<float> x = new List<float> { 0 };
            List<bool> held = new List<bool> { true };
            List<List<int>> joined = new List<List<int>> { new List<int>() };
            int[] body = new int[n];
            int New(int row, int order, float room, bool still)
            {
                x.Add(0);
                held.Add(still);
                joined.Add(new List<int>());
                (rows[row] ??= new List<(int, float, int)>()).Add((order, room, x.Count - 1));
                return x.Count - 1;
            }

            int Row(int i) => Mathf.Clamp(Mathf.RoundToInt(level[i]), 1, most);
            foreach (int i in mine) body[i] = New(Row(i), turn[i], 1.12f * Broad[Leafy(i)] + 0.035f, lined[i]);
            List<int>[] passes = new List<int>[n];
            lowest = rows[2] != null ? 2 : 3;
            foreach (int i in mine.FindAll(i => lead[i] < 0).Concat(mine.FindAll(i => lead[i] >= 0)))
            {
                if (graft[i] >= 0) continue;
                int from = bough[i] == i ? -1 : From(i), last = from >= 0 ? body[from] : 0;
                double through = Load[i];
                foreach (int j in hand[i] ?? none) through += Load[j];
                float room = Fibre * Mathf.Sqrt((float)through) + 0.022f;
                passes[i] = new List<int>();
                for (int r = from >= 0 ? Row(from) + 1 : lowest; r < Row(i); r++)
                {
                    int with = lead[i] >= 0 && r < Mathf.Min(Row(i), Row(lead[i])) - 1 ? passes[i].Count : -1;
                    if (with >= 0)
                    {
                        passes[i].Add(last = passes[lead[i]][with]);
                        continue;
                    }

                    int gap = New(r, turn[i], room, lined[i]);
                    passes[i].Add(gap);
                    joined[last].Add(gap);
                    joined[gap].Add(last);
                    last = gap;
                }

                joined[last].Add(body[i]);
                joined[body[i]].Add(last);
            }

            int[] wood = new int[n];
            foreach (int i in mine)
            {
                if (graft[i] < 0) continue;
                int of = graft[i], from = bough[of] == of ? -1 : From(of), gap = Row(i) - (from >= 0 ? Row(from) + 1 : lowest);
                wood[i] = passes[of] != null && gap >= 0 && gap < passes[of].Count ? passes[of][gap] : body[of];
                joined[body[i]].Add(wood[i]);
            }

            int low = most, high = 0;
            for (int r = 0; r < rows.Length; r++)
            {
                if (rows[r] == null) continue;
                rows[r].Sort((a, b) => a.turn.CompareTo(b.turn));
                low = Math.Min(low, r);
                high = Math.Max(high, r);
            }

            // for the crown of today; one of another year is as much narrower as it is lower
            float Width(int r) => Space.Crown * (0.14f + 0.86f * Mathf.Pow(Mathf.Clamp01((r - 2) / (top - 2)), 1.15f));
            for (int r = low; r <= high; r++)
            {
                if (rows[r] == null) continue;
                float sum = 0, so = 0;
                foreach (var q in rows[r]) sum += 2 * q.room;
                foreach (var q in rows[r])
                {
                    x[q.id] = held[q.id] ? 0 : ((so + q.room) / sum - 0.5f) * Mathf.Max(Width(r), sum);
                    so += 2 * q.room;
                }
            }

            float[] want = new float[x.Count];
            const int Rounds = 400;
            for (int round = 0; round < Rounds; round++)
            {
                float pull = 0.35f * (1 - round / (1.2f * Rounds));
                for (int k = 1; k < x.Count; k++)
                {
                    if (held[k])
                    {
                        want[k] = 0;
                        continue;
                    }

                    float mid = 0;
                    foreach (int j in joined[k]) mid += x[j] / joined[k].Count;
                    want[k] = x[k] + pull * (mid - x[k]);
                }

                for (int r = low; r <= high; r++)
                {
                    List<(int turn, float room, int id)> q = rows[r];
                    if (q == null) continue;
                    for (int pass = 0; pass < 3; pass++)
                    {
                        for (int j = 1; j < q.Count; j++) Part(q, j);
                        for (int j = q.Count - 1; j > 0; j--) Part(q, j);
                    }

                    // the highest rows take all the light there is, on each side of the way down
                    if (r < high - 1 || q.Count < 3) continue;
                    int centre = q.FindIndex(o => held[o.id]);
                    Light(q, 0, centre >= 0 ? centre : q.Count, r, centre >= 0);
                    if (centre >= 0) Light(q, centre + 1, q.Count, r, true);
                }

                for (int k = 1; k < x.Count; k++) x[k] = want[k];
            }

            void Light(List<(int turn, float room, int id)> q, int from, int to, int r, bool side)
            {
                if (to <= from) return;
                float sum = 0, so = 0, wide = side ? 0.5f * Width(r) - 0.22f : Width(r), start = !side ? -0.5f * wide : from > 0 ? 0.22f : -0.22f - wide;
                for (int j = from; j < to; j++) sum += 2 * q[j].room + 0.10f;
                for (int j = from; j < to; j++)
                {
                    float goal = start + (so + q[j].room + 0.05f) / sum * wide;
                    want[q[j].id] += 0.22f * (goal - want[q[j].id]);
                    so += 2 * q[j].room + 0.10f;
                }
            }

            void Part(List<(int turn, float room, int id)> q, int j)
            {
                int a = q[j - 1].id, b = q[j].id;
                float over = q[j].room + q[j - 1].room - (want[b] - want[a]);
                if (over <= 0 || held[a] && held[b]) return;
                want[b] += held[b] ? 0 : held[a] ? over : over / 2;
                want[a] -= held[a] ? 0 : held[b] ? over : over / 2;
            }

            // neighbours stand a little higher or lower within their step, and the sides hang a little
            float[] sway = { 0, 0.11f, -0.07f, 0.06f, -0.11f, 0.03f };
            float tall = (Space.High - Space.First) / (top - 2) / 0.425f;
            for (int r = low; r <= high; r++)
            {
                if (rows[r] == null) continue;
                int k = 0;
                foreach (var q in rows[r])
                {
                    foreach (int i in mine)
                    {
                        if (body[i] != q.id) continue;
                        float side = Mathf.Clamp01(Mathf.Abs(x[q.id]) / (0.5f * Space.Crown));
                        place[i] = new Vector2(x[q.id], Y(level[i]) + tall * (lined[i] ? 0 : sway[k++ % sway.Length] - 0.10f * side * side));
                    }
                }
            }

            foreach (int i in mine)
            {
                if (graft[i] >= 0)
                {
                    if (Tradeless(i)) place[i] = place[graft[i]];
                    stem[i] = new Vector2(x[wood[i]], place[i].y);
                    continue;
                }

                gaps[i] = new List<float>();
                foreach (int gap in passes[i]) gaps[i].Add(x[gap]);
            }
        }

        /// <summary>Where on the wood of another what grows out of it begins.</summary>
        Vector2[] stem;

        /// <summary>It stands for its whole trade, of which nothing else is known: its leaves are where those of the trade would be.</summary>
        bool Tradeless(int i) => graft[i] >= 0 && Own[graft[i]] <= 0 && facts[i].Needs.Count + facts[i].Feeds.Count == 0 && grafts[graft[i]][0] == i;

        /// <summary>Whose leaves are over the knot of a thing: its own, or those of the firm that stands for the trade.</summary>
        int Leafy(int i) => grafts[i] != null && Tradeless(grafts[i][0]) ? grafts[i][0] : i;

        /// <summary>The heights at which one looks how far the crown in the middle reaches to each side.</summary>
        const float Fine = 0.1f;

        float[] innerLeft, innerRight;

        void Outline()
        {
            int count = Mathf.CeilToInt((Space.High + 1.5f - Space.Ground) / Fine) + 1;
            innerLeft = new float[count];
            innerRight = new float[count];
            void Take(float x, float y, float r)
            {
                int k = Mathf.RoundToInt((y - Space.Ground) / Fine);
                if (k < 0 || k >= count) return;
                innerLeft[k] = Mathf.Min(innerLeft[k], x - r);
                innerRight[k] = Mathf.Max(innerRight[k], x + r);
            }

            foreach (int i in all)
            {
                if (!inner[i] && i != heart) continue;
                float y = place[i].y + Lift(i);
                for (float h = -Tall[i]; h <= Tall[i]; h += 0.5f * Fine) Take(place[i].x, y + h, Broad[i] * Mathf.Sqrt(Mathf.Max(0, 1 - h * h / (Tall[i] * Tall[i]))));
                if (i == heart || graft[i] >= 0) continue;
                List<Vector2> way = Through(i, new Vector2(0, Space.Fork));
                for (int k = 1; k < way.Count; k++)
                {
                    for (float t = 0; t <= 1; t += 0.1f)
                    {
                        Vector2 p = Vector2.Lerp(way[k - 1], way[k], t);
                        Take(p.x, p.y, 0.05f);
                    }
                }
            }
        }

        /// <summary>The way of a limb in the crown, from what it hangs on through the gaps left for it.</summary>
        List<Vector2> Through(int i, Vector2 start)
        {
            int from = bough[i] == i ? -1 : From(i), row = from >= 0 ? Mathf.RoundToInt(level[from]) + 1 : lowest;
            List<Vector2> way = new List<Vector2> { from >= 0 ? place[from] : start };
            foreach (float x in gaps[i]) way.Add(new Vector2(x, Y(row++) + 0.1f));
            way.Add(place[i]);
            return way;
        }

        // ---- the great boughs

        const int Bits = 10;
        static readonly float[] h0 = new float[Bits], h1 = new float[Bits], h2 = new float[Bits], h3 = new float[Bits];

        static ChainTreeLaw()
        {
            for (int s = 0; s < Bits; s++)
            {
                float t = s / (Bits - 1f), q = 1 - t;
                h0[s] = (1 + 2 * t) * q * q;
                h1[s] = t * q * q;
                h2[s] = t * t * (3 - 2 * t);
                h3[s] = -t * t * q;
            }
        }

        /// <summary>
        /// Where the great things outside the middle stand: each at the height of its step, within less than half a step, and as far out
        /// as it likes. Many small moves are tried, the good ones kept (<see cref="Move"/>): no crown into another, no limb through a
        /// crown it does not belong to or across another limb, none that runs flat, everything outward and up, both sides carrying.
        /// Plain numbers in plain rows: it is gone over some ten thousand times.
        /// </summary>
        sealed class Grove
        {
            /// <summary>What does not change: whom each hangs on (-1 the trunk, -2 what stands at the fork), whom it carries, itself included.</summary>
            public int[] Over;

            public int[][] Below;

            /// <summary>For a knot without leaves: the limb that goes on through it, -1 for everything else; and what bends with a thing though it stands still.</summary>
            public int[] Next;

            public int[][] Beside;

            /// <summary>Nothing is known on which it stands: it sits in the wood of the trunk itself.</summary>
            public bool[] Rests;

            public float[] Broad, Tall, Lift, Thick, Step, Drop, Own, Later;
            public float Half, Fork, Ground, Girth, HeartY, Slack;
            public float[] Left, Right;

            // where it stands, which way its wood comes in, the places along its limb, and all of it in a box
            public float[] X, Y, TipX, TipY, Px, Py, X0, Y0, X1, Y1, Each, Pair;
            float[] news, wasX, wasY;
            bool[] moved;
            int[] set;
            int n;

            public void Begin(int count)
            {
                n = count;
                X = new float[n];
                Y = new float[n];
                TipX = new float[n];
                TipY = new float[n];
                Px = new float[n * Bits];
                Py = new float[n * Bits];
                X0 = new float[n];
                Y0 = new float[n];
                X1 = new float[n];
                Y1 = new float[n];
                Each = new float[n];
                Pair = new float[n * n];
                news = new float[n * n];
                wasX = new float[n];
                wasY = new float[n];
                moved = new bool[n];
                set = new int[n];
            }

            /// <summary>How high on the trunk a limb leaves it: the farther out and the lower it goes, the lower.</summary>
            public float Leaves(float x, float y) => Mathf.Clamp(y - 0.62f * Mathf.Max(0, Mathf.Abs(x) - 0.1f), Ground + 0.42f, Fork);

            /// <summary>The way of a limb: it leaves along the wood it comes from, goes outward, and up into its crown.</summary>
            public void Bend(int k)
            {
                float x = X[k], y = Y[k], ax, ay, tx = 0, ty = 1;
                int over = Over[k];
                if (over >= 0) (ax, ay, tx, ty) = (X[over], Y[over], TipX[over], TipY[over]);
                else if (over == -2) (ax, ay) = (0, HeartY);
                else (ax, ay) = ((x < 0 ? -0.5f : 0.5f) * Girth, Leaves(x, y));
                float dx = x - ax, dy = y - ay, far = Mathf.Sqrt(dx * dx + dy * dy) + 1e-5f, bend = Mathf.Min(0.85f * far, 1.7f * Mathf.Max(0, dy) + 0.12f);
                float ix = 0.6f * dx / far, iy = 0.6f * dy / far + 0.75f, size;
                if (Next[k] >= 0)
                {
                    float ex = X[Next[k]] - ax, ey = Y[Next[k]] - ay;
                    size = 1 / (Mathf.Sqrt(ex * ex + ey * ey) + 1e-5f);
                    ix = ex * size;
                    iy = ey * size + Rising;
                }

                size = 1 / Mathf.Sqrt(ix * ix + iy * iy + 1e-9f);
                ix *= size;
                iy *= size;
                TipX[k] = ix;
                TipY[k] = iy;
                float x0 = x - Broad[k], x1 = x + Broad[k], y0 = y, y1 = y + Lift[k] + Tall[k];
                int at = k * Bits;
                for (int s = 0; s < Bits; s++)
                {
                    float px = h0[s] * ax + h1[s] * bend * tx + h2[s] * x + h3[s] * bend * ix, py = h0[s] * ay + h1[s] * bend * ty + h2[s] * y + h3[s] * bend * iy;
                    Px[at + s] = px;
                    Py[at + s] = py;
                    if (px < x0) x0 = px;
                    if (px > x1) x1 = px;
                    if (py < y0) y0 = py;
                    if (py > y1) y1 = py;
                }

                X0[k] = x0 - 0.1f;
                X1[k] = x1 + 0.1f;
                Y0[k] = y0 - 0.1f;
                Y1[k] = y1 + 0.1f;
            }

            /// <summary>What is wrong between two of them: crowns into each other, a limb through the other's crown, limbs across.</summary>
            public float Between(int j, int k)
            {
                if (X0[j] > X1[k] || X0[k] > X1[j] || Y0[j] > Y1[k] || Y0[k] > Y1[j]) return 0;
                float cx = X[j], cy = Y[j] + Lift[j], dx = X[k], dy = Y[k] + Lift[k], bad = 0;
                float ex = (cx - dx) / (Broad[j] + Broad[k] + 0.12f), ey = (cy - dy) / (Tall[j] + Tall[k] + 0.12f), e = ex * ex + ey * ey;
                if (e < 1.7f)
                {
                    float small = Broad[j] < Broad[k] ? Broad[j] : Broad[k];
                    e = Mathf.Sqrt(e);
                    bad = e < 1 ? (1 - e) * (4 + 22 * small) + 0.91f * small : 3 * (1.304f - e) * small;
                }

                int oj = Over[j], ok = Over[k];
                bad += Pierce(j, k, oj == k) + Pierce(k, j, ok == j);
                if (oj == ok && oj != -1 || oj == k || ok == j) return bad;
                int a = j * Bits, b = k * Bits;
                for (int s = 1; s < Bits; s++)
                {
                    float px = Px[a + s - 1], py = Py[a + s - 1], qx = Px[a + s] - px, qy = Py[a + s] - py, low = qy < 0 ? py + qy : py, high = qy < 0 ? py : py + qy;
                    for (int t = 1; t < Bits; t++)
                    {
                        float ry = Py[b + t - 1], sy = Py[b + t];
                        if (ry > high && sy > high || ry < low && sy < low) continue;
                        float rx = Px[b + t - 1], sx = Px[b + t];
                        if ((qx * (ry - py) - qy * (rx - px)) * (qx * (sy - py) - qy * (sx - px)) >= 0) continue;
                        float vx = sx - rx, vy = sy - ry;
                        if ((vx * (py - ry) - vy * (px - rx)) * (vx * (py + qy - ry) - vy * (px + qx - rx)) < 0) return bad + 3.5f;
                    }
                }

                return bad;
            }

            /// <summary>How far the limb of one runs through the crown of another, or through the twigs under it; that of whoever it hangs on it may leave.</summary>
            float Pierce(int j, int k, bool own)
            {
                float x = X[k], y = Y[k] + Lift[k], r = 0.05f + Thick[j], wide = 1 / (Broad[k] + r), high = 1 / (Tall[k] + r), foot = Y[k], rise = 1 / (Lift[k] + 1e-3f), bad = 0;
                for (int s = j * Bits + (own ? Bits / 3 : 0), end = j * Bits + Bits; s < end; s++)
                {
                    float ex = Px[s] - x, py = Py[s], e;
                    if (py > y || Lift[k] < 0.02f)
                    {
                        float ey = (py - y) * high;
                        ex *= wide;
                        e = ex * ex + ey * ey;
                    }
                    else
                    {
                        if (py < foot - r) continue;
                        float v = (py - foot) * rise;
                        ex /= Broad[k] * (v < 0 ? 0.25f : 0.25f + 0.75f * v) + r;
                        e = ex * ex;
                    }

                    if (e < 1) bad += 1 - e;
                }

                return bad * (own ? 0.8f + 2 * r : 2.4f + 6 * r);
            }

            /// <summary>What is wrong with one by itself: too far out, into the middle, on flat wood, with a kink, back toward the middle, off its step.</summary>
            public float Alone(int k)
            {
                float x = X[k], y = Y[k] + Lift[k], side = Mathf.Abs(x), r = Thick[k], w = 0.35f + 5 * r, bad = 14 * Mathf.Max(0, side + Broad[k] - Half);
                for (int h = -3; h <= 3; h++)
                {
                    float t = 0.3f * h, half = Broad[k] * Mathf.Sqrt(1 - t * t) + 0.10f;
                    int row = Row(y + t * Tall[k]);
                    float into = x < 0 ? x + half - Left[row] : Right[row] - (x - half);
                    if (into > 0) bad += 6 * into;
                }

                int at = k * Bits;
                for (int s = at + 2; s < at + Bits; s++)
                {
                    if (Py[s] < Fork + 0.35f) continue;
                    int row = Row(Py[s]);
                    float into = Mathf.Min(Px[s] + r - Left[row], Right[row] - (Px[s] - r));
                    if (into > 0) bad += w * Mathf.Min(0.5f, into);
                }

                float ax = Px[at], dx = x - ax, dy = Y[k] - Py[at], far = Mathf.Sqrt(dx * dx + dy * dy) + 1e-5f;
                bad += 3.6f * w * Mathf.Max(0, 0.55f * Mathf.Abs(dx) - dy) + 2.2f * w * Mathf.Max(0, 0.6f - dy / (Mathf.Abs(dx) + 0.1f)) + 0.22f * w * far + 6 * w * Mathf.Max(0, 0.15f - dy);
                int over = Over[k], next = Next[k];
                if (next >= 0)
                {
                    // a bare knot lies on the way, not beside it
                    float ex = X[next] - x, ey = Y[next] - Y[k], cx = X[next] - ax, cy = Y[next] - Py[at];
                    bad += 5 * w * (far + Mathf.Sqrt(ex * ex + ey * ey) - Mathf.Sqrt(cx * cx + cy * cy));
                }

                if (over >= 0)
                {
                    bad += x < 0 != ax < 0 ? 6 + 2 * side : 1.3f * Mathf.Max(0, Mathf.Abs(ax) - side - 0.05f);
                    bad += 1.6f * w * Mathf.Max(0, 0.9f - (TipX[over] * dx + TipY[over] * dy) / far) * Mathf.Min(1, far);
                }

                if (Own[k] > 0)
                {
                    float off = (Y[k] - Step[k]) / Slack;
                    bad += 0.22f * off * off;
                }

                if (!float.IsNaN(Later[k])) bad += 0.8f * Mathf.Min(2.5f, Mathf.Abs(x - Later[k]));
                return bad;
            }

            int Row(float y) => Mathf.Clamp((int)((y - Ground) / Fine + 0.5f), 0, Left.Length - 1);

            /// <summary>Both sides carry as much and reach as far.</summary>
            float Balance()
            {
                float lean = 0, sum = 1e-6f, left = 0, right = 0;
                for (int k = 0; k < n; k++)
                {
                    lean += Own[k] * X[k];
                    sum += Own[k];
                    if (X[k] - Broad[k] < left) left = X[k] - Broad[k];
                    if (X[k] + Broad[k] > right) right = X[k] + Broad[k];
                }

                lean /= sum;
                return 5 * lean * lean + 0.8f * Mathf.Abs(left + right);
            }

            /// <summary>All that is wrong now.</summary>
            public float Whole()
            {
                float bad = Balance();
                for (int k = 0; k < n; k++)
                {
                    bad += Each[k] = Alone(k);
                    for (int j = 0; j < k; j++) bad += Pair[k * n + j] = Pair[j * n + k] = Between(j, k);
                }

                return bad;
            }

            /// <summary>Somewhere, by chance: the boughs in turn on either side.</summary>
            public void Throw(int seed)
            {
                System.Random dice = new System.Random(seed);
                float side = dice.Next(2) * 2 - 1;
                for (int k = 0; k < n; k++)
                {
                    int over = Over[k];
                    float x = over >= 0 ? X[over] + 0.8f * (float)dice.NextDouble() - 0.4f + (X[over] < 0 ? -0.3f : 0.3f) : (side = -side) * (0.8f + 0.55f * Half * (float)dice.NextDouble());
                    X[k] = Rests[k] ? (x < 0 ? -0.45f : 0.45f) * Girth : Mathf.Clamp(x, -Half, Half);
                    Y[k] = Step[k];
                    Bend(k);
                }
            }

            /// <summary>
            /// Many small moves, at first also bad ones, in the end only good ones. The crowns begin at a part of their size and grow
            /// while it cools, so that they slip past each other first. What is wrong at the end.
            /// </summary>
            public float Cool(int seed, int rounds, float hot, float small, float far)
            {
                System.Random dice = new System.Random(seed);
                float Dice() => 2 * (float)dice.NextDouble() - 1;
                List<int> tops = new List<int>();
                for (int k = 0; k < n; k++)
                {
                    if (Over[k] < 0) tops.Add(k);
                }

                float[] broad = (float[])Broad.Clone(), tall = (float[])Tall.Clone();
                float lean = 0;
                int stage = Math.Max(1, rounds / 24);
                for (int round = 0; round < rounds; round++)
                {
                    if (round % stage == 0)
                    {
                        float grown = Mathf.Lerp(small, 1, Mathf.Min(1, round / (0.7f * rounds)));
                        for (int j = 0; j < n; j++)
                        {
                            Broad[j] = broad[j] * grown;
                            Tall[j] = tall[j] * grown;
                            Bend(j);
                        }

                        Whole();
                        lean = Balance();
                    }

                    float part = round / (float)rounds, heat = hot * Mathf.Pow(0.009f / hot, part), stride = Mathf.Lerp(far, 0.05f, Mathf.Sqrt(part));
                    double what = dice.NextDouble();
                    bool turn = what < 0.12 && part < 0.75f;
                    int count = 0, k = turn ? tops[dice.Next(tops.Count)] : dice.Next(n), other = turn && what < 0.07 ? tops[dice.Next(tops.Count)] : -1;
                    for (int two = 0; two < 2; two++)
                    {
                        int of = two == 0 ? k : other;
                        if (of < 0) continue;
                        foreach (int j in Below[of])
                        {
                            if (moved[j]) continue;
                            moved[j] = true;
                            wasX[j] = X[j];
                            wasY[j] = Y[j];
                            set[count++] = j;
                        }
                    }

                    if (turn)
                    {
                        // a bough goes over to the other side, or two change sides
                        for (int s = 0; s < count; s++) X[set[s]] = -X[set[s]];
                    }
                    else if (what < 0.55)
                    {
                        if (!Rests[k]) X[k] += stride * Dice();
                        Y[k] = Mathf.Clamp(Y[k] + 0.6f * Drop[k] * Dice(), Step[k] - Drop[k], Step[k] + Slack);
                    }
                    else if (what < 0.92)
                    {
                        float dx = stride * Dice();
                        for (int s = 0; s < count; s++) X[set[s]] += Rests[set[s]] ? 0 : dx;
                    }
                    else
                    {
                        // what it carries goes over to its other side
                        for (int s = 0; s < count; s++) X[set[s]] = 2 * wasX[k] - X[set[s]];
                    }

                    // where it goes on through a knot, the wood of that bends too, and of all that comes out of it
                    foreach (int j in Beside[k])
                    {
                        if (moved[j]) continue;
                        moved[j] = true;
                        wasX[j] = X[j];
                        wasY[j] = Y[j];
                        set[count++] = j;
                    }

                    // whoever carries stands before what it carries, so the wood is bent from below
                    Array.Sort(set, 0, count);
                    for (int s = 0; s < count; s++) Bend(set[s]);
                    float before = lean, balance = Balance(), after = balance;
                    for (int s = 0; s < count; s++)
                    {
                        int a = set[s], row = a * n;
                        before += Each[a];
                        after += news[row + a] = Alone(a);
                        for (int j = 0; j < n; j++)
                        {
                            if (j == a || moved[j] && j < a) continue;
                            before += Pair[row + j];
                            after += news[row + j] = Between(a, j);
                        }
                    }

                    if (after <= before || dice.NextDouble() < Math.Exp((before - after) / heat))
                    {
                        lean = balance;
                        for (int s = 0; s < count; s++)
                        {
                            int a = set[s], row = a * n;
                            Each[a] = news[row + a];
                            for (int j = 0; j < n; j++)
                            {
                                if (j != a && !(moved[j] && j < a)) Pair[row + j] = Pair[j * n + a] = news[row + j];
                            }
                        }
                    }
                    else
                    {
                        for (int s = 0; s < count; s++) (X[set[s]], Y[set[s]]) = (wasX[set[s]], wasY[set[s]]);
                        for (int s = 0; s < count; s++) Bend(set[s]);
                    }

                    for (int s = 0; s < count; s++) moved[set[s]] = false;
                }

                return Whole();
            }

            /// <summary>Stands where it is told to; what is not known stays where it was thrown.</summary>
            public void Stand(Func<int, Vector2> at)
            {
                for (int k = 0; k < n; k++)
                {
                    Vector2 to = at(k);
                    if (!float.IsNaN(to.x)) (X[k], Y[k]) = (to.x, Mathf.Clamp(to.y, Step[k] - Drop[k], Step[k] + Slack));
                    Bend(k);
                }
            }
        }

        /// <summary>The boughs that were tried out, and where the wood of each meets.</summary>
        internal IEnumerable<(int node, Vector2 at)> Boughs()
        {
            foreach (int i in great ?? Array.Empty<int>()) yield return (i, place[i]);
        }

        /// <summary>How much is still wrong with the way they stand: the less, the better.</summary>
        public float Wrong { get; private set; }

        /// <summary>Most of them are known; and all of them, so that they need only be settled: what is new looks for its place.</summary>
        static bool Knows(Vector2[] kept, int[] boughs, out bool all)
        {
            int known = 0;
            foreach (int i in boughs) known += kept != null && !float.IsNaN(kept[i].x) ? 1 : 0;
            all = known == boughs.Length;
            return known > 0 && known >= 0.7f * boughs.Length;
        }

        int[] great;

        /// <summary>Half the height that is kept free over a large crown for its name and a line under that.</summary>
        float Named(int i) => Broad[Leafy(i)] > 0.4f ? 0.10f : 0;

        /// <summary>How much a limb still turns up to the light where it goes straight on through a knot without leaves.</summary>
        const float Rising = 0.2f;

        /// <summary>For a knot without leaves: the place in the list of what most of its wood goes on to; -1: it has leaves, or carries none of these.</summary>
        int On(int i, List<int> of)
        {
            int best = -1;
            if (Own[Leafy(i)] > 0) return best;
            for (int k = 0; k < of.Count; k++)
            {
                if (bough[of[k]] != of[k] && From(of[k]) == i && (best < 0 || Load[of[k]] > Load[of[best]])) best = k;
            }

            return best;
        }

        /// <summary>Half the breadth of a trunk through which so many leaves are carried.</summary>
        float Around(double through) => 1.10f * Fibre * Mathf.Sqrt((float)Math.Max(1, through));

        /// <summary>
        /// The few things known of a year of the past, all tried out together: each limb rises out of the trunk, the way down from the
        /// peak right over it, air between the crowns, and what stood somewhere in the year after stands there now if it can.
        /// </summary>
        void Few(ChainTreeLaw later, Vector2[] kept, int start)
        {
            double through = 0;
            List<int> mine = all.FindAll(i => !Root[i] && graft[i] < 0 && support[i] >= 0 && Load[i] > 0);
            foreach (int i in mine) through += bough[i] == i ? Load[i] : 0;
            girth = Around(through);
            Outline();
            great = mine.ToArray();
            int n = mine.Count + 1;
            if (n == 1) return;
            int[] of = new int[facts.Length];
            for (int k = 1; k < n; k++) of[mine[k - 1]] = k;
            float slack = 0.42f * (Y(4) - Y(3));
            HashSet<int> stair = new HashSet<int>(Line);
            // the first of them is the trunk itself
            float[] For(float trunk, Func<int, float> one)
            {
                float[] f = new float[n];
                f[0] = trunk;
                for (int k = 1; k < n; k++) f[k] = one(mine[k - 1]);
                return f;
            }

            // what grows out of its limb stands beside it: it needs room for both
            float Beside(int i)
            {
                float room = 0;
                if (grafts[i] != null) foreach (int g in grafts[i]) room += 0.6f * Broad[g];
                return room;
            }

            int[] from = mine.ConvertAll(i => Root[From(i)] ? 0 : of[From(i)]).ToArray(), to = mine.ConvertAll(i => of[i]).ToArray();
            Bent[] into = new Bent[n - 1], outOf = new Bent[n - 1];
            for (int k = 0; k < n - 1; k++)
            {
                int on = On(mine[k], mine);
                into[k] = on >= 0 ? new Bent(from[k], on + 1, Rising) : new Bent(from[k], k + 1, 0.75f);
            }

            for (int k = 0; k < n - 1; k++) outOf[k] = from[k] == 0 ? new Bent(-1, 0, 0) : into[from[k] - 1];
            float[] letters = For(0, i => 0.05f + 0.034f * facts[i].Brief.Length);
            HashSet<int> carries = new HashSet<int>(mine.FindAll(i => !Root[From(i)]).ConvertAll(From));
            double heaviest = mine.Max(i => Load[i]);
            Glass New() => new Glass
            {
                Count = n, Picked = 1, Trunked = true, Out = outOf, In = into, Peak = Peak >= 0 && !Root[Peak] ? of[Peak] : -1, Air = 1.2f, Low = Space.Ground + 0.30f, Half = Space.Wide / 2, Edge = Upright ? 4.3f : 6.6f, Row = For(Space.Fork, i => Y(level[i])), Slack = For(0.01f, i => slack),
                Broad = For(girth, i => Broad[Leafy(i)] + Beside(i)), Tall = For(0.05f, i => Tall[Leafy(i)]), Lift = For(-0.4f, i => Lift(Leafy(i))),
                Name = letters, Mass = For(0, i => 0.1f + (float)Math.Sqrt(Load[i]) * Leaf),
                Aside = For(0, i => carries.Contains(i) && Broad[Leafy(i)] > 0.08f ? 0.62f * Broad[Leafy(i)] + 0.05f : 0),
                Reach = For(0.1f, i => 0.5f + 1.35f * (Y(level[i]) - Space.Ground)), Want = For(float.NaN, i => later != null && later.Grows[i] && !later.Root[i] && later.place != null ? later.place[i].x : float.NaN),
                A = from, B = to, Under = new bool[n - 1], Bulk = Array.ConvertAll(great, i => (float)Math.Sqrt(Load[i] / heaviest)),
                Pull = mine.ConvertAll(i => stair.Contains(i) ? 1.1f : 0.05f).ToArray()
            };
            Glass best = Knows(kept, great, out bool stands) ? Settle(New(), k => k == 0 ? new Vector2(float.NaN, 0) : kept[mine[k - 1]], n, start, stands && start == 0) : Pour(New, 900 * n, 6 * start);
            Wrong = best.Wrong;
            for (int k = 1; k < n; k++)
            {
                int i = mine[k - 1];
                place[i] = new Vector2(best.X[k], best.Y[k]);
                aside[i] = aside[Leafy(i)] = best.Leafy[k] - best.X[k];
            }

            for (int k = 0; k < n - 1; k++)
            {
                int i = mine[k], next = mine[into[k].Q - 1];
                tip[i] = Into(bough[i] == i ? new Vector2(Mathf.Sign(place[i].x) * 0.5f * girth, Forks(place[i])) : place[From(i)], place[next], into[k].Up);
            }
        }

        void Boughs(ChainTreeLaw later, Vector2[] kept, int start)
        {
            double sum = 1e-6, through = 0;
            foreach (int i in all)
            {
                sum += Root[i] ? 0 : Own[i];
                through += bough[i] == i ? Load[i] : 0;
            }

            // whoever carries stands before what it carries
            List<int> mine = all.FindAll(i => !Root[i] && !inner[i] && i != heart && graft[i] < 0 && (Load[i] >= 0.011 * sum || Own[i] >= 0.005 * sum));
            mine.Sort((a, b) => level[a] != level[b] ? level[a].CompareTo(level[b]) : Own[a] > 0 != Own[b] > 0 ? (Own[a] > 0).CompareTo(Own[b] > 0) : Load[a] != Load[b] ? Load[b].CompareTo(Load[a]) : a.CompareTo(b));
            if (heart >= 0) place[heart] = new Vector2(0, Y(level[heart]));
            girth = Around(through);
            Outline();
            great = mine.ToArray();
            int n = great.Length;
            if (n == 0) return;
            float slack = 0.45f * (Y(4) - Y(3));
            int[] over = Array.ConvertAll(great, i => bough[i] == i ? heart >= 0 && From(i) == heart ? -2 : -1 : mine.IndexOf(From(i))), next = Array.ConvertAll(great, i => On(i, mine));
            int[][] beside = new int[n][];
            for (int k = 0; k < n; k++)
            {
                List<int> with = new List<int>();
                if (over[k] >= 0 && next[over[k]] == k)
                {
                    with.Add(over[k]);
                    for (int j = 0; j < n; j++)
                    {
                        if (j != k && over[j] == over[k]) with.Add(j);
                    }
                }

                beside[k] = with.ToArray();
            }

            Grove New() => new Grove
            {
                Over = over, Next = next, Beside = beside,
                Rests = Array.ConvertAll(great, i => support[i] < 0),
                // over a large crown stands its name
                Broad = Array.ConvertAll(great, i => Broad[Leafy(i)]), Tall = Array.ConvertAll(great, i => Tall[Leafy(i)] + Named(i)), Lift = Array.ConvertAll(great, i => Lift(Leafy(i)) + Named(i)),
                Thick = Array.ConvertAll(great, i => Fibre * Mathf.Sqrt((float)Load[i])), Step = Array.ConvertAll(great, i => Y(level[i])),
                // a knot without leaves may lie anywhere on the way up
                Slack = slack, Drop = Array.ConvertAll(great, i => Own[i] > 0 ? slack : 2.6f * slack),
                Own = Array.ConvertAll(great, i => (float)Own[i]), Later = Array.ConvertAll(great, i => later != null && later.Grows[i] && !later.Root[i] ? later.place[i].x : float.NaN),
                Half = 0.5f * Space.Wide, Fork = Space.Fork, Ground = Space.Ground, Girth = girth, HeartY = heart >= 0 ? place[heart].y : 0, Left = innerLeft, Right = innerRight
            };
            Grove Begin(int seed)
            {
                Grove g = New();
                List<int>[] carried = new List<int>[n];
                for (int k = 0; k < n; k++) carried[k] = new List<int> { k };
                for (int k = n - 1; k >= 0; k--)
                {
                    if (g.Over[k] >= 0) carried[g.Over[k]].AddRange(carried[k]);
                }

                g.Below = Array.ConvertAll(carried, c => c.ToArray());
                g.Begin(n);
                g.Throw(seed);
                return g;
            }

            Grove best;
            if (Knows(kept, great, out bool stands))
            {
                best = Begin(0);
                best.Stand(k => kept[great[k]]);
                Wrong = stands && start == 0 ? best.Cool(0, 60 * n, 0.05f, 1, 0.10f) : best.Cool(start, 400 * n, 0.8f, 0.9f, 0.6f);
            }
            else
            {
                const int First = 4, Then = 2;
                Grove[] tries = new Grove[First];
                float[] cost = new float[First];
                int[] rank = new int[First];
                Parallel.For(0, First, s =>
                {
                    rank[s] = s;
                    tries[s] = Begin(First * start + s);
                    cost[s] = tries[s].Cool(First * start + s, 120 * n, 4, 0.2f, 1.8f);
                });

                // the best few are gone over again, longer and cooler
                Array.Sort(cost, rank);
                Parallel.For(0, Then, s => cost[s] = tries[rank[s]].Cool(First * start + rank[s] + 50000, 400 * n, 1.2f, 0.8f, 1));
                int least = 0;
                for (int s = 1; s < Then; s++) least = cost[s] < cost[least] - 1e-4f ? s : least;
                best = tries[rank[least]];
                Wrong = cost[least];
            }

            for (int k = 0; k < n; k++)
            {
                place[great[k]] = new Vector2(best.X[k], best.Y[k]);
                tip[great[k]] = new Vector2(best.TipX[k], best.TipY[k]);
            }
        }

        /// <summary>The way of a limb: it leaves along the wood it comes from, goes outward, and up into its crown.</summary>
        static void Reach(Vector3 from, Vector3 along, Vector3 to, Vector3 into, Vector3[] way, int first, int count)
        {
            float far = (to - from).magnitude, bend = Mathf.Min(0.85f * far, 1.7f * Mathf.Max(0, to.y - from.y) + 0.12f);
            for (int s = 0; s < count; s++)
            {
                float t = s / (count - 1f), q = 1 - t;
                way[first + s] = (1 + 2 * t) * q * q * from + t * q * q * bend * along + t * t * (3 - 2 * t) * to - t * t * q * bend * into;
            }
        }

        /// <summary>How the wood of something comes in: half on its way, half up to the light.</summary>
        static Vector3 Into(Vector3 from, Vector3 to, float rise = 0.75f)
        {
            Vector3 d = to - from;
            return ((rise > Rising ? 0.6f : 1) * d / Mathf.Max(1e-4f, d.magnitude) + rise * Vector3.up).normalized;
        }

        /// <summary>How high on the trunk a limb leaves it: the farther out and the lower it goes, the lower.</summary>
        float Forks(Vector2 to) => Mathf.Clamp(to.y - 0.62f * Mathf.Max(0, Mathf.Abs(to.x) - 0.1f), Space.Ground + 0.42f, Space.Fork);

        /// <summary>How far from the height of its step something may stand: less than half a step.</summary>
        float Slack => 0.45f * (Y(4) - Y(3));

        static bool Cut(Vector2 a, Vector2 b, Vector2 c, Vector2 d)
        {
            float Side(Vector2 p, Vector2 q, Vector2 r) => (q.x - p.x) * (r.y - p.y) - (q.y - p.y) * (r.x - p.x);
            return Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0;
        }

        // ---- the small things

        /// <summary>
        /// Every small thing gets a twig of its own beside what it hangs on: the nearest free place at the height of its step, where it
        /// neither touches another nor hangs before a limb, a little higher or lower than its neighbours.
        /// </summary>
        void Twigs()
        {
            bool[] stands = new bool[facts.Length];
            List<int> order = new List<int>(), there = new List<int>();
            foreach (int i in all)
            {
                stands[i] = Root[i] || inner[i] || i == heart || great != null && Array.IndexOf(great, i) >= 0;
                if (!stands[i]) order.Add(i);
                else if (!Root[i]) there.Add(i);
            }

            // first what has wood of its own, then what grows out of that of others
            order.Sort((a, b) => graft[a] < 0 != graft[b] < 0 ? (graft[a] < 0 ? -1 : 1) : level[a] != level[b] ? level[a].CompareTo(level[b]) : Load[a] != Load[b] ? Load[b].CompareTo(Load[a]) : a.CompareTo(b));
            List<(Vector2[] way, float r, int of)> limbs = new List<(Vector2[], float, int)>();
            foreach (int i in there)
            {
                if (inner[i]) continue;
                if (i != heart && graft[i] < 0) limbs.Add((Way2(i, place[i], tip[i]), Fibre * Mathf.Sqrt((float)Load[i]), i));
            }

            float[] steps = { 0.35f, -0.45f, 0.8f, 0 };
            foreach (int i in order)
            {
                bool on = graft[i] >= 0;
                if (on && Tradeless(i))
                {
                    stem[i] = place[i] = place[graft[i]];
                    there.Add(i);
                    continue;
                }

                int from = on ? graft[i] : bough[i] == i ? -1 : From(i);
                Vector2 start = on ? stem[i] = Beside(from, Y(level[i])) : from >= 0 ? place[from] : new Vector2(0, Forks(new Vector2(0, Y(level[i]))));
                float best = float.PositiveInfinity, reach = from >= 0 ? 1.5f : 0.42f * Space.Wide;
                Vector2 found = start + Vector2.up * 0.2f;
                if (Load[i] <= 0)
                {
                    // nothing hangs on it and it keeps nothing: it waits out of sight until it is picked
                    place[i] = new Vector2(start.x + 0.12f * Mathf.Sign(start.x), Y(level[i]));
                    continue;
                }

                for (float dx = -reach; dx <= reach + 0.001f; dx += 0.075f)
                {
                    for (int v = 0; v < steps.Length; v++)
                    {
                        Vector2 at = new Vector2(start.x + dx, Y(level[i]) + steps[(v + i) % steps.Length] * Slack);
                        float bad = Where(i, from, start, at, there, limbs) + 0.02f * v;
                        if (bad >= best) continue;
                        best = bad;
                        found = at;
                    }
                }

                place[i] = found;
                tip[i] = Into(from >= 0 ? start : new Vector2(Mathf.Sign(found.x) * 0.5f * girth, Forks(found)), found);
                there.Add(i);
                if (!on) limbs.Add((Way2(i, found, tip[i]), Fibre * Mathf.Sqrt((float)Load[i]), i));
            }
        }

        /// <summary>Where the limb of a thing passes a height, or comes nearest to it, in its upper half.</summary>
        Vector2 Beside(int of, float y)
        {
            if (support[of] < 0 || of == heart) return place[of];
            Vector2[] way = Way2(of, place[of], tip[of]);
            Vector2 best = way[Bits - 1];
            for (int s = Bits / 2; s < Bits; s++)
            {
                if (Mathf.Abs(way[s].y - y) < Mathf.Abs(best.y - y)) best = way[s];
            }

            return best;
        }

        /// <summary>The way of a limb seen from the front.</summary>
        Vector2[] Way2(int i, Vector2 at, Vector2 into)
        {
            Vector2 from, along;
            if (bough[i] != i && From(i) >= 0) (from, along) = (place[From(i)], tip[From(i)]);
            else if (heart >= 0 && From(i) == heart) (from, along) = (place[heart], Vector2.up);
            else (from, along) = (new Vector2(Mathf.Sign(at.x) * 0.5f * girth, Forks(at)), Vector2.up);
            Vector3[] way = new Vector3[Bits];
            Reach(from, along, at, into, way, 0, Bits);
            Vector2[] flat = new Vector2[Bits];
            for (int s = 0; s < Bits; s++) flat[s] = way[s];
            return flat;
        }

        /// <summary>How badly a small thing would hang there.</summary>
        float Where(int i, int from, Vector2 start, Vector2 at, List<int> there, List<(Vector2[] way, float r, int of)> limbs)
        {
            float bad = 0, y = at.y + Lift(i), side = Mathf.Abs(at.x);
            if (side + Broad[i] > 0.5f * Space.Wide) return 1e6f;
            if (from < 0) start = new Vector2(Mathf.Sign(at.x) * 0.5f * girth, Forks(at));
            Vector2 d = at - start;
            bad += 0.8f * d.magnitude + 1.5f * Mathf.Max(0, 0.5f * Mathf.Abs(d.x) - d.y) + 3 * Mathf.Max(0, 0.05f - d.y);
            if (from >= 0) bad += 0.8f * Mathf.Max(0, Mathf.Abs(start.x) - side);
            if (y - Tall[i] < Space.Fork + 0.1f && side < girth + Broad[i] + 0.1f) bad += 3;
            for (float h = -1; h <= 1; h += 0.5f)
            {
                int row = Mathf.Clamp(Mathf.RoundToInt((y + h * Tall[i] - Space.Ground) / Fine), 0, innerLeft.Length - 1);
                float into = at.x < 0 ? at.x + Broad[i] + 0.05f - innerLeft[row] : innerRight[row] - (at.x - Broad[i] - 0.05f);
                if (into > 0) bad += 1 + 2 * into;
            }

            foreach (int j in there)
            {
                float wide = Broad[i] + Broad[j] + 0.05f, high = Tall[i] + Tall[j] + 0.05f, jy = place[j].y + Lift(j), jx = place[j].x + aside[j], ex = (at.x - jx) / wide, ey = (y - jy) / high, e = ex * ex + ey * ey;
                if (e < 1) bad += 2 + 6 * (1 - e);
                else if (Mathf.Abs(at.y - place[j].y) < 0.03f && ex * ex < 4) bad += 0.15f;
                if (j == from || Broad[j] < 0.1f) continue;
                // its twig before the crown of another
                for (float t = 0.2f; t < 1; t += 0.2f)
                {
                    ex = (start.x + t * d.x - jx) / (Broad[j] + 0.03f);
                    ey = (start.y + t * d.y - jy) / (Tall[j] + 0.03f);
                    if (ex * ex + ey * ey < 1) bad += 0.35f + Broad[j];
                }
            }

            foreach ((Vector2[] way, float r, int of) in limbs)
            {
                if (of == from && from >= 0) continue;
                float wide = Broad[i] + r + 0.03f, high = Tall[i] + r + 0.03f;
                for (int s = 1; s < Bits; s++)
                {
                    float ex = (way[s].x - at.x) / wide, ey = (way[s].y - y) / high, e = ex * ex + ey * ey;
                    if (e < 1) bad += 0.8f * (1 - e);
                    if (Load[of] > 4 * Load[i] && Cut(way[s - 1], way[s], start, at)) bad += From(of) == from ? 0.2f : 0.9f;
                }
            }

            return bad;
        }

        // ---- depth

        float[] deep;

        /// <summary>Where the eye is at rest, as near as it need be known here: what stands farther back is drawn as much larger and wider as it looks smaller.</summary>
        Vector3 Eye => Upright ? new Vector3(0, 6.6f, -24) : new Vector3(0, 4.15f, -11.6f);

        Vector3 Behind(Vector2 seen, float z)
        {
            Vector3 eye = Eye, q = new Vector3(seen.x, seen.y, 0);
            return eye + (q - eye) * (1 + z / -eye.z);
        }

        /// <summary>
        /// Before and behind: seen from the front nothing changes, but from the side it is a tree. Each bough grows a little forward or
        /// back, the heavy ones in turn, and one whose limb passes the crown of another goes behind it.
        /// </summary>
        void Deepen()
        {
            int n = facts.Length;
            deep = new float[n];
            float[] turn = new float[n];
            List<int> tops = new List<int>();
            foreach (int i in all)
            {
                if (bough[i] == i && !inner[i]) tops.Add(i);
            }

            tops.Sort((a, b) => Load[a] != Load[b] ? Load[b].CompareTo(Load[a]) : a.CompareTo(b));
            float[] angles = { 0.30f, -0.26f, 0.12f, -0.10f, 0.36f, -0.34f, 0.02f, 0.22f, -0.20f };
            int left = 0, right = 0;
            foreach (int t in tops) turn[t] = angles[(place[t].x < 0 ? left++ + 1 : right++) % angles.Length];
            foreach (int i in all)
            {
                float side = Mathf.Abs(place[i].x), chance = (i * 0.618f + 0.31f) % 1 * 2 - 1;
                if (Root[i] || graft[i] >= 0) continue;
                if (i == heart) deep[i] = 0.12f;
                else if (inner[i])
                {
                    float half = 0.5f * Space.Crown * Mathf.Clamp01((level[i] - 2) / (top - 2)), round = Mathf.Sqrt(Mathf.Max(0, half * half - side * side));
                    deep[i] = Array.IndexOf(Line, i) >= 0 ? -0.22f : 0.55f * chance * round;
                }
                else
                {
                    float small = Mathf.Clamp01(1 - Broad[i] / 0.5f);
                    deep[i] = Mathf.Clamp(turn[bough[i]] * side * 1.15f + 0.22f * small * chance, -1.5f, 1.5f);
                }
            }

            // a limb that passes the crown of another goes behind it
            for (int round = 0; round < 3; round++)
            {
                foreach (int i in all)
                {
                    if (Root[i] || inner[i] || i == heart || Load[i] <= 0 || graft[i] >= 0) continue;
                    Vector2[] way = Way2(i, place[i], tip[i]);
                    int from = bough[i] == i ? -1 : From(i);
                    foreach (int k in all)
                    {
                        if (k == i || k == from || Root[k] || inner[k] || Own[k] <= 0 || Broad[k] < 0.12f) continue;
                        float y = place[k].y + Lift(k), start = from >= 0 ? deep[from] : 0;
                        for (int s = 3; s < Bits; s++)
                        {
                            float t = s / (Bits - 1f), ex = (way[s].x - place[k].x - aside[k]) / Broad[k], ey = (way[s].y - y) / Tall[k];
                            if (ex * ex + ey * ey < 1) deep[i] = Mathf.Min(1.7f, Mathf.Max(deep[i], start + (deep[k] + 0.5f * Broad[k] - start) / t));
                        }
                    }
                }
            }

            foreach (int i in all)
            {
                if (graft[i] >= 0) deep[i] = deep[graft[i]] - (inner[i] || Tradeless(i) ? 0 : 0.1f);
            }

            foreach (int i in all)
            {
                if (Root[i]) continue;
                Foot[i] = Behind(graft[i] >= 0 ? stem[i] : place[i], deep[i]);
                At[i] = Behind(place[i] + new Vector2(aside[i], Lift(i)), deep[i]);
                float near = 1 + deep[i] / -Eye.z;
                Broad[i] *= near;
                Tall[i] *= near;
            }
        }

        // ---- the roots

        /// <summary>
        /// The roots spread under the tree like a mirror of its crown: each on the side of what it serves, the heavy ones deep under the
        /// trunk, the others farther out and nearer to the ground, in two rounds, before and behind; and on the side where it stood in the
        /// year after.
        /// </summary>
        void Roots(ChainTreeLaw later)
        {
            List<int> ground = new List<int>();
            float[] serves = new float[facts.Length], by = new float[facts.Length];
            foreach (int i in all)
            {
                if (Root[i]) ground.Add(i);
            }

            foreach (ChainNet.Link a in links)
            {
                if (!Root[a.from] || Root[a.to]) continue;
                float w = support[a.to] == a.Index ? 1 + (float)Load[a.to] : 0.01f * a.need;
                serves[a.from] += w * place[a.to].x;
                by[a.from] += w;
            }

            foreach (int i in ground)
            {
                serves[i] = by[i] > 0 ? serves[i] / by[i] : 0;
                if (later != null && later.Grows[i] && later.Root[i]) serves[i] = Mathf.Lerp(serves[i], later.place[i].x, 0.35f);
            }

            ground.Sort((a, b) => serves[a] != serves[b] ? serves[a].CompareTo(serves[b]) : a.CompareTo(b));
            int n = ground.Count;
            if (n == 0) return;
            // as broad as the crown over them, and each with the room that its wood and its leaves take
            float Room(int i) => 0.10f + 1.1f * (Own[i] > 0 ? Broad[i] : 0) + 2.6f * Knot[i];
            float sum = 0, so = 0, far = 0;
            foreach (int i in ground) sum += Room(i);
            foreach (int i in all) far = Root[i] ? far : Mathf.Max(far, Mathf.Abs(place[i].x) + Broad[i]);
            float half = Mathf.Clamp(0.70f * far, 0.16f * Space.Wide, 0.35f * Space.Wide), dig = Space.Dig * Mathf.Lerp(0.75f, 1, half / (0.35f * Space.Wide));
            for (int k = 0; k < n; k++)
            {
                int i = ground[k];
                float t = 2 * (so + Room(i) / 2) / sum - 1, heavy = Mathf.Clamp01(Knot[i] / (0.35f * girth)), low = Mathf.Lerp(k % 2 == 0 ? 1 : 0.62f, 0.85f, heavy);
                so += Room(i);
                deep[i] = (k % 2 == 0 ? -1 : 1) * (0.25f + 0.45f * ((k * 0.618f) % 1));
                place[i] = new Vector2(t * half, Space.Ground - 0.12f - dig * low * (0.42f + 0.58f * Mathf.Sqrt(1 - 0.85f * t * t)));
                At[i] = Foot[i] = Behind(place[i], deep[i]);
            }
        }

        // ---- the limbs

        /// <summary>
        /// The way of every limb: out of the ground, up through the trunk, out along its bough; in the crown through the gaps left for it.
        /// Then they push each other aside until they lie side by side, and all bend alike.
        /// </summary>
        void Limbs()
        {
            Dictionary<int, Vector2> low = new Dictionary<int, Vector2>(), high = new Dictionary<int, Vector2>();
            List<ChainNet.Link> rising = new List<ChainNet.Link>();
            int[] holds = new int[facts.Length];
            Array.Fill(holds, -1);
            double[] most = new double[facts.Length];
            foreach (ChainNet.Link a in links)
            {
                bool mine = support[a.to] == a.Index;
                Shows[a.Index] = mine && Load[a.to] > 0;
                if (!mine) weight[a.Index] = 0.12 * a.need * Math.Min(Load[a.to], 600);
                // a root on which nothing hangs still holds on to who could least do without it, of those it reaches without passing a crown
                if (!Root[a.from] || Own[a.from] <= 0 || Kids(a.from).Count > 0 || Root[a.to]) continue;
                double clings = a.Gate * (1 + 0.01 * a.usd) * (Clear(a.to) ? 1 : 0.02);
                if (clings <= most[a.from]) continue;
                most[a.from] = clings;
                holds[a.from] = a.Index;
            }

            foreach (int h in holds)
            {
                if (h < 0) continue;
                Shows[h] = true;
                weight[h] = Math.Max(weight[h], 0.5 * Own[net.Links[h].from]);
            }

            foreach (ChainNet.Link a in links)
            {
                Thick[a.Index] = Fibre * Mathf.Sqrt((float)Math.Max(0.4, weight[a.Index]));
                if (Root[a.from] && !Root[a.to]) rising.Add(a);
            }

            Mix();
            Seat(rising, a => place[a.from].x, girth, low);
            Seat(rising, a => place[a.to].x + 0.02f * place[a.from].x, girth, high);
            foreach (ChainNet.Link a in rising)
            {
                // what goes into the crown runs up the front, where it is seen; the great limbs leave from the sides and the back
                bool front = inner[a.to];
                Vector2 h = high[a.Index], l = low[a.Index];
                high[a.Index] = new Vector2(h.x * (front ? 0.6f : 1), front ? -Mathf.Abs(h.y) - 0.25f * girth : a.to == heart ? 0.2f * h.y : Mathf.Lerp(0.5f * Mathf.Abs(h.y), Mathf.Sign(deep[a.to]) * Mathf.Abs(h.y), 0.6f));
                low[a.Index] = new Vector2(l.x, front ? -Mathf.Abs(l.y) : l.y);
            }

            Vector3[][] grown = new Vector3[links.Count][];
            Parallel.For(0, links.Count, k =>
            {
                ChainNet.Link a = links[k];
                int i = a.Index;
                grown[k] = low.TryGetValue(i, out Vector2 l) ? OutOfTheGround(a, l, high[i]) : Onward(a);
                Vector3[] old = new Vector3[Steps];
                for (int round = 0; round < 6; round++) Ease(grown[k], old);
            });

            // in a small tree a long thread across the crown would be all one sees
            if (Moment < net.Moments.Count - 1)
            {
                Dictionary<int, Vector3[]> ways = new Dictionary<int, Vector3[]>();
                for (int k = 0; k < links.Count; k++) ways[links[k].Index] = grown[k];
                for (int k = 0; k < links.Count; k++)
                {
                    if (Array.IndexOf(holds, links[k].Index) >= 0) grown[k] = Cling(links[k], ways);
                }
            }

            List<Vector3[]> seen = new List<Vector3[]>();
            List<float> thick = new List<float>();
            for (int k = 0; k < links.Count; k++)
            {
                if (!Shows[links[k].Index]) continue;
                seen.Add(grown[k]);
                thick.Add(Thick[links[k].Index]);
            }

            Pack(seen, thick, 40, 0.90f, 0.05f, 0.5f, 2.6f);
            for (int k = 0; k < links.Count; k++) Lay(links[k], grown[k]);
            foreach (int i in all)
            {
                At[i] = Warp(At[i]);
                Foot[i] = Warp(Foot[i]);
            }

            foreach (int i in all)
            {
                if (graft[i] < 0) continue;
                Vector3[] way = support[graft[i]] >= 0 && Shows[support[graft[i]]] && !Tradeless(i) ? Way[support[graft[i]]] : null;
                Vector3 foot = Foot[graft[i]], want = Foot[i];
                for (int s = 0; way != null && s < Steps; s++)
                {
                    if ((way[s] - want).sqrMagnitude < (foot - want).sqrMagnitude) foot = way[s];
                }

                Foot[i] = foot;
            }
        }

        /// <summary>What a thing needs too, but does not hang on, climbs to it like ivy: before the wood that carries it, from the ground up.</summary>
        Vector3[] Cling(ChainNet.Link a, Dictionary<int, Vector3[]> ways)
        {
            List<ChainNet.Link> wood = new List<ChainNet.Link>();
            for (int i = a.to; support[i] >= 0 && !Root[i]; i = wood[wood.Count - 1].from) wood.Add(net.Links[support[i]]);
            if (wood.Count == 0) return ways[a.Index];
            wood.Reverse();
            List<Vector3> way = new List<Vector3>();
            foreach (Vector3 p in ways[a.Index])
            {
                if (p.y > Space.Ground - 0.05f) break;
                way.Add(p);
            }

            foreach (ChainNet.Link l in wood)
            {
                Vector3 before = new Vector3(0, 0, -0.9f * (Thick[l.Index] + Thick[a.Index]));
                foreach (Vector3 p in ways[l.Index])
                {
                    if (p.y > Space.Ground + 0.2f && (p + before - way[way.Count - 1]).sqrMagnitude > 1e-6f) way.Add(p + before);
                }
            }

            way.Add(Foot[a.to]);
            return Evenly(way, Steps);
        }

        /// <summary>The same way in so many steps, all as long, and eased.</summary>
        static Vector3[] Evenly(List<Vector3> way, int count)
        {
            float[] run = new float[way.Count];
            for (int j = 1; j < run.Length; j++) run[j] = run[j - 1] + (way[j] - way[j - 1]).magnitude;
            Vector3[] p = new Vector3[count], old = new Vector3[count];
            for (int s = 0, at = 0; s < count; s++)
            {
                float d = s / (count - 1f) * run[run.Length - 1];
                while (at < run.Length - 2 && run[at + 1] < d) at++;
                p[s] = Vector3.Lerp(way[at], way[at + 1], (d - run[at]) / Mathf.Max(1e-6f, run[at + 1] - run[at]));
            }

            for (int round = 0; round < 12; round++) Ease(p, old);
            return p;
        }

        /// <summary>From the fork one reaches it without passing the crown of another.</summary>
        bool Clear(int i)
        {
            Vector2 to = place[i], from = new Vector2(Mathf.Sign(to.x) * 0.5f * girth, Mathf.Min(Forks(to), to.y));
            foreach (int k in all)
            {
                if (k == i || Root[k] || k == heart || Own[k] <= 0 || Broad[k] < 0.12f) continue;
                for (float t = 0.1f; t < 0.95f; t += 0.1f)
                {
                    float ex = (Mathf.Lerp(from.x, to.x, t) - place[k].x) / Broad[k], ey = (Mathf.Lerp(from.y, to.y, t) - place[k].y - Lift(k)) / Tall[k];
                    if (ex * ex + ey * ey < 1) return false;
                }
            }

            return true;
        }

        static readonly Vector3 up = Vector3.up;

        Vector3 Tip(int i) => new Vector3(tip[i].x, tip[i].y, deep[i] * 0.25f).normalized;

        /// <summary>From the ground to what stands on it: up into the trunk, through it, and out.</summary>
        Vector3[] OutOfTheGround(ChainNet.Link a, Vector2 low, Vector2 high)
        {
            Vector3 root = Foot[a.from], to = Foot[a.to], foot = new Vector3(low.x, Space.Ground, low.y);
            float leaves = a.to == heart ? place[a.to].y - 0.3f : inner[a.to] ? Space.Fork : Forks(place[a.to]);
            Vector3 fork = new Vector3(high.x, leaves, high.y);
            float under = (foot - root).magnitude, trunk = Mathf.Max(0.05f, leaves - Space.Ground), rest = (to - fork).magnitude, sum = under + trunk + rest;
            int first = Mathf.Clamp(Mathf.RoundToInt(Steps * under / sum), 6, Steps / 2), second = Mathf.Clamp(Mathf.RoundToInt(Steps * trunk / sum), 3, 12), third = Steps - first - second;
            Vector3[] p = new Vector3[Steps];
            // like a limb turned over: down out of the trunk, outward, and down into its end
            Vector3 d = foot - root, into = (0.75f * d / Mathf.Max(1e-4f, under) + 0.6f * up).normalized;
            float bend = Mathf.Min(0.9f * under, 1.7f * Mathf.Abs(d.y) + 0.15f);
            for (int s = 0; s < first; s++)
            {
                float t = s / (float)first, q = 1 - t;
                p[s] = (1 + 2 * t) * q * q * root + t * q * q * bend * into + t * t * (3 - 2 * t) * foot - t * t * q * bend * up;
            }

            for (int s = 0; s < second; s++)
            {
                float t = s / (float)second;
                p[first + s] = Vector3.Lerp(foot, fork, t) + (Smooth(t) - t) * new Vector3(fork.x - foot.x, 0, fork.z - foot.z);
            }

            if (!inner[a.to] || support[a.to] != a.Index || gaps[a.to] == null)
            {
                Reach(fork, up, to, a.to == heart ? up : Tip(a.to), p, first + second - 1, third + 1);
                return p;
            }

            Climb(Through(a.to, new Vector2(fork.x, fork.y)), fork.z, deep[a.to], p, first + second - 1, third + 1);
            p[Steps - 1] = to;
            return p;
        }

        /// <summary>From one thing up to the next.</summary>
        Vector3[] Onward(ChainNet.Link a)
        {
            Vector3[] p = new Vector3[Steps];
            if (support[a.to] == a.Index && inner[a.to] && gaps[a.to] != null && (inner[a.from] || a.from == heart))
            {
                Climb(Through(a.to, place[a.from]), deep[a.from], deep[a.to], p, 0, Steps);
                p[0] = Foot[a.from];
                p[Steps - 1] = Foot[a.to];
                return p;
            }

            Reach(Foot[a.from], a.from == heart || Root[a.from] ? up : Tip(a.from), Foot[a.to], Root[a.to] ? up : Tip(a.to), p, 0, Steps);
            return p;
        }

        /// <summary>A limb of the crown: through its gaps, evenly, then eased until it bends like wood.</summary>
        void Climb(List<Vector2> through, float from, float to, Vector3[] p, int first, int count)
        {
            float[] run = new float[through.Count];
            for (int j = 1; j < run.Length; j++) run[j] = run[j - 1] + (through[j] - through[j - 1]).magnitude;
            int at = 0;
            Vector3[] way = new Vector3[count], old = new Vector3[count];
            for (int s = 0; s < count; s++)
            {
                float t = s / (count - 1f), d = t * run[run.Length - 1];
                while (at < run.Length - 2 && run[at + 1] < d) at++;
                Vector2 q = Vector2.Lerp(through[at], through[at + 1], (d - run[at]) / Mathf.Max(1e-6f, run[at + 1] - run[at]));
                way[s] = Behind(q, Mathf.Lerp(from, to, Smooth(t)));
            }

            for (int round = 0; round < 24; round++) Ease(way, old);
            Array.Copy(way, 0, p, first, count);
        }

        /// <summary>Places for limbs side by side in a round, in the order of where they go: each as wide as what it carries.</summary>
        void Seat(List<ChainNet.Link> of, Func<ChainNet.Link, float> key, float round, Dictionary<int, Vector2> into)
        {
            if (of.Count == 0) return;
            of.Sort((a, b) =>
            {
                int c = key(a).CompareTo(key(b));
                return c != 0 ? c : a.Index.CompareTo(b.Index);
            });
            double sum = 1e-9, so = 0;
            foreach (ChainNet.Link a in of) sum += weight[a.Index];
            for (int j = 0; j < of.Count; j++)
            {
                double w = weight[of[j].Index];
                float x = Disc((float)((so + w / 2) / sum)), d = Mathf.Sqrt(Mathf.Max(0, 1 - x * x));
                so += w;
                into[of[j].Index] = new Vector2(x * round, (j * 0.618f % 1 * 2 - 1) * d * round);
            }
        }

        static readonly float[] disc = MakeDisc();

        static float[] MakeDisc()
        {
            float[] f = new float[201];
            for (int i = 1; i <= 200; i++)
            {
                float g = (i - 0.5f) / 100 - 1;
                f[i] = f[i - 1] + Mathf.Sqrt(Mathf.Max(0, 1 - g * g));
            }

            for (int i = 0; i <= 200; i++) f[i] /= f[200];
            return f;
        }

        /// <summary>From where to where across a round a part of its area reaches, -1 to 1.</summary>
        static float Disc(float part)
        {
            int i = Array.BinarySearch(disc, part);
            if (i < 0) i = ~i;
            i = Mathf.Clamp(i, 1, 200);
            float t = (part - disc[i - 1]) / Mathf.Max(1e-9f, disc[i] - disc[i - 1]);
            return (i - 1 + t) / 100 - 1;
        }

        static float Smooth(float t) => t * t * (3 - 2 * t);

        /// <summary>What runs through each limb: its supplier's own work, or in the crown that of all the thing above needs.</summary>
        void Mix()
        {
            foreach (ChainNet.Link a in links)
            {
                Vector3 m = Of(facts[a.from]);
                if (support[a.to] == a.Index)
                {
                    m *= 0.5f;
                    float sum = 0;
                    Vector3 rest = Vector3.zero;
                    foreach (ChainNet.Link o in facts[a.to].Needs)
                    {
                        if (!Grows[o.from]) continue;
                        rest += o.need * Of(facts[o.from]);
                        sum += o.need;
                    }

                    m += 0.5f * rest / Mathf.Max(1e-6f, sum);
                }

                Made[a.Index] = m / Mathf.Max(1e-6f, m.x + m.y + m.z);
            }

            static Vector3 Of(ChainNet.Node n) => new Vector3(n.works[0], n.works[1], n.works[2]);
        }

        void Lay(ChainNet.Link a, Vector3[] grown)
        {
            // the app reads a way as the money goes: from who pays to who is paid
            Vector3[] way = new Vector3[Steps];
            float length = 0;
            for (int s = 0; s < Steps; s++)
            {
                way[s] = Warp(grown[Steps - 1 - s]);
                if (s > 0) length += (way[s] - way[s - 1]).magnitude;
            }

            Way[a.Index] = way;
            Length[a.Index] = length;
        }

        /// <summary>Halfway to the middle of its neighbours, the ends held.</summary>
        static void Ease(Vector3[] p, Vector3[] old)
        {
            Array.Copy(p, old, p.Length);
            for (int s = 1; s < p.Length - 1; s++) p[s] = 0.5f * old[s] + 0.25f * (old[s - 1] + old[s + 1]);
        }

        static readonly Vector3[] waves = { new Vector3(1.1f, 0.7f, 0.9f), new Vector3(-0.8f, 1.6f, 0.5f), new Vector3(2.3f, -1.2f, 1.7f), new Vector3(1.4f, 2.9f, -2.1f) };
        static readonly Vector3[] sways = { new Vector3(0.060f, 0.022f, 0.05f), new Vector3(-0.045f, 0.020f, 0.05f), new Vector3(0.026f, 0.014f, -0.03f), new Vector3(-0.018f, 0.012f, 0.02f) };
        static readonly float[] starts = { 0.4f, 2.1f, 4.0f, 1.3f };

        /// <summary>The same gentle crookedness for everything that grows through the same place.</summary>
        public Vector3 Warp(Vector3 p)
        {
            Vector3 q = p;
            for (int k = 0; k < 4; k++) q += Mathf.Sin(Vector3.Dot(p, waves[k]) + starts[k]) * Space.Crook * sways[k];
            return q;
        }

        const float Cell = 0.14f;
        const int Buckets = 1 << 16;

        static int Bucket(int a, int b, int c) => (int)((unchecked((uint)a * 73856093u) ^ unchecked((uint)b * 19349663u) ^ unchecked((uint)c * 83492791u)) & (Buckets - 1));

        /// <summary>Limbs push each other aside until they lie side by side; they stay near home, bend smoothly, and their ends hold.</summary>
        /// <param name="one">By two limbs, <c>a * count + b</c>: the one goes on where the other ends, so neither makes room.</param>
        static void Pack(List<Vector3[]> limbs, List<float> thick, int rounds, float close, float stay, float upward, float ends, bool[] one = null)
        {
            int n = limbs.Count, all = n * Steps;
            if (n == 0) return;
            Vector3[] p = new Vector3[all], home = new Vector3[all], push = new Vector3[all];
            for (int i = 0; i < n; i++) Array.Copy(limbs[i], 0, p, i * Steps, Steps);
            Array.Copy(p, home, all);
            float widest = 0;
            foreach (float r in thick) widest = Mathf.Max(widest, r);
            float[] free = new float[Steps];
            for (int s = 1; s < Steps - 1; s++) free[s] = Mathf.Pow(Mathf.Min(1, Mathf.Sin(Mathf.PI * s / (Steps - 1f)) * ends), 0.8f);
            int[] first = new int[Buckets], next = new int[all];
            static int In(float v) => Mathf.FloorToInt(v / Cell);
            for (int round = 0; round < rounds; round++)
            {
                Array.Fill(first, -1);
                for (int i = 0; i < all; i++)
                {
                    int b = Bucket(In(p[i].x), In(p[i].y), In(p[i].z));
                    next[i] = first[b];
                    first[b] = i;
                }

                Parallel.For(0, n, o =>
                {
                    float mine = thick[o], reach = (mine + widest) * close;
                    for (int i = o * Steps; i < (o + 1) * Steps; i++)
                    {
                        Vector3 sum = Vector3.zero, at = p[i];
                        int count = 0;
                        int a0 = In(at.x - reach), a1 = In(at.x + reach), b0 = In(at.y - reach), b1 = In(at.y + reach), c0 = In(at.z - reach), c1 = In(at.z + reach);
                        for (int a = a0; a <= a1; a++)
                        for (int b = b0; b <= b1; b++)
                        for (int c = c0; c <= c1; c++)
                        {
                            for (int j = first[Bucket(a, b, c)]; j >= 0; j = next[j])
                            {
                                int q = j / Steps;
                                if (q == o || one != null && one[o * n + q] || In(p[j].x) != a || In(p[j].y) != b || In(p[j].z) != c) continue;
                                Vector3 d = at - p[j];
                                float e = d.magnitude, need = (mine + thick[q]) * close;
                                if (e >= need) continue;
                                sum += d * (Mathf.Min(3, (need - e) / Mathf.Max(1e-3f, e)) * thick[q] / (mine + thick[q]));
                                count++;
                            }
                        }

                        push[i] = count > 0 ? new Vector3(sum.x / count, sum.y / count * upward, sum.z / count) : Vector3.zero;
                    }
                });

                Parallel.For(0, n, o =>
                {
                    int at = o * Steps;
                    for (int s = 1; s < Steps - 1; s++) p[at + s] += (0.8f * push[at + s] + stay * (home[at + s] - p[at + s])) * free[s];
                    Vector3 before = p[at];
                    for (int s = 1; s < Steps - 1; s++)
                    {
                        Vector3 here = p[at + s];
                        p[at + s] = 0.5f * here + 0.25f * (before + p[at + s + 1]);
                        before = here;
                    }
                });
            }

            for (int i = 0; i < n; i++) Array.Copy(p, i * Steps, limbs[i], 0, Steps);
        }

        // ---- a picked thing

        /// <summary>
        /// The part of the tree that hangs on one thing, grown again round it like an hourglass: it is the trunk in the middle, what it
        /// needs its roots, what needs it its crown. Each stands over all that it needs here, what comes out of the earth in the ground;
        /// the wood carries the leaves of the picked thing and of what stands on it, no more. Some hundredths of a second: not on the main thread.
        /// </summary>
        /// <param name="things">Who belongs to it, the picked one (or those that have stopped) first.</param>
        /// <param name="away">How many links from it each is: below 0 what it needs, above 0 what needs it.</param>
        public ChainTreeLaw Around(IReadOnlyList<int> things, IReadOnlyList<int> away, IReadOnlyList<ChainNet.Link> among, int picked = 1) =>
            new ChainTreeLaw(this, things, away, among, picked);

        ChainTreeLaw(ChainTreeLaw whole, IReadOnlyList<int> things, IReadOnlyList<int> away, IReadOnlyList<ChainNet.Link> among, int picked)
        {
            net = whole.net;
            Moment = whole.Moment;
            Upright = whole.Upright;
            Space = whole.Space;
            Space.Wide = Upright ? 6.3f : 7.6f;
            Space.High = Space.Ground + 4.9f;
            Space.Crook *= 0.6f;
            Space.Largest = 0.62f;
            facts = whole.facts;
            level = whole.level;
            chain = whole.chain;
            top = whole.top;
            Own = whole.Own;
            int n = facts.Length, l = net.Links.Count;
            Load = new double[n];
            Grows = new bool[n];
            At = new Vector3[n];
            Foot = new Vector3[n];
            Broad = new float[n];
            Tall = new float[n];
            Knot = new float[n];
            Root = new bool[n];
            Thick = new float[l];
            Shows = new bool[l];
            Way = new Vector3[l][];
            Length = new float[l];
            Made = whole.Made;
            weight = new double[l];
            support = new int[n];
            graft = whole.graft;
            Array.Fill(support, -1);
            int[] row = new int[n];
            double sum = 0, largest = 1;
            for (int k = 0; k < things.Count; k++)
            {
                int i = things[k];
                if (Grows[i] || !whole.Grows[i]) continue;
                Grows[i] = true;
                all.Add(i);
                row[i] = away[k];
                sum += Own[i];
                largest = Math.Max(largest, Own[i]);
                Root[i] = whole.Root[i];
            }

            foreach (ChainNet.Link a in among)
            {
                if (a.Moment != Moment || a.from == a.to || !Grows[a.from] || !Grows[a.to] || links.Contains(a)) continue;
                links.Add(a);
                Shows[a.Index] = true;
            }

            // what stands in the ground only because one saw nothing beneath it comes up where one does
            foreach (int i in all) Root[i] &= facts[i].level < 1.3f || !links.Exists(a => a.to == i);
            picked = Mathf.Clamp(picked, 1, Math.Max(1, all.Count));
            Carry(row, sum);
            Leaf = Mathf.Min(Mathf.Sqrt((float)(0.085 * Space.Wide * (Space.High - Space.Ground) / Math.PI / Math.Max(1, sum))), 0.52f / Mathf.Sqrt((float)largest));
            Leaf = Mathf.Clamp(Leaf, 0.8f * whole.Leaf, 9 * whole.Leaf);
            double most = 1e-6;
            foreach (ChainNet.Link a in links) most = Math.Max(most, weight[a.Index]);
            // thick wood would hide what it carries; and limbs that carry little are wood too, not wire: they, not the twigs
            double held = 0;
            foreach (int i in all) held += row[i] >= 0 ? Own[i] : 0;
            Fibre = Mathf.Min(0.34f * Leaf, 0.105f / Mathf.Sqrt((float)most));
            limb = Mathf.Max(Fibre, Mathf.Lerp(0.045f, 0.07f, (float)held / 20) / Mathf.Sqrt((float)most));
            foreach (int i in all)
            {
                Size(i, 0.9f);
                Knot[i] = limb * Mathf.Sqrt((float)Math.Max(0.4, Load[i]));
            }

            Peak = Trunk = all.Count > 0 ? all[0] : -1;
            Pour(row, picked, whole);
            Sprays(row);
        }

        /// <summary>
        /// How much each limb carries: over the picked thing the leaves of who needs it, so far as they lean on it; under it all of that
        /// and its own, shared out by need.
        /// </summary>
        void Carry(int[] row, double sum)
        {
            for (int round = 0; round < all.Count; round++)
            {
                foreach (ChainNet.Link a in links)
                {
                    if (row[a.to] > 0 && row[a.from] >= 0) row[a.to] = Math.Max(row[a.to], row[a.from] + 1);
                    if (row[a.from] < 0 && row[a.to] <= 0) row[a.from] = Math.Min(row[a.from], row[a.to] - 1);
                }
            }

            double[] legs = new double[facts.Length];
            foreach (ChainNet.Link a in links) legs[a.to] += Math.Max(0.05, a.need);
            List<int> order = new List<int>(all);
            order.Sort((a, b) => row[a] != row[b] ? row[b].CompareTo(row[a]) : a.CompareTo(b));
            foreach (int i in order)
            {
                Load[i] += row[i] >= 0 ? Math.Max(Own[i], 0.01 * sum) : 0;
                foreach (ChainNet.Link a in links)
                {
                    if (a.to != i) continue;
                    weight[a.Index] = Load[i] * Math.Max(0.05, a.need) / legs[i];
                    Load[a.from] += weight[a.Index];
                }
            }
        }

        // ---- where they stand

        /// <summary>Which way wood runs: as from one place in the list to another, and so much up; <see cref="P"/> -1: straight up.</summary>
        readonly struct Bent
        {
            public readonly int P, Q;
            public readonly float Up;

            public Bent(int p, int q, float up) => (P, Q, Up) = (p, q, up);
        }

        /// <summary>
        /// Tries out where the things round a picked one stand, from side to side, and a little up or down in their row; or those over a
        /// trunk, which each limb leaves the lower the farther out it goes.
        /// </summary>
        sealed class Glass
        {
            const int Bits = 7;

            public int Count, Picked;
            public float[] Row, Broad, Tall, Lift, Name, Reach, Mass, Slack;
            /// <summary>How far to each side it should reach, and how far it must not: there the screen ends.</summary>
            public float Half, Edge = float.PositiveInfinity;
            public int[] A, B;
            public bool[] Under;

            /// <summary>How each limb leaves and how it comes in.</summary>
            public Bent[] Out, In;

            public bool Trunked;
            public int Peak = -1;
            public float Low, Air = 3.2f;
            public float[] Pull, Want;
            public float[] X, Y;

            /// <summary>How far the leaves of a thing stand beside its foot, and where they are: what carries something lets it pass.</summary>
            public float[] Aside, Leafy;

            /// <summary>What each limb counts there: the thick one is let pass first.</summary>
            public float[] Bulk;

            /// <summary>Round a picked thing it is tried out: to which side, and how much farther than that.</summary>
            public float[] Turn;

            float[] px, py, was, wasY, wasTurn, x0, x1, y0, y1;
            bool[] of, other, joined;
            int[] set, side;
            int some;

            /// <summary>What is wrong with it at the end.</summary>
            public float Wrong;

            public void Begin(System.Random dice)
            {
                X = new float[Count];
                Y = (float[])Row.Clone();
                Leafy = new float[Count];
                Turn = new float[Count];
                was = new float[Count];
                wasY = new float[Count];
                wasTurn = new float[Count];
                px = new float[A.Length * Bits];
                py = new float[A.Length * Bits];
                (x0, x1, y0, y1) = (new float[A.Length], new float[A.Length], new float[A.Length], new float[A.Length]);
                of = new bool[Count];
                other = new bool[Count];
                joined = new bool[Count * Count];
                for (int i = 0; i < A.Length && !Trunked; i++) joined[A[i] * Count + B[i]] = joined[B[i] * Count + A[i]] = true;
                set = new int[Count];
                side = new int[Count];
                for (int k = 0; k < Count; k++) X[k] = k < Picked ? Picked > 1 ? (k / (Picked - 1f) - 0.5f) * 0.95f * (Picked - 1) : 0 : (2 * (float)dice.NextDouble() - 1) * Reach[k];
                for (int k = 0; k < Count && !Trunked; k++) Turn[k] = dice.NextDouble() < 0.5 ? -1 : 1;
                for (int i = 0; i < A.Length; i++) Bend(i);
                Lean();
            }

            /// <summary>The leaves of what carries something stand on the side its limbs do not go to.</summary>
            void Lean()
            {
                if (!Trunked)
                {
                    for (int k = 0; k < Count; k++) Leafy[k] = X[k] + Aside[k] * Turn[k];
                    return;
                }

                for (int k = 0; k < Count; k++) Leafy[k] = 0;
                for (int i = 0; i < A.Length; i++) Leafy[A[i]] += Bulk[i] * (X[B[i]] - X[A[i]]);
                for (int k = 0; k < Count; k++) Leafy[k] = X[k] + (Aside[k] <= 0 ? 0 : Aside[k] * Mathf.Clamp(-6 * Leafy[k] + (X[k] < 0 ? -0.5f : 0.5f), -1, 1));
            }

            /// <summary>How high a limb leaves what it grows from.</summary>
            float Foot(int i) => Trunked && A[i] == 0 ? Mathf.Clamp(Y[B[i]] - 0.62f * Mathf.Max(0, Mathf.Abs(X[B[i]]) - 0.1f), Low, Y[0]) : Y[A[i]];

            /// <summary>Which way that is now.</summary>
            void Toward(in Bent b, out float x, out float y)
            {
                (x, y) = (0, 1);
                if (b.P < 0) return;
                float dx = X[b.Q] - X[b.P], dy = Y[b.Q] - (Trunked && b.P == 0 ? Mathf.Clamp(Y[b.Q] - 0.62f * Mathf.Max(0, Mathf.Abs(X[b.Q]) - 0.1f), Low, Y[0]) : Y[b.P]);
                float along = (b.Up > Rising ? 0.6f : 1) / (Mathf.Sqrt(dx * dx + dy * dy) + 1e-5f);
                x = along * dx;
                y = along * dy + b.Up;
                float size = 1 / Mathf.Sqrt(x * x + y * y + 1e-9f);
                x *= size;
                y *= size;
            }

            void Bend(int i)
            {
                int a = A[i], b = B[i];
                float ax = X[a], ay = Foot(i), x = X[b], y = Y[b], dx = x - ax, dy = y - ay, far = Mathf.Sqrt(dx * dx + dy * dy) + 1e-5f, bend = Mathf.Min(0.9f * far, 1.6f * Mathf.Max(0, dy) + 0.12f);
                Toward(Out[i], out float tx, out float ty);
                Toward(In[i], out float ix, out float iy);
                (x0[i], x1[i], y0[i], y1[i]) = (x, x, y, y);
                for (int s = 0; s < Bits; s++)
                {
                    float t = s / (Bits - 1f), q = 1 - t, h0 = (1 + 2 * t) * q * q, h1 = t * q * q * bend, h2 = t * t * (3 - 2 * t), h3 = -t * t * q * bend;
                    float sx = px[i * Bits + s] = h0 * ax + h1 * tx + h2 * x + h3 * ix, sy = py[i * Bits + s] = h0 * ay + h1 * ty + h2 * y + h3 * iy;
                    if (sx < x0[i]) x0[i] = sx;
                    if (sx > x1[i]) x1[i] = sx;
                    if (sy < y0[i]) y0[i] = sy;
                    if (sy > y1[i]) y1[i] = sy;
                }
            }

            float Alone(int k)
            {
                float side = Mathf.Abs(Leafy[k]), off = (Y[k] - Row[k]) / Slack[k];
                // what is large is missed most where it stood
                float same = Want != null && !float.IsNaN(Want[k]) ? (0.55f + 1.6f * Broad[k]) * Mathf.Min(2 + 4 * Broad[k], Mathf.Abs(X[k] - Want[k])) : 0;
                return (Trunked ? 0 : 0.5f * Mathf.Abs(Leafy[k] - X[k])) + (k == Peak ? 2.2f * side : 0) + 6 * Mathf.Max(0, side + Mathf.Max(Broad[k], Name[k]) - Half) + 30 * Mathf.Max(0, side + Broad[k] - Edge) + (Trunked ? 1 : 2) * Mathf.Max(0, side - Reach[k]) + 0.10f * off * off + same;
            }

            /// <summary>Two things, each with its name over it.</summary>
            float Two(int j, int k)
            {
                float dx = Mathf.Abs(Leafy[j] - Leafy[k]), cj = Y[j] + Lift[j], ck = Y[k] + Lift[k], dy = Mathf.Abs(cj - ck), bad = 0;
                float ex = dx / (Broad[j] + Broad[k] + 0.10f), ey = dy / (Tall[j] + Tall[k] + 0.10f), e = ex * ex + ey * ey;
                if (e < 1) bad += 1 + (9 + (Trunked ? 14 * Mathf.Min(Broad[j], Broad[k]) : 0)) * (1 - Mathf.Sqrt(e));
                float nj = cj + Tall[j] + 0.13f, nk = ck + Tall[k] + 0.13f;
                if (Mathf.Abs(nj - nk) < 0.2f) bad += Mathf.Max(0, Name[j] + Name[k] + 0.08f - dx) * 2.5f;
                if (Mathf.Abs(nj - ck) < Tall[k] + 0.09f) bad += 1.2f * Mathf.Max(0, Name[j] + 0.8f * Broad[k] - dx);
                if (Mathf.Abs(nk - cj) < Tall[j] + 0.09f) bad += 1.2f * Mathf.Max(0, Name[k] + 0.8f * Broad[j] - dx);
                // air between neighbours, but for what hangs on one of them: that is on its way out with it
                if (dy < 1.2f && !joined[j * Count + k]) bad += 0.45f * Mathf.Max(0, Air - dx) * (1 - dy / 1.4f);
                return bad;
            }

            float Limb(int i)
            {
                float dx = Mathf.Abs(X[A[i]] - X[B[i]]), dy = Y[B[i]] - Foot(i);
                // what is thick goes straight up from its knot
                float bad = ((Trunked && A[i] != 0 ? 0.16f + 0.9f * Bulk[i] * Bulk[i] : 0.05f) + Pull[i]) * dx + 1.2f * Mathf.Max(0, dx - (Trunked ? 1.6f : 1.9f) * dy);
                if (Trunked) return bad;
                // one straight over the other would be a pole; and wood goes outward: what turns back over the middle runs like a snake
                float near = X[Under[i] ? B[i] : A[i]], far = X[Under[i] ? A[i] : B[i]];
                return bad + 0.5f * Mathf.Max(0, 0.30f - dx) + (Under[i] ? 0.3f : 0.5f) * Mathf.Max(0, near < 0 ? far - near : near - far);
            }

            /// <summary>How far a limb runs through the leaves of a thing, or through the twigs under them.</summary>
            float Through(int i, int k)
            {
                float x = Leafy[k], at = X[k], foot = Y[k], end = foot + Lift[k] + (Lift[k] < 0 ? -Tall[k] : Tall[k]), broad = Broad[k] + 0.09f, low = Mathf.Min(foot, end) - 0.06f, high = Mathf.Max(foot, end) + 0.07f;
                bool own = A[i] == k;
                if (B[i] == k || own && k < Picked) return 0;
                if (own && !Trunked) return Aside[k] > 0 ? 0.8f * Past(i, k) : 0;
                float rise = 1 / (end - foot), bad = Trunked || own ? 0 : 1.6f * Touch(i, at, foot, 0.27f);
                if (Mathf.Max(x, at) + broad < x0[i] || Mathf.Min(x, at) - broad > x1[i] || high < y0[i] || low > y1[i]) return bad;
                // round a picked thing few limbs are long: between the places known of them too
                for (int h = own ? 4 : 0; h <= 2 * (Bits - 1); h += Trunked ? 2 : 1)
                {
                    int s = i * Bits + h / 2, next = s + (h & 1);
                    float px1 = 0.5f * (px[s] + px[next]), py1 = 0.5f * (py[s] + py[next]);
                    if (py1 < low || py1 > high) continue;
                    float up = (py1 - foot) * rise, e = Mathf.Abs(px1 - Mathf.Lerp(at, x, 1.5f * up)) / (broad * Mathf.Clamp(0.35f + 1.1f * up, 0.35f, 1));
                    if (e < 1) bad += (Trunked ? 1 : 0.65f) * (0.8f + 1.5f * (1 - e));
                }

                return own ? 0.3f * bad : bad;
            }

            /// <summary>How far a limb runs through the leaves and twigs of the very thing it grows from: seen at a few heights, for it is steep there.</summary>
            float Past(int i, int k)
            {
                float bad = 0;
                int s = i * Bits, end = s + Bits - 1;
                for (int h = 0; h < 5; h++)
                {
                    float up = 0.5f + 0.2f * h, y = Y[k] + up * Lift[k];
                    while (s < end - 1 && py[s + 1] < y) s++;
                    float t = Mathf.Clamp01((y - py[s]) / Mathf.Max(1e-4f, py[s + 1] - py[s])), x = Mathf.Lerp(px[s], px[s + 1], t);
                    float e = Mathf.Abs(x - Mathf.Lerp(X[k], Leafy[k], 1.2f * up)) / ((Broad[k] + 0.07f) * Mathf.Min(1, up));
                    if (e < 1) bad += 0.3f + 0.7f * (1 - e);
                }

                return bad;
            }

            /// <summary>How near a limb comes to a place, 1 where it runs right through it: it would seem to join there.</summary>
            float Touch(int i, float x, float y, float air)
            {
                if (x + air < x0[i] || x - air > x1[i] || y + air < y0[i] || y - air > y1[i]) return 0;
                float near = 1;
                for (int s = i * Bits + 1; s < (i + 1) * Bits; s++)
                {
                    // the nearest place on this piece of it
                    float vx = px[s] - px[s - 1], vy = py[s] - py[s - 1], wx = x - px[s - 1], wy = y - py[s - 1], u = Mathf.Clamp01((wx * vx + wy * vy) / (vx * vx + vy * vy + 1e-6f));
                    near = Mathf.Min(near, (wx - u * vx) * (wx - u * vx) + (wy - u * vy) * (wy - u * vy));
                }

                return near < air * air ? 1 - Mathf.Sqrt(near) / air : 0;
            }

            /// <summary>How far two limbs that meet in one thing lie on each other on their way there: one could not tell them apart.</summary>
            float Beside(int i, int j)
            {
                float bad = 0;
                for (int s = i * Bits + 2; s < (i + 1) * Bits - 2; s++) bad += Touch(j, px[s], py[s], 0.18f);
                return bad;
            }

            float Cross(int i, int j)
            {
                if (A[i] == A[j] || B[i] == B[j]) return Trunked ? 0 : 0.8f * Beside(i, j);
                if (x0[i] > x1[j] || x0[j] > x1[i] || y0[i] > y1[j] || y0[j] > y1[i]) return 0;
                int a = i * Bits, b = j * Bits;
                bool meet = A[i] == B[j] || B[i] == A[j];
                for (int s = 1; s < Bits; s++)
                {
                    float x = px[a + s - 1], y = py[a + s - 1], qx = px[a + s] - x, qy = py[a + s] - y, low = Mathf.Min(y, y + qy), high = Mathf.Max(y, y + qy);
                    for (int t = 1; t < Bits; t++)
                    {
                        float ry = py[b + t - 1], sy = py[b + t];
                        if (ry > high && sy > high || ry < low && sy < low || meet && (s == 1 && t == Bits - 1 || t == 1 && s == Bits - 1)) continue;
                        float rx = px[b + t - 1], sx = px[b + t];
                        if ((qx * (ry - y) - qy * (rx - x)) * (qx * (sy - y) - qy * (sx - x)) >= 0) continue;
                        float vx = sx - rx, vy = sy - ry;
                        if ((vx * (y - ry) - vy * (x - rx)) * (vx * (y + qy - ry) - vy * (x + qx - rx)) < 0) return Trunked ? 2.2f : 4;
                    }
                }

                return 0;
            }

            float Balance()
            {
                float lean = 0, sum = 1e-6f, left = 0, right = 0;
                for (int k = 0; k < Count; k++)
                {
                    lean += Mass[k] * X[k];
                    sum += Mass[k];
                    // a twig far out makes no tree broad
                    float counts = Trunked ? Mathf.Min(1, Broad[k] / 0.15f) : 1;
                    left = Mathf.Min(left, counts * (Leafy[k] - Broad[k]));
                    right = Mathf.Max(right, counts * (Leafy[k] + Broad[k]));
                }

                return 1.4f * Mathf.Abs(lean / sum) + 0.5f * Mathf.Abs(left + right);
            }


            /// <summary>All that is wrong with those that move.</summary>
            float Cost()
            {
                float bad = Balance();
                for (int m = 0; m < some; m++)
                {
                    int k = set[m];
                    bad += Alone(k);
                    for (int j = 0; j < Count; j++)
                    {
                        if (j < k || j > k && !of[j]) bad += Two(j, k);
                    }
                }

                for (int i = 0; i < A.Length; i++)
                {
                    if (!Moves(i))
                    {
                        for (int m = 0; m < some; m++) bad += Through(i, set[m]);
                        continue;
                    }

                    bad += Limb(i);
                    for (int k = 0; k < Count; k++) bad += Through(i, k);
                    for (int j = 0; j < A.Length; j++)
                    {
                        if (j < i || j > i && !Moves(j)) bad += Cross(i, j);
                    }
                }

                return bad;
            }

            bool Moves(int i) => of[A[i]] || of[B[i]] || Out[i].P >= 0 && (of[Out[i].P] || of[Out[i].Q]) || In[i].P >= 0 && (of[In[i].P] || of[In[i].Q]);

            /// <summary>Stands where it is told to; what is not known stays where it was thrown.</summary>
            public void Stand(Func<int, Vector2> at, float[] turn = null)
            {
                for (int k = Picked; k < Count; k++)
                {
                    Vector2 to = at(k);
                    if (!float.IsNaN(to.x)) (X[k], Y[k]) = (to.x, Mathf.Clamp(to.y, Row[k] - Slack[k], Row[k] + Slack[k]));
                }

                if (turn != null) Array.Copy(turn, Turn, Count);

                for (int i = 0; i < A.Length; i++) Bend(i);
                Lean();
            }

            /// <param name="hot">How much worse it may get at first.</param>
            /// <param name="reach">How far one goes at first; where it is little, all stands already and is only settled.</param>
            public void Cool(System.Random dice, int rounds, float hot = 2.5f, float reach = 1.6f)
            {
                bool settle = reach < 1;
                float Dice() => 2 * (float)dice.NextDouble() - 1;
                float[] broad = (float[])Broad.Clone();
                for (int round = 0; round < rounds; round++)
                {
                    float part = round / (float)rounds, heat = hot * Mathf.Pow(0.004f, part), stride = Mathf.Lerp(reach, 0.05f, Mathf.Sqrt(part)), grown = settle ? 1 : Mathf.Min(1, 0.3f + part);
                    for (int k = 0; k < Count; k++) Broad[k] = broad[k] * grown;
                    int one = Picked + dice.Next(Math.Max(1, Count - Picked)), two = -1;
                    if (one >= Count) break;
                    double what = dice.NextDouble();
                    if (what < 0.25)
                    {
                        two = Picked + dice.Next(Count - Picked);
                        if (two == one || Mathf.Abs(Row[one] - Row[two]) > 1.1f) continue;
                    }

                    bool turns = !Trunked && what > 0.42 && what < 0.6;
                    if (turns)
                    {
                        // one of those whose leaves may stand on either side
                        int from = dice.Next(Count), at = 0;
                        while (at < Count && Aside[(from + at) % Count] <= 0) at++;
                        turns = at < Count;
                        if (turns) one = (from + at) % Count;
                    }

                    Array.Clear(of, 0, Count);
                    of[one] = true;
                    // with it, now and then, what hangs on it alone
                    if (what > 0.6 || !Trunked && what < 0.15) Follow(of);
                    if (two >= 0)
                    {
                        Array.Clear(other, 0, Count);
                        other[two] = true;
                        if (!Trunked && what < 0.15) Follow(other);
                        for (int k = 0; k < Count; k++)
                        {
                            // what hangs on both stays where it is
                            bool both = of[k] && other[k] && k != one && k != two;
                            side[k] = both ? 0 : k == one || of[k] && k != two ? 1 : other[k] ? -1 : 0;
                        }

                        for (int k = 0; k < Count; k++) of[k] = side[k] != 0;
                    }

                    Gather();
                    Array.Copy(X, was, Count);
                    Array.Copy(Y, wasY, Count);
                    Array.Copy(Turn, wasTurn, Count);
                    float before = Cost();
                    if (two >= 0)
                    {
                        float across = X[two] - X[one];
                        for (int k = 0; k < Count; k++) X[k] += side[k] * across;
                    }
                    else if (what > 0.94)
                    {
                        for (int k = 0; k < Count; k++) (X[k], Turn[k]) = of[k] ? (-X[k], -Turn[k]) : (X[k], Turn[k]);
                    }
                    else if (turns) Turn[one] = what < 0.5 ? Mathf.Lerp(0.6f, 2.2f, (float)dice.NextDouble()) * (dice.NextDouble() < 0.5 ? -1 : 1) : Mathf.Clamp(Turn[one] + 0.4f * Dice(), -2.4f, 2.4f);
                    else
                    {
                        float dx = stride * Dice();
                        for (int k = 0; k < Count; k++) X[k] += of[k] ? dx : 0;
                        Y[one] = Mathf.Clamp(Y[one] + 0.6f * Slack[one] * Dice(), Row[one] - Slack[one], Row[one] + Slack[one]);
                    }

                    Bends();
                    float after = Cost();
                    if (after <= before || dice.NextDouble() < Math.Exp((before - after) / heat)) continue;
                    Array.Copy(was, X, Count);
                    Array.Copy(wasY, Y, Count);
                    Array.Copy(wasTurn, Turn, Count);
                    Bends();
                }

                Array.Copy(broad, Broad, Count);
                Array.Fill(of, true);
                Gather();
                Wrong = Cost();
            }

            /// <summary>And all that hangs on what moves already.</summary>
            void Follow(bool[] moves)
            {
                for (int i = 0; i < A.Length; i++)
                {
                    int near = Under[i] ? B[i] : A[i], far = Under[i] ? A[i] : B[i];
                    if (moves[near] && far >= Picked) moves[far] = true;
                }
            }

            void Gather()
            {
                some = 0;
                for (int k = 0; k < Count; k++)
                {
                    if (of[k]) set[some++] = k;
                }
            }

            void Bends()
            {
                for (int i = 0; i < A.Length; i++)
                {
                    if (Moves(i)) Bend(i);
                }

                Lean();
            }
        }

        /// <summary>In which order the later tries are made: the first two have found the most where there are many things.</summary>
        static readonly int[] Later = { 1, 5, 0, 2, 3, 4 };

        /// <summary>The best of some tries; and then of so many <paramref name="more"/> that begin where that one ended.</summary>
        static Glass Pour(Func<Glass> make, int rounds, int from = 0, int more = 0)
        {
            const int Tries = 6;
            Glass Best(int seed, Glass near)
            {
                Glass[] tries = new Glass[near == null ? Tries : more];
                Parallel.For(0, tries.Length, t =>
                {
                    System.Random dice = new System.Random(seed + from + (near == null ? t : Later[t]));
                    Glass one = tries[t] = make();
                    one.Begin(dice);
                    if (near == null)
                    {
                        one.Cool(dice, rounds);
                        return;
                    }

                    one.Stand(k => new Vector2(near.X[k], near.Y[k]), near.Turn);
                    one.Cool(dice, rounds, 0.8f, 0.6f);
                });
                Glass best = near ?? tries[0];
                foreach (Glass g in tries) best = g.Wrong < best.Wrong - 1e-4f ? g : best;
                return best;
            }

            Glass first = Best(400, null);
            return more > 0 ? Best(900, first) : first;
        }

        /// <summary>One that stands already, gone over once more; or a look round for something better near it.</summary>
        static Glass Settle(Glass glass, Func<int, Vector2> at, int count, int start, bool stands)
        {
            System.Random dice = new System.Random(400 + start);
            glass.Begin(dice);
            glass.Stand(at);
            if (stands) glass.Cool(dice, 60 * count, 0.05f, 0.12f);
            else glass.Cool(dice, 600 * count, 0.8f, 0.6f);
            return glass;
        }

        /// <summary>By the place of a link among those of a picked thing: how its limb leaves and how it comes in.</summary>
        Bent[] outOf, into;

        /// <summary>
        /// The hourglass: the picked thing in the middle, row over row above it what stands on it, row under row what it stands on, the
        /// farther from it the wider; what comes out of the earth in the ground.
        /// </summary>
        void Pour(int[] row, int picked, ChainTreeLaw whole)
        {
            int n = all.Count, up = 0, down = 0;
            if (n == 0) return;
            bool ground = false;
            for (int k = 0; k < n; k++)
            {
                int i = all[k];
                up = Math.Max(up, row[i]);
                if (Root[i]) ground |= k >= picked;
                else if (links.Exists(a => a.to == i)) down = Math.Max(down, -row[i]);
            }

            // what stands on nothing that is known stands on the ground itself
            bool[] bare = new bool[n];
            for (int k = 0; k < n; k++)
            {
                int i = all[k];
                bare[k] = !Root[i] && row[i] <= 0 && !links.Exists(a => a.to == i);
                ground |= bare[k] && k >= picked;
            }

            // as high as its steps of work, between the ground, the picked one and the highest, and well over all that it needs here
            bool deep = Root[all[0]] || bare[0], beneath = false;
            for (int k = picked; k < n; k++) beneath |= deep && Root[all[k]] && row[all[k]] > 0;
            float low = Space.Ground + (ground ? 0.62f : 0.25f), step = Mathf.Clamp((Space.High - low) / Math.Max(1, up + down + (deep ? 1 : 0)), 0.75f, 1.15f), middle = deep ? Space.Ground - (beneath ? 0.80f : 0.12f) : low + down * step;
            float mine = level[all[0]], most = mine + 1, roof = middle + (up + (deep ? 0.35f : 0)) * step;
            float[] y = new float[n], slack = new float[n];
            int[] of = new int[facts.Length];
            int buried = 0;
            foreach (int i in all) most = Mathf.Max(most, row[i] > 0 ? level[i] : 0);
            for (int k = 0; k < n; k++)
            {
                int i = all[k];
                of[i] = k;
                slack[k] = k < picked ? 0.02f : Root[i] ? 0.14f : bare[k] ? 0.05f : 0.18f * step;
                y[k] = k < picked ? middle : bare[k] ? Space.Ground - 0.10f : Root[i] ? Space.Ground - (deep && row[i] > 0 ? 0.10f : 0.30f) - 0.16f * (buried++ % 2) - (deep && row[i] < 0 ? 0.3f : 0)
                    : row[i] > 0 ? Mathf.Lerp(middle, roof, (level[i] - mine) / (most - mine))
                    : Mathf.Lerp(low, middle - 0.7f * step, (level[i] - 2) / Mathf.Max(1, mine - 2));
            }

            for (int round = 0; round < 2 * n; round++)
            {
                foreach (ChainNet.Link a in links)
                {
                    int f = of[a.from], t = of[a.to];
                    float lack = y[f] + step - y[t];
                    if (lack <= 0 || Root[a.from] && Root[a.to]) continue;
                    if (row[a.to] > 0) y[t] += lack;
                    else if (!Root[a.from] && !bare[f]) y[f] -= lack;
                }
            }

            // what does not fit between the ground and the picked one, or over it, is pressed together
            float least = low, highest = roof;
            for (int k = picked; k < n; k++)
            {
                if (Root[all[k]] || bare[k]) continue;
                least = Mathf.Min(least, y[k]);
                highest = Mathf.Max(highest, y[k]);
            }

            for (int k = picked; k < n; k++)
            {
                if (Root[all[k]] || bare[k]) continue;
                y[k] = middle + (y[k] - middle) * (y[k] < middle ? (middle - low) / Mathf.Max(0.01f, middle - least) : (roof - middle) / Mathf.Max(0.01f, highest - middle));
            }

            // wood goes on as it came in: over the picked one along the strongest limb into a thing, under it along the strongest out of it
            int count = links.Count;
            into = new Bent[count];
            outOf = new Bent[count];
            for (int k = 0; k < count; k++)
            {
                ChainNet.Link a = links[k];
                Bent way = new Bent(of[a.from], of[a.to], 0.75f);
                if (row[a.from] < 0) outOf[k] = way;
                else into[k] = way;
            }

            for (int k = 0; k < count; k++)
            {
                ChainNet.Link a = links[k];
                bool under = row[a.from] < 0;
                int joint = under ? a.to : a.from, main = -1;
                for (int j = 0; j < count && of[joint] >= picked; j++)
                {
                    if ((under ? links[j].from : links[j].to) == joint && (main < 0 || weight[links[j].Index] > weight[links[main].Index])) main = j;
                }

                Bent on = main < 0 ? new Bent(-1, 0, 0) : under ? outOf[main] : into[main];
                if (under) into[k] = on;
                else outOf[k] = on;
            }

            HashSet<ChainNet.Link> stair = new HashSet<ChainNet.Link>(whole.Stair);
            double heaviest = links.Count > 0 ? links.Max(a => Math.Max(0.4, weight[a.Index])) : 1;
            float[] letters = all.ConvertAll(i => 0.05f + 0.029f * facts[i].Brief.Length).ToArray();
            Glass New() => new Glass
            {
                Count = n, Picked = picked, Out = outOf, In = into, Half = Space.Wide / 2, Row = y, Slack = slack,
                Broad = all.ConvertAll(i => Broad[i]).ToArray(), Tall = all.ConvertAll(i => Tall[i]).ToArray(), Lift = all.ConvertAll(Over).ToArray(),
                Name = letters, Mass = all.ConvertAll(i => 0.25f + Broad[i]).ToArray(),
                Reach = Array.ConvertAll(y, v => Mathf.Min(Space.Wide / 2, 0.9f + 1.5f * Mathf.Abs(v - middle))),
                Aside = all.ConvertAll(i => !Root[i] && Broad[i] > 0.08f && row[i] != 0 && links.Exists(a => a.from == i) ? 0.62f * Broad[i] + 0.05f : 0).ToArray(),
                Bulk = links.ConvertAll(a => (float)Math.Sqrt(Math.Max(0.4, weight[a.Index]) / heaviest)).ToArray(),
                A = links.ConvertAll(a => of[a.from]).ToArray(), B = links.ConvertAll(a => of[a.to]).ToArray(), Under = links.ConvertAll(a => row[a.from] < 0).ToArray(),
                Pull = links.ConvertAll(a => stair.Contains(a) ? 0.8f : 0.15f * a.Gate).ToArray()
            };
            // where there are many one try costs more, and more tries bring less
            Glass best = Pour(New, 140 * n, 0, n > 11 ? 2 : 6);
            Wrong = best.Wrong;
            for (int k = 0; k < n; k++)
            {
                int i = all[k];
                float x = best.X[k];
                Foot[i] = new Vector3(x, best.Y[k], k < picked ? -0.15f : ((k * 0.618f + 0.3f) % 1 - 0.5f) * Mathf.Min(0.7f, 0.6f * Mathf.Abs(x)));
                At[i] = Foot[i] + new Vector3(best.Leafy[k] - x, Over(i), 0);
            }
        }

        /// <summary>How far over its foot the leaves of a thing stand here: the neck of its wood stays free, over a root as under a crown.</summary>
        float Over(int i) => Root[i] ? -0.9f * Tall[i] - 0.03f : 1.35f * Tall[i] + (links.Exists(a => a.from == i) ? 0.13f : 0.02f);

        /// <summary>The limbs of a picked thing: up out of one, over, and up into the other, side by side where they meet.</summary>
        void Sprays(int[] row)
        {
            Dictionary<int, Vector2> head = new Dictionary<int, Vector2>(), foot = new Dictionary<int, Vector2>();
            foreach (int i in all)
            {
                float neck = 1 - 0.68f * facts[i].gate;
                Seat(links.FindAll(a => a.from == i), a => Foot[a.to].x, 1.05f * Knot[i] * neck, head);
                Seat(links.FindAll(a => a.to == i), a => Foot[a.from].x, 1.05f * Knot[i] * neck, foot);
            }

            List<Vector3[]> grown = new List<Vector3[]>();
            List<float> thick = new List<float>();
            Vector3 Toward(in Bent b) => b.P < 0 ? up : Into(Foot[all[b.P]], Foot[all[b.Q]], b.Up);
            for (int k = 0; k < links.Count; k++)
            {
                ChainNet.Link a = links[k];
                Thick[a.Index] = limb * Mathf.Sqrt((float)Math.Max(0.4, weight[a.Index]));
                Vector3 from = Foot[a.from] + new Vector3(head[a.Index].x, 0, head[a.Index].y), to = Foot[a.to] + new Vector3(foot[a.Index].x, 0, foot[a.Index].y);
                Vector3[] p = new Vector3[Steps];
                Reach(from, Toward(outOf[k]), to, Toward(into[k]), p, 0, Steps);
                grown.Add(p);
                thick.Add(Thick[a.Index]);
            }

            bool[] one = new bool[links.Count * links.Count];
            for (int k = 0; k < one.Length; k++)
            {
                ChainNet.Link a = links[k / links.Count], b = links[k % links.Count];
                one[k] = a.from == b.to || a.to == b.from;
            }

            Pack(grown, thick, 40, 0.95f, 0.05f, 0.35f, 2.4f, one);
            for (int k = 0; k < links.Count; k++) Lay(links[k], grown[k]);
            foreach (int i in all)
            {
                At[i] = Warp(At[i]);
                Foot[i] = Warp(Foot[i]);
            }
        }
    }
}
