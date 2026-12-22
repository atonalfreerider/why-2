using UnityEngine;

namespace Why.Life
{
    /// <summary>
    /// Where a strand of life ends it ends in an ember: life turned back into matter, so it goes from green to red. The strands that
    /// a mass extinction cut end side by side, and their embers go up together, those of the last great one each time the asteroid
    /// strikes (<see cref="Matter.ImpactorLayer"/>); a branch that died out by itself leaves its few.
    /// The ends come from the tree (<see cref="LifeLayer.Ends"/>); the points are moved by the shader.
    /// </summary>
    public sealed class EmbersLayer : GraphLayer
    {
        /// <summary>Embers for each end: of a branch that is gone for good, and of a strand the extinction only thinned.</summary>
        const int LostEmbers = 16, ThinnedEmbers = 7;

        /// <summary>The share of the embers that rise as one wave; the rest are always in the air.</summary>
        const float Together = 0.6f;

        /// <summary>The embers of a great dying drift on in time (arc) into the room it left, which the survivors then fan out into:
        /// further, by its root, the longer life took to recover. Those of a branch that ended by itself hardly do.</summary>
        const float Drift = 0.04f, DriftAlone = 0.0008f;

        static readonly Color32 Glow = MoteMaterials.Tint(1f, 0.33f, 0.07f), Ember = MoteMaterials.Tint(1f, 0.24f, 0.045f, 0.95f),
            Ash = MoteMaterials.Tint(0.42f, 0.02f, 0.008f, 0f);

        public override int Order => 32; // after the tree and what stands on it

        static readonly int BurstId = Shader.PropertyToID("_Burst");

        MoteMeshBuilder points;
        Material material;
        MeshRenderer embers;
        float apart = 1, rise, toRise = 0.4f, alpha = -1;
        ViewWatch watch;

        public override void Prepare(GraphContext ctx)
        {
            LifeLayer life = ctx.Shared<LifeLayer>("life.layer");
            if (life == null || life.Ends.Count == 0) return;
            points = new MoteMeshBuilder(life.Ends.Count * 12);
            System.Random rnd = new System.Random(66);
            foreach (LifeLayer.End end in life.Ends)
            {
                Vector3 at = new Vector3(end.U, GraphStyle.LifeY + 0.002f, end.Rho);
                // the embers of an extinction glow when the tour points at it
                float id = end.Extinction >= 0 ? LifeLayer.DipIdBase + end.Extinction : end.Id;
                // where the asteroid struck its embers go up as it strikes, from our own line outward
                bool struck = end.Extinction >= 0 && life.Extinctions[end.Extinction].Id == "end_cretaceous_extinction";
                float rate = 1f / Matter.ImpactorLayer.TravelSeconds, wave = 1 - (struck ? Matter.ImpactorLayer.StrikeSeconds * rate : 0.1f + end.Extinction * 0.23f);
                float after = 0.06f * end.Rho / Mathf.Max(life.EdgeRho(end.U + 2 * MassExtinctions.Cliff), 1e-3f);
                points.Grain(at, Vector3.zero, end.Lost ? 4.2f : 2.4f, 0.006f, Glow, Ember, end.Lost ? 1.5f : 1.1f, Next(rnd), Next(rnd, 0.3f, 0.6f), id);
                float drift = end.Extinction >= 0 ? Drift * Mathf.Sqrt(life.Extinctions[end.Extinction].Span) : DriftAlone;
                int embers = Mathf.Max(2, Mathf.RoundToInt((end.Lost ? LostEmbers : ThinnedEmbers) * MoteMeshBuilder.Share));
                for (int i = 0; i < embers; i++)
                {
                    bool together = i < embers * Together;
                    // on in time, outward and up: away from us, as all that splits off
                    float far = Next(rnd, 0.25f, 1f), on = Next(rnd);
                    Vector3 hop = new Vector3(-drift * far * (0.22f + 0.78f * on), (end.Lost ? 0.4f : 0.2f) * far,
                        (end.Lost ? 0.42f : 0.21f) * far * Next(rnd, 0.6f, 1.2f));
                    points.Grain(at, hop, Next(rnd, 1.0f, 2.1f), 0.004f, Ember, Ash, Next(rnd, 0.9f, 1.7f),
                        Mathf.Repeat(together ? wave - after - Next(rnd, 0f, 0.05f) : Next(rnd), 1f), rate, id);
                }
            }
        }

        static float Next(System.Random rnd, float from = 0, float to = 1) => Mathf.Lerp(from, to, (float)rnd.NextDouble());

        public override void Upload(GraphContext ctx)
        {
            if (points == null) return;
            material = MoteMaterials.Motes(GraphMaterials.QueueLife + 3);
            if (material == null) return;
            material.SetFloat("_HandoffFade", 1);
            embers = AddMesh("Embers", points.ToMesh("Embers"), material);
            points = null;
        }

        /// <summary>The embers rise as far as the ends lie apart in the view.</summary>
        public override void OnFocus(ViewPreset preset)
        {
            if (preset == null) return;
            apart = preset.RhoScale;
            toRise = 0.40f * apart;
        }

        /// <summary>They come in as the ends move apart on screen: seen from afar an extinction is only a cut in the green.</summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (material == null || rig == null) return;
            if (watch.Again() is ViewPreset view) OnFocus(view);
            float dt = GraphTime.Delta, toAlpha = Mathf.InverseLerp(0.06f, 0.18f, apart / Mathf.Max(rig.Pose.Distance, 1e-3f));
            if (rise != toRise)
            {
                rise = Mathf.MoveTowards(rise, toRise, dt);
                material.SetVector(BurstId, new Vector4(0.75f, rise, 0, 0));
            }

            if (alpha == toAlpha) return;
            alpha = alpha < 0 ? toAlpha : Mathf.MoveTowards(alpha, toAlpha, dt);
            embers.enabled = alpha > 0;
            GraphMaterials.SetAlpha(material, alpha);
        }
    }
}
