using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What the names of the Why mode say and how much each of them matters. Any part of the mode may ask; the names' own layer
    /// finds them their places (<see cref="ChainNamesLayer"/>). Main thread.
    /// </summary>
    public static class ChainNames
    {
        /// <summary>From here on a name is always there, whatever is lit, and before all others.</summary>
        public const float Always = 10000;

        internal static string[] Lines { get; private set; } = Array.Empty<string>();

        internal static float[] Ranks { get; private set; } = Array.Empty<float>();

        internal static int Version { get; private set; }

        internal static void Reset(int nodes)
        {
            Lines = new string[nodes];
            Ranks = new float[nodes];
            Array.Fill(Ranks, float.NaN);
            Version++;
        }

        /// <summary>A second, smaller line under a name ("held by Taiwan"); null takes it away.</summary>
        public static void Under(int node, string line)
        {
            if (Lines[node] == line) return;
            Lines[node] = line;
            Version++;
        }

        /// <summary>How much a name matters: 0 for never, <see cref="Always"/> and above for always, NaN as the form weighs it.</summary>
        public static void Rank(int node, float rank)
        {
            if (Ranks[node].Equals(rank)) return;
            Ranks[node] = rank;
            Version++;
        }

        /// <summary>Takes back all that was asked.</summary>
        public static void Clear()
        {
            Array.Clear(Lines, 0, Lines.Length);
            Array.Fill(Ranks, float.NaN);
            Version++;
        }
    }

    /// <summary>The names on the mountain: at the first glance the few that tell the story, more on the way in; with a pick, or when something stops, those that are lit.</summary>
    public sealed class ChainNamesLayer : GraphLayer
    {
        public override int Order => 80;

        /// <summary>Names at the first glance, and how many more each time the camera comes twice as near.</summary>
        const int Far = 9, FarUpright = 6, More = 14;

        ChainNet net;
        LabelSpec[] names;
        readonly List<LabelSpec> specs = new List<LabelSpec>();
        int[] order;
        int laid = -1, asked = -1;
        float shown;
        bool full, stopped;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            net = ChainState.Net;
            if (net == null) return;
            ChainNames.Reset(net.Nodes.Count);
            names = new LabelSpec[net.Nodes.Count];
            order = new int[net.Nodes.Count];
            for (int i = 0; i < names.Length; i++)
            {
                order[i] = i;
                names[i] = new LabelSpec
                {
                    Text = net.Nodes[i].Brief, Fixed = true, Hidden = true, OnTop = true, SizePx = 14, Align = TextAlignmentOptions.Center,
                    Color = Color.Lerp(GraphStyle.Text, net.Nodes[i].Tint, 0.18f), Candidates = false
                };
                specs.Add(names[i]);
            }

            ctx.Labels.Replace(this, specs);
        }

        float Weight(int i) => !net.Nodes[i].Here ? -1 : float.IsNaN(ChainNames.Ranks[i]) ? ChainForm.Now.Weight(net.Nodes[i]) : ChainNames.Ranks[i];

        /// <summary>What a name says: the short form at a glance, the whole one when its chain is lit, and what someone wrote under it.</summary>
        string Say(int i)
        {
            string line = ChainNames.Lines[i], name = full ? net.Nodes[i].Said : net.Nodes[i].Brief;
            return string.IsNullOrEmpty(line) ? name : $"{name}\n<size=85%><alpha=#B0>{line}";
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (names == null || ChainForm.Now == null || ChainGpu.Now == null) return;
            bool changed = false;
            if (ChainRoot.Shown <= 0.002f)
            {
                if (shown <= 0) return;
                shown = 0;
                foreach (LabelSpec l in names) l.Hidden = true;
                ctx.Labels.MarkDirty();
                return;
            }

            bool lit = ChainState.Main != null || ChainState.Land >= 0, stops = ChainState.Shock != null;
            if (laid != ChainRoot.Version || asked != ChainNames.Version || full != lit || stopped != stops)
            {
                laid = ChainRoot.Version;
                asked = ChainNames.Version;
                full = lit;
                stopped = stops;
                Array.Sort(order, (a, b) => Weight(b).CompareTo(Weight(a)));
                for (int i = 0; i < names.Length; i++) ctx.Labels.SetText(names[i], Say(i));
                changed = true;
            }

            changed |= Mathf.Abs(ChainRoot.Shown - shown) > 1e-4f;
            shown = ChainRoot.Shown;
            bool settled = shown > 0.85f && ChainState.Settled01 > 0.6f;
            int most = (ChainRoot.Upright ? FarUpright : Far) + Mathf.RoundToInt(More * Mathf.Max(0, Mathf.Log(ChainRoot.Far / ChainRoot.Distance, 2)));
            for (int r = 0; r < order.Length; r++)
            {
                int i = order[r];
                float weight = Weight(i);
                bool show = settled && weight > 0 && (weight >= ChainNames.Always || (lit ? Belongs(i) : r < most));
                LabelSpec l = names[i];
                if (l.Hidden == show)
                {
                    l.Hidden = !show;
                    changed = true;
                }

                if (!show) continue;
                l.Priority = 100f - 60f * r / order.Length + (net.Nodes[i] == ChainState.Main ? 60 : 0);
                Vector3 at = ChainRoot.ToWorld(ChainGpu.Now.At[i] + new Vector3(0, ChainGpu.Now.Reach[i], 0));
                l.PixelOffset = new Vector2(0, 12);
                if ((at - l.Data).sqrMagnitude < 1e-10f) continue;
                l.Data = at;
                changed = true;
            }

            if (changed) ctx.Labels.MarkDirty();
        }

        /// <summary>Its light has come on as a part of the picked thing's chain, or of what has stopped.</summary>
        static bool Belongs(int i) => Mathf.Max(ChainState.Cause[i], ChainState.Effect[i]) > 0 && (ChainState.Glow[i] > 0.4f || ChainState.Shock != null);
    }
}
