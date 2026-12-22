using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// The matter itself, as grains on their way from the Big Bang to now: each keeps to its own shell of matter, so it rides
    /// outward as space opens and drops inward when the cloud, the Sun and the Earth fall together, exactly as the scale's waves
    /// do (<see cref="ExpansionGridLayer.Shells"/>). The farthest gather into threads as they go, as the great web did.
    /// Two sets: the whole history, and the birth of the solar system seen from close by.
    /// </summary>
    public sealed class MatterDustLayer : GraphLayer
    {
        public override int Order => 9;
        public override IEnumerable<string> RequiredTexts => new[] { MatterLayer.DataPath };

        /// <summary>World units between two grains of a shell on the unrolled clock, and in the close set.</summary>
        const float Gap = 0.42f, CloseGap = 0.34f;

        /// <summary>The close set's stretch of time (years ago) and its views.</summary>
        const double CloseFrom = 4.78e9, CloseTo = 3.45e9;

        static readonly string[] CloseViews = { "stars", "earth" };

        /// <summary>Shells (log10 of the metres from us today) of the two sets.</summary>
        const double Nearest = 5.2, Farthest = 26.5, CloseFarthest = 20.6;

        const int Shells = 84, CloseShells = 46, Threads = 11;

        MoteMeshBuilder far, close;
        Material farMat, closeMat;
        MeshRenderer farRenderer, closeRenderer;
        bool closeView;
        ViewWatch watch;
        float farShown = -1, closeShown = -1, emphasis = 1;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            MatterFile file = MatterFile.Parse(ctx.Text(MatterLayer.DataPath), out _);
            if (file == null) return;
            MatterLayout layout = MatterLayout.Build(file);
            if (layout.IsEmpty) return;

            ExpansionGridLayer.Shells shells = new ExpansionGridLayer.Shells(layout);
            System.Random rnd = new System.Random(1380);
            double[] threads = new double[Threads];
            for (int i = 0; i < Threads; i++) threads[i] = 21.4 + (Farthest - 21.4) * (i + rnd.NextDouble()) / Threads;

            far = new MoteMeshBuilder(12_000);
            int n = Mathf.RoundToInt(Shells * MoteMeshBuilder.Share);
            for (int i = 0; i < n; i++)
            {
                // more of them out where the fan is wide
                double x = (i + rnd.NextDouble()) / n, shell = Nearest + (Farthest - Nearest) * Math.Pow(x, 0.86);
                Stream(far, layout, shells, shell, threads, layout.BigBangArc - 2e-4f, DeepTime.Arc(4e5), Gap, 1f, 0.5 * (Farthest - Nearest) / n, rnd);
            }

            close = new MoteMeshBuilder(12_000);
            n = Mathf.RoundToInt(CloseShells * MoteMeshBuilder.Share);
            for (int i = 0; i < n; i++)
            {
                double x = (i + rnd.NextDouble()) / n, shell = Nearest + (CloseFarthest - Nearest) * x;
                Stream(close, layout, shells, shell, null, DeepTime.Arc(CloseFrom), DeepTime.Arc(CloseTo), CloseGap, 32f, 0.55 * (CloseFarthest - Nearest) / n, rnd);
            }

            Debug.Log($"[Why] MatterDustLayer.Prepare {sw.ElapsedMilliseconds} ms: {far.Count} + {close.Count} grains");
        }

        /// <summary>One shell's grains: each moves on to the next one's place, so the stream never ends or jumps. They wander up to
        /// <paramref name="loose"/> decades to either side of it, or the shells would show as dotted lines.</summary>
        static void Stream(MoteMeshBuilder b, MatterLayout layout, ExpansionGridLayer.Shells shells, double shell, double[] threads, float from, float to, float gap, float stretch,
            double loose, System.Random rnd)
        {
            double thread = shell;
            if (threads != null)
            {
                double best = 1e9;
                foreach (double t in threads)
                {
                    if (Math.Abs(t - shell) >= best) continue;
                    best = Math.Abs(t - shell);
                    thread = t;
                }

                if (shell < 21.2) thread = shell;
            }

            float phase = (float)rnd.NextDouble(), rate = 1f / Mathf.Lerp(7f, 12f, (float)rnd.NextDouble());
            // most are embers, a few shine
            float light = 0.30f + 0.70f * Mathf.Pow((float)rnd.NextDouble(), 2.2f);
            Vector3 at = Vector3.zero;
            Color32 shade = default;
            bool any = false;
            float u = from;
            while (u > to)
            {
                float a = layout.ScaleFactor(u);
                // the pull has had longer to work the later it is: threads sharpen as the universe grows
                double here = shell + (thread - shell) * 0.86 * Mathf.Clamp01(a * 1.1f) + loose * (2 * rnd.NextDouble() - 1);
                float rho = shells.Rho(u, here), envelope = layout.Envelope(u);
                Vector3 next = new Vector3(u, GraphStyle.MatterY, rho);
                float edge = Mathf.Clamp01((1 - rho / Mathf.Max(envelope, 1e-5f)) * 9f), birth = Mathf.Clamp01((from - u) * (stretch > 1 ? 600 : 60));
                float tone = Mathf.Clamp01(0.25f + 0.75f * light);
                Color32 c = MoteMaterials.Tint(tone, 0.050f * tone + 0.01f, 0.030f * tone + 0.006f, light * edge * birth * (rho > 0.02f ? 0.85f : 0));
                if (any) b.Grain(at, next - at, 1.0f + 0.9f * light, 0.003f, shade, c, 0.95f, phase, rate, layout.UniverseEnvelopeId);
                at = next;
                shade = c;
                any = true;
                // even steps along the stream as the clock draws it, uneven enough not to look ruled
                float perArc = GraphWarp.BasePath.SigmaPerArc * (GraphStyle.R0 + rho) / GraphStyle.R0 * stretch;
                float rise = Mathf.Abs(shells.Rho(Mathf.Max(u - 1e-4f, to), here) - rho) / 1e-4f;
                u -= gap * Mathf.Lerp(0.55f, 1.45f, (float)rnd.NextDouble()) / Mathf.Max(Mathf.Sqrt(perArc * perArc + rise * rise), 1f);
            }
        }

        public override void Upload(GraphContext ctx)
        {
            if (far == null) return;
            farMat = MoteMaterials.Motes(GraphMaterials.QueueMatter + 1);
            closeMat = MoteMaterials.Motes(GraphMaterials.QueueMatter + 1);
            if (farMat == null) return;
            GraphMaterials.FadeBeforeHumanBranch(farMat);
            farRenderer = AddMesh("MatterDust", far.ToMesh("MatterDust"), farMat);
            closeRenderer = AddMesh("MatterDustClose", close.ToMesh("MatterDustClose"), closeMat);
            far = null;
            close = null;
        }

        public override void OnFocus(ViewPreset preset)
        {
            closeView = preset != null && Array.IndexOf(CloseViews, ViewNames.Like(preset)) >= 0;
            emphasis = preset != null ? preset.MatterEmphasis : 1;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (farMat == null) return;
            if (watch.Again() is ViewPreset view) OnFocus(view);
            Show(farRenderer, farMat, ref farShown, closeView ? 0 : emphasis);
            Show(closeRenderer, closeMat, ref closeShown, closeView ? emphasis : 0);
        }

        static void Show(MeshRenderer renderer, Material material, ref float shown, float target)
        {
            float next = shown < 0 ? target : Mathf.MoveTowards(shown, target, GraphTime.Delta * 0.9f);
            if (next == shown) return;
            shown = next;
            renderer.enabled = next > 0;
            GraphMaterials.SetAlpha(material, next);
        }
    }
}
