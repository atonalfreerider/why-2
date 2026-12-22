using System.Collections.Generic;
using UnityEngine;
using Why.Director;

namespace Why.Domination
{
    /// <summary>
    /// How strongly a stratum beneath the people (livestock and crops, mineral extraction) is shown: it is a subject of the
    /// footprint view, and wherever the director points at something in it; elsewhere it leaves the picture to the people.
    /// Eases smoothly and hides the stratum's labels while faint, and the one the tour's arrow names itself.
    /// </summary>
    public sealed class StrataEmphasis
    {
        const float LabelsBelow = 0.35f;
        const float Speed = 1.6f;

        readonly IdRange ids;
        readonly List<LabelSpec> labels = new List<LabelSpec>();
        float current = -1;
        string arrowAt;
        bool labelled;

        public StrataEmphasis(IdRange ids) => this.ids = ids;

        public float Current => current;

        public void Add(LabelSpec label)
        {
            if (label == null) return;
            label.Hidden = true;
            labels.Add(label);
        }

        /// <summary>Main thread, every frame.</summary>
        public void Tick(float dt)
        {
            GraphRoot root = GraphRoot.Instance;
            bool subject = root != null && root.CurrentPreset != null && root.CurrentPreset.Id == FootprintLayer.View;
            float target = subject || Highlighter.IsHighlighted(ids) ? 1f : 0f;

            current = current < 0 ? target : Mathf.MoveTowards(current, target, dt * Speed);
            bool shown = current >= LabelsBelow;
            string pointed = shown ? DirectorMode.Current?.AttentionTarget?.Key : null;
            if (shown == labelled && pointed == arrowAt) return;
            labelled = shown;
            arrowAt = pointed;
            foreach (LabelSpec l in labels) l.Hidden = !shown || pointed != null && l.AnchorKey == pointed;
            root?.Labels.MarkDirty();
        }
    }
}
