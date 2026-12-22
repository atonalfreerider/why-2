using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace Why
{
    /// <summary>
    /// Keeps the hue of light that piles up. Lines and dots are drawn additively, so where thousands overlap the sum clips to white
    /// and the colour that says "these are humans" is lost where most is happening. This pass runs on the HDR frame before bloom and
    /// the tonemapper: the brightest channel is compressed and the others follow (shader Hidden/Why/Hue). One small full-screen pass;
    /// the graph's root adds it to its camera.
    /// </summary>
    public sealed class HueGuard : MonoBehaviour
    {
        /// <summary>Below the knee light is left as drawn; the ceiling is what the brightest channel tends to however much overlaps
        /// (above the bloom's threshold, so dense places still glow); from <see cref="Whiten"/> on it turns slowly toward white.</summary>
        public float Knee = 0.55f, Ceiling = 1.9f, Whiten = 14f, WhiteAmount = 0.35f;

        /// <summary>Off draws the frame as before (the comparison shots of the design review).</summary>
        public bool On = true;

        static readonly int HueId = Shader.PropertyToID("_WhyHue");

        Camera target;
        Material material;
        Pass pass;

        /// <summary>Adds the guard to a camera (null when the shader is missing).</summary>
        public static HueGuard Attach(Camera camera)
        {
            Shader shader = Resources.Load<Shader>("Shaders/WhyHue");
            if (shader == null || !shader.isSupported)
            {
                Debug.LogWarning("[Why] the hue shader is missing or unsupported; dense light will clip to white");
                return null;
            }

            HueGuard g = camera.gameObject.AddComponent<HueGuard>();
            g.target = camera;
            g.material = new Material(shader) { name = "WhyHue", hideFlags = HideFlags.HideAndDontSave };
            g.pass = new Pass(g.material);
            return g;
        }

        void OnEnable() => RenderPipelineManager.beginCameraRendering += Enqueue;

        void OnDisable() => RenderPipelineManager.beginCameraRendering -= Enqueue;

        void OnDestroy()
        {
            if (material != null) Destroy(material);
        }

        void Enqueue(ScriptableRenderContext context, Camera camera)
        {
            if (!On || camera != target || pass == null) return;
            material.SetVector(HueId, new Vector4(Knee, Ceiling, Whiten, WhiteAmount));
            camera.GetUniversalAdditionalCameraData().scriptableRenderer.EnqueuePass(pass);
        }

        sealed class Pass : ScriptableRenderPass
        {
            readonly Material material;

            public Pass(Material material)
            {
                this.material = material;
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
            {
                UniversalResourceData resources = frame.Get<UniversalResourceData>();
                if (resources.isActiveTargetBackBuffer) return;
                TextureHandle source = resources.activeColorTexture;
                TextureDesc desc = graph.GetTextureDesc(source);
                desc.name = "_WhyHueColor";
                desc.clearBuffer = false;
                desc.msaaSamples = MSAASamples.None;
                TextureHandle to = graph.CreateTexture(desc);
                // the builder is asked for only to say that a headset may skip here too what one eye never sees
                using (IBaseRenderGraphBuilder builder = graph.AddBlitPass(new RenderGraphUtils.BlitMaterialParameters(source, to, material, 0), "Why hue", true))
                {
                    if (builder is IRasterRenderGraphBuilder raster) raster.SetExtendedFeatureFlags(ExtendedFeatureFlags.MultiviewRenderRegionsCompatible);
                }

                resources.cameraColor = to;
            }
        }
    }
}
