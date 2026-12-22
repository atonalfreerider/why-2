using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What stops, how many months ago, and how much of everything still runs.</summary>
    public static partial class ChainState
    {
        /// <summary>How bright a body is while something has stopped: what it reaches, and what it does not reach.</summary>
        const float Hurt = 0.70f, Unhurt = 0.10f;

        /// <summary>The shock that runs, or null, and the month it has reached.</summary>
        public static ChainShock Shock { get; private set; }

        public static float Month { get; set; }

        /// <summary>The month runs on by itself.</summary>
        public static bool Running { get; set; }

        /// <summary>Months that pass in a second while it runs.</summary>
        public const float Pace = 1.5f;

        public static event Action ShockChanged;

        static ChainShock shock;

        static void ResetStop()
        {
            Shock = null;
            ShockChanged = null;
            Month = 0;
            Running = false;
            shock = Net != null ? new ChainShock(Net) : null;
        }

        /// <summary>What if these stop? Runs the shock from month 0.</summary>
        public static void Stop(string title, IEnumerable<ChainNet.Node> nodes, float lasts = ChainShock.Months, float part = 1)
        {
            shock.Run(title, nodes, lasts, part);
            Shock = shock;
            Month = 0;
            Running = true;
            if (Picked == null || !shock.Stopped.Contains(Picked))
            {
                Dark();
                Spread(Hardest(shock.Stopped));
            }

            ShockChanged?.Invoke();
        }

        public static void Stop(ChainNet.Node node) => Stop(node.name, new[] { node });

        /// <summary>All that is made in one land stops.</summary>
        public static void Stop(int zone, string name)
        {
            List<ChainNet.Node> of = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in Net.Nodes)
            {
                if (n.Here && n.Zone == zone && n.kind != "state" && n.kind != "person" && n.kind != "class") of.Add(n);
            }

            Stop(name, of);
        }

        public static void EndShock()
        {
            if (Shock == null) return;
            Shock = null;
            Running = false;
            Month = 0;
            if (Main != Picked)
            {
                ChainNet.Node picked = Picked;
                int land = Land;
                Dark();
                Picked = null;
                Land = -1;
                if (picked != null) Pick(picked);
                else if (land >= 0) PickLand(land);
            }

            ShockChanged?.Invoke();
        }

        /// <summary>How much of its work a node still does (1 without a shock), and of its income.</summary>
        public static float Made(int node) => Shock?.Made(node, Month) ?? 1;

        public static float Paid(int node) => Shock?.Paid(node, Month) ?? 1;

        /// <summary>The smaller of the two: how much of it still runs.</summary>
        public static float Left(int node) => Mathf.Min(Made(node), Paid(node));

        /// <summary>How bright a body is while something has stopped; <paramref name="lit"/>: how much it belongs to the lit chain.</summary>
        static float Struck(int node, float lit)
        {
            float left = Left(node), want = lit > 0 ? lit : Shock.Least(node) < 0.93f ? Hurt : Unhurt;
            return left < 0.985f ? want * (0.04f + 0.96f * Mathf.Pow(left, 2.5f)) : want;
        }

        static void TickStop(float dt)
        {
            if (Shock == null || !Running) return;
            Month += Pace * dt;
            if (Month < ChainShock.Months) return;
            Month = ChainShock.Months;
            Running = false;
        }
    }
}
