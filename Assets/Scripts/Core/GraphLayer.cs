using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why
{
    /// <summary>
    /// Shared state for building layers. Text resources are loaded on the main thread before
    /// <see cref="GraphLayer.Prepare"/> runs on a worker thread.
    /// </summary>
    public sealed class GraphContext
    {
        public double NowYear;
        public LabelSystem Labels;
        public Transform Root;

        readonly Dictionary<string, string> texts = new Dictionary<string, string>();
        readonly Dictionary<string, object> shared = new Dictionary<string, object>();
        readonly object gate = new object();

        public void SetText(string resourcePath, string text)
        {
            lock (gate) texts[resourcePath] = text;
        }

        /// <summary>Text of a Resources path requested through <see cref="GraphLayer.RequiredTexts"/>.</summary>
        public string Text(string resourcePath)
        {
            lock (gate) return texts.TryGetValue(resourcePath, out string t) ? t : null;
        }

        public void SetBytes(string resourcePath, byte[] bytes) => Share("bytes:" + resourcePath, bytes);

        /// <summary>Content of a binary Resources path requested through <see cref="GraphLayer.RequiredBytes"/>.</summary>
        public byte[] Bytes(string resourcePath) => Shared<byte[]>("bytes:" + resourcePath);

        /// <summary>
        /// Publish data for other layers (e.g. world population) - thread safe. Share it when it is whole: a layer that
        /// <see cref="GraphLayer.Needs"/> it starts at once.
        /// </summary>
        public void Share(string key, object value)
        {
            lock (gate) shared[key] = value;
            OnShared?.Invoke();
        }

        /// <summary>Called on the thread that shares, when something new stands (while the layers are prepared).</summary>
        internal System.Action OnShared;

        public bool Has(string key)
        {
            lock (gate) return shared.ContainsKey(key);
        }

        public T Shared<T>(string key) where T : class
        {
            lock (gate) return shared.TryGetValue(key, out object v) ? v as T : null;
        }

        public double YearsAgo(double calendarYear) => NowYear - calendarYear;
    }

    /// <summary>
    /// Base class for a layer of the graph. Layers are discovered by reflection and built by
    /// <see cref="GraphRoot"/>: <see cref="Prepare"/> on a worker thread (no Unity object APIs), then
    /// <see cref="Upload"/> on the main thread.
    /// </summary>
    public abstract class GraphLayer : MonoBehaviour
    {
        /// <summary>Build order (lower first). Layers can read data shared by lower orders in Upload.</summary>
        public virtual int Order => 0;

        /// <summary>Resources paths (without extension) of TextAssets this layer needs.</summary>
        public virtual IEnumerable<string> RequiredTexts => System.Array.Empty<string>();

        /// <summary>Resources paths (without extension) of binary assets (.bytes) this layer needs.</summary>
        public virtual IEnumerable<string> RequiredBytes => System.Array.Empty<string>();

        /// <summary>
        /// Everything of other layers that <see cref="Prepare"/> reads, by the keys it is shared under: the layer then starts as soon as
        /// that stands. Null, as here, lets it wait until all layers of the tens below its own are done.
        /// </summary>
        public virtual string[] Needs => null;

        /// <summary>For a layer whose <see cref="Prepare"/> reads nothing of others.</summary>
        protected static readonly string[] Nothing = System.Array.Empty<string>();

        /// <summary>Worker thread: parse, lay out, and fill mesh builders. Register anchors and labels.</summary>
        public abstract void Prepare(GraphContext ctx);

        /// <summary>Main thread: create meshes and renderers from what Prepare produced.</summary>
        public abstract void Upload(GraphContext ctx);

        /// <summary>Main thread, every frame after loading (level-of-detail, animation).</summary>
        public virtual void Tick(GraphContext ctx, CameraRig rig) { }

        /// <summary>Called when the view preset changes (after the warp animation starts).</summary>
        public virtual void OnFocus(ViewPreset preset) { }

        protected MeshRenderer AddMesh(string meshName, Mesh mesh, Material material)
        {
            GameObject go = new GameObject(meshName);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return r;
        }
    }

    /// <summary>Creates materials for the Why shaders. Main thread only.</summary>
    public static class GraphMaterials
    {
        public const int QueueMatter = 3000;
        public const int QueueLife = 3100;
        public const int QueueHumans = 3200;
        public const int QueueOverlay = 3300;

        static Shader lineShader, surfaceShader, packetShader;

        public static Shader LineShader => lineShader ? lineShader : (lineShader = Shader.Find("Why/Line"));
        public static Shader SurfaceShader => surfaceShader ? surfaceShader : (surfaceShader = Shader.Find("Why/Surface"));
        public static Shader PacketShader => packetShader ? packetShader : (packetShader = Shader.Find("Why/Packets"));

        /// <summary>Line material. Additive by default so overlapping lines accumulate light.</summary>
        public static Material Line(Color color, float intensity, int queue, bool additive = true, float rhoFade = 0,
            float flow = 0)
        {
            Material m = new Material(LineShader) { renderQueue = queue };
            m.SetColor("_Color", new Color(color.r * intensity, color.g * intensity, color.b * intensity, color.a));
            m.SetFloat("_RhoFade", rhoFade);
            m.SetFloat("_Flow", flow);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            return m;
        }

        /// <summary>Surface material. Alpha blended by default.</summary>
        public static Material Surface(Color color, float intensity, int queue, bool additive = false,
            float rhoFade = 0, float noiseScale = 3)
        {
            Material m = new Material(SurfaceShader) { renderQueue = queue };
            m.SetColor("_Color", new Color(color.r * intensity, color.g * intensity, color.b * intensity, color.a));
            m.SetFloat("_RhoFade", rhoFade);
            m.SetFloat("_NoiseScale", noiseScale);
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            return m;
        }

        /// <summary>
        /// Packet material (Why/Packets, <see cref="PacketMeshBuilder"/>). Alpha blended by default: a packet carries its own
        /// alpha, so it stays legible over a faint channel or a bright hill, where an additive mark would wash out to white.
        /// </summary>
        public static Material Packets(Color color, float intensity, int queue, bool additive = false)
        {
            Material m = new Material(PacketShader) { renderQueue = queue };
            m.SetColor("_Color", new Color(color.r * intensity, color.g * intensity, color.b * intensity, color.a));
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            return m;
        }

        /// <summary>Fades a material in or out (level of detail) without touching its color.</summary>
        public static void SetAlpha(Material m, float alpha) => m.SetFloat("_Alpha", Mathf.Clamp01(alpha));

        /// <summary>
        /// Hatches a Why/Surface material (the mark code's "owed", spec 3.3): stripes at 45 degrees on the screen, one every
        /// <paramref name="periodPx"/> screen pixels, <paramref name="duty"/> of each period drawn and the gaps faded by
        /// <paramref name="strength"/> (1: empty, 0: solid). A material is solid until this is called, exactly as before
        /// the parameter existed; <c>SetHatch(m, 0, 0, 0)</c> makes it solid again.
        /// </summary>
        public static Material SetHatch(Material m, float periodPx, float duty, float strength)
        {
            m.SetVector("_Hatch", new Vector4(Mathf.Max(0, periodPx), Mathf.Clamp01(duty), Mathf.Clamp01(strength), 0));
            return m;
        }

        /// <summary>
        /// Dashes a Why/Line material (the mark code's "no data" and its dotted strands, spec 3.3): a gap in every
        /// <paramref name="period"/> units of a line's path phase, which <see cref="LineMeshBuilder.AddFlowPath"/> writes
        /// (the distance from the path's start times its phase per unit: pass the view's pixels per unit there and the
        /// period is in pixels), <paramref name="duty"/> of each period drawn from the path's start. A line not built as a
        /// path has its time arc (or object x) as its phase. A material draws lines whole until this is called, exactly as
        /// before the parameter existed; <c>SetDash(m, 0, 0)</c> makes them whole again. Keep the material's flow at 0, or
        /// the path's pulses run along the dashes.
        /// </summary>
        public static Material SetDash(Material m, float period, float duty)
        {
            m.SetVector("_Dash", new Vector4(Mathf.Max(0, period), Mathf.Clamp01(duty), 0, 0));
            return m;
        }

        /// <summary>
        /// Makes a material dissolve before the straight human branch (life and matter layers): alpha goes
        /// to 0 at the 3 o'clock handoff (see GraphStyle.HandoffFade).
        /// </summary>
        public static Material FadeBeforeHumanBranch(Material m)
        {
            m.SetFloat("_HandoffFade", 1f);
            return m;
        }

        /// <summary>
        /// Makes a material place its vertices in plain object space (through the renderer's transform) instead of
        /// through the warp: for diagrams that stand beside the timeline (see WhyPlace in the shaders).
        /// </summary>
        public static Material Raw(Material m)
        {
            m.SetFloat("_Raw", 1f);
            return m;
        }
    }
}
