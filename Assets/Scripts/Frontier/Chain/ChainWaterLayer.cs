using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What is paid, falling from pool to pool, and what is made for it, climbing beside it.</summary>
    public sealed class ChainWaterLayer : GraphLayer
    {
        public override int Order => 70;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            ChainNet net = ChainState.Net;
            if (net == null || ChainMountain.Law == null) return;
            transform.SetParent(ChainRoot.Transform, false);
            ChainFlows f = new ChainFlows();
            foreach (ChainNet.Link l in net.Links)
            {
                float width = Mathf.Max(0.005f, ChainMountain.Law.RadiusOf(l.Size));
                int n = Mathf.Clamp(Mathf.RoundToInt(20 + 60000 * width * width), 12, 1400);
                f.Stream(l.Index, false, n, width, 6, 1.0f, 0.002f, l.To.Tint, 0.5f);
                f.Stream(l.Index, true, 4, 0.002f, 9, 1.6f, 0.006f, l.From.Tint, 1.6f);
            }

            AddMesh("Falls", f.ToMesh("ChainFalls"), ChainFlows.Material("ChainFalls"));
        }
    }
}
