using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What happens when something stops: the shock runs up the chain (what needs it cannot be made) and down it (who sold to
    /// those is not paid), month by month. Of one kind of thing the gaps add up; between kinds the scarcest decides how much can
    /// still be made, the rule Liebig found in a field of wheat. A buyer lives on its stock first; then it feels the gap, times
    /// how much it needs the thing; and others step in, half of the gap within the link's months. What nobody measured (need,
    /// months) is judged, so every result carries "≈". Tools/frontier/build_chain.py follows the same rule (Shock).
    /// </summary>
    public sealed class ChainShock
    {
        /// <summary>How far a shock is followed, and in what steps, months.</summary>
        public const int Months = 36;

        const int PerMonth = 2, Steps = Months * PerMonth + 1;

        /// <summary>A gap below this is lived with.</summary>
        const float Feels = 0.03f;

        readonly ChainNet net;
        readonly float[] make, pay, stock, since, short_;
        readonly ChainNet.Link[] first;

        /// <summary>What stopped, and how much of it (1: all).</summary>
        public readonly List<ChainNet.Node> Stopped = new List<ChainNet.Node>();

        public string Title { get; private set; }

        /// <summary>The month a node first loses a tenth of its work (NaN: never).</summary>
        public float[] Hit { get; }

        /// <summary>The input that holds a node back the most, at its worst (null: none).</summary>
        public ChainNet.Link[] Because { get; }

        /// <summary>The least of its work a node keeps, and the least of its income.</summary>
        public float[] LeastMade { get; }

        public float[] LeastPaid { get; }

        public ChainShock(ChainNet net)
        {
            this.net = net;
            int n = net.Nodes.Count;
            make = new float[n * Steps];
            pay = new float[n * Steps];
            stock = new float[net.Links.Count];
            since = new float[net.Links.Count];
            short_ = new float[net.Groups];
            first = new ChainNet.Link[net.Groups];
            Hit = new float[n];
            Because = new ChainNet.Link[n];
            LeastMade = new float[n];
            LeastPaid = new float[n];
        }

        /// <summary>Follows what happens when these stop at month 0, for as long as <paramref name="lasts"/> months, by <paramref name="part"/>.</summary>
        public void Run(string title, IEnumerable<ChainNet.Node> stopped, float lasts = Months, float part = 1)
        {
            Title = title;
            Stopped.Clear();
            Stopped.AddRange(stopped);
            int n = net.Nodes.Count;
            for (int i = 0; i < n; i++)
            {
                Hit[i] = float.NaN;
                Because[i] = null;
                LeastMade[i] = LeastPaid[i] = 1;
                make[i] = pay[i] = 1;
            }

            for (int l = 0; l < stock.Length; l++)
            {
                stock[l] = Mathf.Max(0, net.Links[l].stock);
                since[l] = float.NaN;
            }

            const float dt = 1f / PerMonth;
            for (int s = 0; s < Steps; s++)
            {
                float t = s * dt;
                int now = s * n, before = Mathf.Max(0, s - 1) * n;
                for (int i = 0; i < n; i++)
                {
                    float can = 1;
                    ChainNet.Link worst = null;
                    List<ChainNet.Link> needs = net.Nodes[i].Needs;
                    foreach (ChainNet.Link l in needs)
                    {
                        short_[l.group] = 0;
                        first[l.group] = null;
                    }

                    foreach (ChainNet.Link l in needs)
                    {
                        float gap = 1 - make[before + l.from];
                        if (gap < Feels) continue;
                        if (float.IsNaN(since[l.Index])) since[l.Index] = t;
                        if (stock[l.Index] > 0)
                        {
                            stock[l.Index] -= gap * dt;
                            continue;
                        }

                        float missing = l.need * gap * Mathf.Pow(0.5f, (t - since[l.Index]) / Mathf.Max(0.5f, l.months));
                        short_[l.group] += missing;
                        if (first[l.group] == null || missing > 0.5f * short_[l.group]) first[l.group] = l;
                        if (1 - short_[l.group] >= can) continue;
                        can = Mathf.Max(0, 1 - short_[l.group]);
                        worst = first[l.group];
                    }

                    if (t <= lasts && Stopped.Contains(net.Nodes[i])) can = Mathf.Min(can, 1 - part);
                    // work cannot come back faster than people and machines can be put to it again: a tenth a month
                    float was = make[before + i];
                    make[now + i] = s == 0 ? can : can < was ? Mathf.Max(can, was - 0.5f) : Mathf.Min(can, was + 0.1f * dt);
                    if (float.IsNaN(Hit[i]) && make[now + i] < 0.9f) Hit[i] = t;
                    if (make[now + i] >= LeastMade[i]) continue;
                    LeastMade[i] = make[now + i];
                    Because[i] = worst;
                }

                for (int i = 0; i < n; i++)
                {
                    // what it earns: as much as it can still make, and as much as those who buy it can still use
                    float lost = 0, known = 0;
                    foreach (ChainNet.Link l in net.Nodes[i].Feeds)
                    {
                        float of = l.ofSeller > 0 ? l.ofSeller : 0;
                        known += of;
                        lost += of * (1 - make[now + l.to]);
                    }

                    if (known > 1) lost /= known;
                    pay[now + i] = Mathf.Min(make[now + i], 1 - lost);
                    LeastPaid[i] = Mathf.Min(LeastPaid[i], pay[now + i]);
                }
            }
        }

        /// <summary>The least that is left of it in any month: of what it can make and of what it is paid.</summary>
        public float Least(int node) => Mathf.Min(LeastMade[node], LeastPaid[node]);

        static float At(float[] of, int n, int node, float month)
        {
            float s = Mathf.Clamp(month, 0, Months) * PerMonth;
            int a = Mathf.Min((int)s, Steps - 1), b = Mathf.Min(a + 1, Steps - 1);
            return Mathf.Lerp(of[a * n + node], of[b * n + node], s - a);
        }

        /// <summary>How much of its work a node can still do in a month after the shock, 0 to 1.</summary>
        public float Made(int node, float month) => At(make, net.Nodes.Count, node, month);

        /// <summary>How much of its income still comes, 0 to 1.</summary>
        public float Paid(int node, float month) => At(pay, net.Nodes.Count, node, month);

        /// <summary>What everyone together no longer makes in a month, billions of dollars a year (industries counted once).</summary>
        public double Lost(float month)
        {
            double sum = 0;
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && n.Inside < 0) sum += n.usd * (1 - Made(n.Index, month));
            }

            return sum;
        }
    }
}
