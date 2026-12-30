using System;
using System.Collections.Generic;

namespace Why.CauseGraph
{
    /// <summary>The frame: the switch between clock and graph, the groups, the years, the card. (Order S41.)</summary>
    public sealed partial class CgScreen : ICgPart
    {
        /// <summary>
        /// Who fills the card of a kind of body: <c>CgScreen.Fill[CgKind.Good] = (node, page) =&gt; ...</c>, set in a part's Build. A kind with no entry
        /// is filled by the frame itself. Emptied when the scene goes.
        /// </summary>
        public static readonly Dictionary<CgKind, Action<CgNode, CgPage>> Fill = new Dictionary<CgKind, Action<CgNode, CgPage>>();

        /// <summary>The same for one body alone; it comes before the entry of its kind.</summary>
        static readonly Dictionary<string, Action<CgNode, CgPage>> own = new Dictionary<string, Action<CgNode, CgPage>>();

        public static void Say(CgNode node, Action<CgNode, CgPage> build) => own[node.id] = build;

        static Action<CgNode, CgPage> Filler(CgNode n) =>
            own.TryGetValue(n.id, out Action<CgNode, CgPage> f) || Fill.TryGetValue(n.Kind, out f) ? f : null;

        public void Build(CgLayer graph) { }
        public void Tick(CgLayer graph, CameraRig rig, float seconds, bool on) { }

        public void Drop()
        {
            Fill.Clear();
            own.Clear();
        }
    }
}
