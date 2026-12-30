using System;

namespace Why.CauseGraph
{
    /// <summary>The names and equations at the bodies. (Order S42.)</summary>
    public sealed class CgNames : ICgPart
    {
        /// <summary>The names of the clock that stay while the graph rises out of it; at the stair only the first, the others would lie under its stones.</summary>
        static readonly string[] kept = { "Big Bang", "Life begins", "The present" };

        static readonly object owner = new object();
        static readonly Func<LabelSpec, bool> silent = s => s.Owner != owner && !(s.Owner is ICgOwnNames)
            && !(CgState.Blend < 0.25f && Array.IndexOf(kept, s.Text) >= 0 || CgState.Blend < 0.75f && s.Text == kept[0]);

        public void Build(CgLayer graph) { }

        public void Tick(CgLayer graph, CameraRig rig, float seconds, bool on) => Silence(graph, on && CgState.Blend > 0.05f);

        /// <summary>The clock's own names are silent under the graph. Said again every frame, for others silence for themselves; given back only if it is still ours.</summary>
        static void Silence(CgLayer graph, bool quiet)
        {
            if (quiet == (LabelSystem.Silenced == silent)) return;
            if (quiet) LabelSystem.Silenced = silent;
            else LabelSystem.Silenced = null;
            graph.Root.Labels.MarkDirty();
        }

        public void Drop()
        {
            if (LabelSystem.Silenced == silent) LabelSystem.Silenced = null;
        }
    }
}
