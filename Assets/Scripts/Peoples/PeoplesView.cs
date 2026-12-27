using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Humans;

namespace Why
{
    /// <summary>
    /// How far a view is open (0..1): it rises once the flight to it is half done, so nothing is drawn across a path that still
    /// bends, and falls as soon as another view is asked for. One that opens early rises from the start where the path lies straight.
    /// </summary>
    public sealed class ViewOpening
    {
        const float HalfFlight = 1.1f, OpenSeconds = 0.9f, EarlySeconds = 1.8f, CloseSeconds = 0.45f, Straight = 0.98f;

        readonly string preset;
        readonly float closeSeconds;
        readonly bool early;
        float since, raw;

        public ViewOpening(string presetId, float closeSeconds = CloseSeconds, bool early = false)
        {
            preset = presetId;
            this.closeSeconds = closeSeconds;
            this.early = early;
        }

        public float Value { get; private set; }
        public bool Shown => Value > 0;

        /// <summary>Once a frame.</summary>
        public void Step()
        {
            GraphRoot root = GraphRoot.Instance;
            bool here = root != null && root.CurrentPreset != null && root.CurrentPreset.Id == preset;
            float dt = GraphTime.Delta;
            since = here ? since + dt : 0;
            bool flying = GraphWarp.Animating, soon = early && flying && GraphWarp.Current.Unroll > Straight;
            bool rise = here && (!flying || soon || since > HalfFlight);
            raw = Mathf.MoveTowards(raw, rise ? 1 : 0, here && !rise ? 0 : dt / (soon ? EarlySeconds : rise ? OpenSeconds : closeSeconds));
            Value = raw * raw * (3 - 2 * raw);
        }
    }

    /// <summary>
    /// Events the tree of life tells at its own height: while a view that draws them is asked for they lie on its lines, so that the
    /// tour points there, and otherwise where they were.
    /// </summary>
    public sealed class EventPlaces
    {
        readonly List<(Anchor anchor, Vector2 home, Vector2 here)> events = new List<(Anchor, Vector2, Vector2)>();

        /// <param name="here">Height and distance from our line, by years ago.</param>
        public void Add(string lifeEvent, Func<double, Vector2> here)
        {
            if (Anchors.TryGet("lifeevent:" + lifeEvent, out Anchor a)) events.Add((a, new Vector2(a.Y, a.Rho), here(a.YearsAgo)));
        }

        public void Move(bool asked)
        {
            foreach ((Anchor a, Vector2 home, Vector2 here) in events)
            {
                a.Y = asked ? here.x : home.x;
                a.Rho = asked ? here.y : home.y;
            }
        }
    }

    /// <summary>
    /// Keeps a view's own drawing bright while a tour points at other parts of the graph (the shaders dim everything else); when the
    /// pointer rests on one of the family's own, the rest of the family steps back as everywhere.
    /// </summary>
    public sealed class Undimming
    {
        static readonly int DimId = Shader.PropertyToID("_WhyDim"), ColorId = Shader.PropertyToID("_Color");

        float mix;

        /// <summary>Once a frame: what undoes the dimming, a factor on the materials' opacity.</summary>
        public float Step()
        {
            bool elsewhere = Highlighter.HasHighlight && !Highlighter.IsHighlighted(PeoplesData.Ids);
            mix = Mathf.MoveTowards(mix, elsewhere ? 1 : 0, GraphTime.Delta * 2);
            return Mathf.Lerp(1, 1 / Mathf.Max(1 - Shader.GetGlobalFloat(DimId), 0.2f), mix);
        }

        public static void Set(Material m, float factor)
        {
            Color c = m.GetColor(ColorId);
            if (Mathf.Approximately(c.a, factor)) return;
            c.a = factor;
            m.SetColor(ColorId, c);
        }
    }

    /// <summary>Which way is up for a thing that faces the viewer: the screen's up, or the world's in a headset, where a head tilts.</summary>
    public static class Upright
    {
        public static Vector3 For(CameraRig rig) => Xr.XrSession.Active ? Vector3.up : rig.transform.up;
    }

    /// <summary>How a head that stands on the graph is turned.</summary>
    public static class PeoplesView
    {
        /// <summary>
        /// The turn of a head at <paramref name="at"/> that looks to the right of the screen, the way time runs, turned by so many degrees
        /// toward the viewer, upright.
        /// </summary>
        public static Quaternion Profile(Vector3 at, Vector3 eye, Vector3 up, float toward)
        {
            Vector3 to = eye - at;
            to = Vector3.ProjectOnPlane(to, up).normalized;
            Vector3 right = Vector3.Cross(to, up).normalized;
            float a = toward * Mathf.Deg2Rad;
            return Quaternion.LookRotation(right * Mathf.Cos(a) + to * Mathf.Sin(a), up);
        }
    }

    /// <summary>The soft light round a line: bands so many and so faint that no step shows.</summary>
    public static class Halo
    {
        /// <param name="widest">Diameter (px) where it ends.</param>
        /// <param name="light">Its opacity on the line itself.</param>
        public static (float px, float alpha)[] Bands(float widest, float light, int n)
        {
            var bands = new (float, float)[n];
            for (int i = 0; i < n; i++) bands[i] = (widest * (i + 1) / n, light * 2 * (n - i - 0.5f) / (n * n));
            return bands;
        }
    }

    /// <summary>
    /// Quiets the rest of the graph while a view of the human family is open, so that one picture stands in the frame: the tree of
    /// life steps back behind the family, and the civilizations, which begin after both views end, wait at their right edge.
    /// Works from outside, on whatever the other layers draw: it scales their materials' alpha per renderer after they have set
    /// it, turns off what is gone, and hides the labels that would stand in the picture, giving all back when the view closes.
    /// </summary>
    public sealed class PeoplesBackdrop : GraphLayer
    {
        static readonly int AlphaId = Shader.PropertyToID("_Alpha"), RhoFadeId = Shader.PropertyToID("_RhoFade");

        /// <summary>
        /// What stays of the other layers in the hominins and in the prehistory view, and how far out from our line (0: all the way):
        /// the years, the causes under them, the red ground of matter near us, a breath of the tree of life. All the rest steps back.
        /// </summary>
        static readonly (string layer, float family, float spread, float reach)[] Staying =
        {
            ("TimeAxisLayer", 1, 1, 0), ("CausesLayer", 1, 1, 0), ("HomininLayer", 1, 1, 0), ("MigrationLayer", 1, 1, 0), ("PeoplesBackdrop", 1, 1, 0),
            ("MatterLayer", 0.6f, 0.4f, 0.12f), ("LifeLayer", 0.07f, 0, 0)
        };

        struct Part
        {
            public Renderer Renderer;
            public float Family, Spread, Reach;
            public bool Off;
        }

        /// <summary>A tier below us as one level line at the foot of the picture: its light in the two views.</summary>
        sealed class Rail
        {
            public readonly LineMeshBuilder Line = new LineMeshBuilder(1024);
            public float Family, Spread;
            public Material Material;
            public MeshRenderer Renderer;
        }

        /// <summary>
        /// Seconds the rest of the graph takes to step back or return. It starts with the flight, and one view hands its quiet to the
        /// other, so nothing flares up on the way between them.
        /// </summary>
        const float QuietSeconds = 1.4f;

        /// <summary>The epochs' names hang this much lower (1080p px) in the view of the family: its low camera lays them across the axis.</summary>
        const float Lower = 32;

        /// <summary>Added to the priority of the family's own names: in its views they come before everyone else's.</summary>
        public const float First = 100;

        /// <summary>
        /// Empty labels on the places where others write: all of history is a narrow strip at the right edge of these views, and
        /// its thousand names would flicker there one after the other, each silenced once it shows.
        /// </summary>
        readonly List<LabelSpec> familyHolds = new List<LabelSpec>(40), spreadHolds = new List<LabelSpec>(20);

        readonly Rail matter = new Rail { Family = 0.75f, Spread = 0.42f }, life = new Rail { Spread = 0.36f };
        readonly List<Renderer> found = new List<Renderer>(64);
        Part[] parts = new Part[256];
        int count, seen;
        float lookAgain;
        readonly List<(LabelSpec label, bool pinned, float range)> silenced = new List<(LabelSpec, bool, float)>(64);
        readonly List<LabelSpec> lowered = new List<LabelSpec>(16);
        readonly List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>(128);
        MaterialPropertyBlock block;
        float family, spread;
        bool open;

        public override int Order => 95;   // after every layer has set its own materials this frame

        public override void Prepare(GraphContext ctx)
        {
            for (float y = 0.04f; y < 1.6f; y += 0.04f) Hold(familyHolds, 2e3, y, 0);
            foreach (double ya in new[] { 3.3e3, 2.5e3, 1.8e3, 1.2e3, 700, 200 })
                for (float rho = 0.05f; rho < 1; rho += 0.4f) Hold(spreadHolds, ya, GraphStyle.HumansY, rho);
            Lay(matter, GraphStyle.MatterY, PeoplesData.Red);
            Lay(life, GraphStyle.LifeY, PeoplesData.Green);

            void Hold(List<LabelSpec> into, double yearsAgo, float y, float rho)
            {
                var s = new LabelSpec
                {
                    Text = "M", Data = new Vector3(DeepTime.Arc(yearsAgo), y, rho), SizePx = 40, Align = TMPro.TextAlignmentOptions.Center, Priority = First - 1, Color = Color.clear,
                    Ids = IdRange.Single(PeoplesData.IdBase), Hidden = true
                };
                into.Add(s);
                ctx.Labels.Add(s);
            }

            void Lay(Rail rail, float y, Color tint)
            {
                const double lens = 2e4;
                double from = Math.Log(6e7 + lens), to = Math.Log(lens);
                var points = new List<LinePoint>();
                for (int i = 0; i <= 320; i++)
                    points.Add(new LinePoint(new Vector3(DeepTime.Arc(Math.Max(Math.Exp(from + (to - from) * i / 320) - lens, 0)), y, 0), tint, 2.6f));
                rail.Line.AddPolyline(points, 0, 1);
            }
        }

        public override void OnFocus(ViewPreset preset)
        {
            foreach (LabelSpec s in familyHolds) s.Hidden = preset.Id != "hominins";
            foreach (LabelSpec s in spreadHolds) s.Hidden = preset.Id != "prehistory";
        }

        public override void Upload(GraphContext ctx)
        {
            block = new MaterialPropertyBlock();
            Put(matter, "Matter below us");
            Put(life, "Life below us");

            void Put(Rail rail, string name)
            {
                rail.Material = GraphMaterials.Line(Color.white, 1, GraphMaterials.QueueHumans + 2, true, 0, 1);
                rail.Material.SetFloat("_FlowFreq", 90);
                rail.Material.SetFloat("_FlowSpeed", 0.22f);
                rail.Renderer = AddMesh(name, rail.Line.ToMesh(name), rail.Material);
                rail.Renderer.enabled = false;
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            ViewPreset asked = GraphRoot.Instance != null ? GraphRoot.Instance.CurrentPreset : null;
            bool toFamily = asked != null && asked.Id == "hominins", toSpread = asked != null && asked.Id == "prehistory";
            float step = GraphTime.Delta / QuietSeconds;
            family = Mathf.MoveTowards(family, toFamily ? 1 : 0, step);
            spread = Mathf.MoveTowards(spread, toSpread ? 1 : 0, step);
            if (family <= 0 && spread <= 0 && !toFamily && !toSpread)
            {
                if (open) Close(ctx);
                return;
            }

            // some layers raise their meshes only when they are first seen
            if (!open || (seen != ctx.Root.transform.hierarchyCount && Time.unscaledTime > lookAgain)) Collect(ctx);
            open = true;
            for (int i = 0; i < count; i++)
            {
                ref Part p = ref parts[i];
                float keep = Mathf.Clamp01(1 - (1 - p.Family) * family - (1 - p.Spread) * spread);
                if ((p.Off && keep < Gone) || p.Renderer == null) continue;
                Material m = p.Renderer.sharedMaterial;
                bool fades = m != null && m.HasFloat(AlphaId), off = keep < (fades ? Gone : 0.5f);
                if (off != p.Off) p.Renderer.forceRenderingOff = p.Off = off;
                if (off || !fades) continue;
                block.SetFloat(AlphaId, m.GetFloat(AlphaId) * keep);
                if (p.Reach > 0 && m.HasFloat(RhoFadeId))
                {
                    float fade = m.GetFloat(RhoFadeId), near = (fade > 0 ? 1 / fade : 0) + Mathf.Min(family + spread, 1) / p.Reach;
                    block.SetFloat(RhoFadeId, 1 / Mathf.Max(near, 1e-3f));
                }
                else block.SetFloat(RhoFadeId, m.HasFloat(RhoFadeId) ? m.GetFloat(RhoFadeId) : 0);

                p.Renderer.SetPropertyBlock(block);
            }

            Light(matter);
            Light(life);

            // the fan's lines (PeoplesFan); a tall screen needs the room for the names
            if (toSpread) HumansLod.Publish(ScreenLayout.IsPortrait ? 0 : 1e6, "Homo sapiens");

            if (!toFamily) Raise(ctx);
            Silence(ctx, toFamily);
        }

        /// <summary>What is left of a layer when its renderers can go dark.</summary>
        const float Gone = 0.004f;

        void Light(Rail rail)
        {
            float light = rail.Family * family + rail.Spread * spread;
            rail.Renderer.enabled = light > Gone;
            GraphMaterials.SetAlpha(rail.Material, light);
        }

        void Collect(GraphContext ctx)
        {
            count = 0;
            seen = ctx.Root.transform.hierarchyCount;
            lookAgain = Time.unscaledTime + 0.5f;
            foreach (GraphLayer layer in ctx.Root.GetComponentsInChildren<GraphLayer>(true))
            {
                string name = layer.GetType().Name;
                (string _, float f, float s, float reach) = Array.Find(Staying, l => l.layer == name);
                if (f >= 1 && s >= 1) continue;
                layer.GetComponentsInChildren(true, found);
                foreach (Renderer r in found)
                {
                    // of a layer that is to stay near us only the soft ground does: its lines run off into the distance
                    bool stays = reach <= 0 || (r.sharedMaterial != null && r.sharedMaterial.shader == GraphMaterials.SurfaceShader);
                    if (count == parts.Length) Array.Resize(ref parts, 2 * count);
                    parts[count++] = new Part { Renderer = r, Family = stays ? f : 0, Spread = stays ? s : 0, Reach = reach, Off = r.forceRenderingOff };
                }
            }

            found.Clear();
        }

        /// <summary>
        /// Hides what other layers write into the picture: everything above the axis that is not the family's own. Their owners
        /// switch <see cref="LabelSpec.Hidden"/> as they please, some every frame, so a label is given a range no camera meets. Every
        /// frame: taking one away makes room for the next, and none may fade in.
        /// </summary>
        void Silence(GraphContext ctx, bool toFamily)
        {
            shown.Clear();
            ctx.Labels.Shown(shown);
            bool any = false;
            foreach ((LabelSpec s, Rect _, float _) in shown)
            {
                if (toFamily && s.AnchorKey != null && s.AnchorKey.StartsWith("epoch:", StringComparison.Ordinal) && !lowered.Contains(s))
                {
                    lowered.Add(s);
                    s.PixelOffset.y -= Lower;
                    any = true;
                }

                if (Ours(s) || (!s.Fixed && s.Data.y < 0.1f && s.Data.z < 0.02f) || (s.Fixed && s.FixedRange == NoRange)) continue;
                silenced.Add((s, s.Fixed, s.FixedRange));
                s.Fixed = true;
                s.FixedRange = NoRange;
                any = true;
            }

            if (any) ctx.Labels.MarkDirty();
        }

        void Raise(GraphContext ctx)
        {
            if (lowered.Count == 0) return;
            foreach (LabelSpec s in lowered) s.PixelOffset.y += Lower;
            lowered.Clear();
            ctx.Labels.MarkDirty();
        }

        const float NoRange = 1e-6f;

        static bool Ours(LabelSpec s) => s.Ids.Min >= PeoplesData.Ids.Min && s.Ids.Max <= PeoplesData.Ids.Max;

        void Close(GraphContext ctx)
        {
            open = false;
            Raise(ctx);
            matter.Renderer.enabled = life.Renderer.enabled = false;
            for (int i = 0; i < count; i++)
            {
                Renderer r = parts[i].Renderer;
                parts[i] = default;
                if (r == null) continue;
                r.forceRenderingOff = false;
                r.SetPropertyBlock(null);
            }

            count = 0;
            foreach ((LabelSpec label, bool pinned, float range) in silenced)
            {
                label.Fixed = pinned;
                label.FixedRange = range;
            }

            if (silenced.Count > 0) ctx.Labels.MarkDirty();
            silenced.Clear();
        }
    }

    /// <summary>
    /// Small round lights that keep their size on screen and breathe: the ember where a line ends, the glow where two meet. One
    /// mesh in world space, rewritten each frame the view is open; nothing is allocated.
    /// </summary>
    public sealed class LightMesh
    {
        const int Rim = 14, PerDisc = 2 * Rim + 1;

        /// <summary>A disc's light: bright in the middle, most of it gone at this share of its radius, none at its edge.</summary>
        const float Middle = 0.38f, MiddleLight = 0.26f;

        struct Light
        {
            public Vector3 Data;
            public Color Color;
            public float Px, Phase, Halo;
        }

        readonly List<Light> lights = new List<Light>(32);
        Vector3[] vertices;
        Color[] colors;
        Mesh mesh;
        Material material;
        MeshRenderer renderer;

        /// <param name="px">Diameter of the bright core at 1080p.</param>
        /// <param name="halo">Diameter of the soft light around it, in cores.</param>
        public void Add(Vector3 data, Color color, float px, float phase, float halo = 5) =>
            lights.Add(new Light { Data = data, Color = color, Px = px, Phase = phase, Halo = halo });

        public void Upload(string name, Transform parent, int queue)
        {
            int n = lights.Count * 2 * PerDisc;
            vertices = new Vector3[n];
            colors = new Color[n];
            var marks = new Vector4[n];
            var triangles = new int[lights.Count * 2 * Rim * 9];
            for (int i = 0; i < n; i++) marks[i] = new Vector4(PeoplesData.IdBase, 1, 0.5f, 0);
            for (int first = 0, t = 0; first < n; first += PerDisc)
                for (int k = 0; k < Rim; k++)
                {
                    int a = first + 1 + k, b = first + 1 + (k + 1) % Rim;
                    foreach (int v in new[] { first, a, b, a, a + Rim, b, b, a + Rim, b + Rim }) triangles[t++] = v;
                }

            mesh = new Mesh { name = name, vertices = vertices };
            mesh.MarkDynamic();
            mesh.colors = colors;
            mesh.SetUVs(0, marks);
            mesh.triangles = triangles;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            material = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, queue, true));
            material.SetFloat("_EdgeSoft", 0);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.enabled = false;
        }

        public void Tick(CameraRig rig, float alpha, float undim)
        {
            bool on = alpha > 0.003f && lights.Count > 0;
            if (renderer.enabled != on) renderer.enabled = on;
            if (!on) return;
            GraphMaterials.SetAlpha(material, alpha);
            Undimming.Set(material, undim);
            Transform cam = rig.transform;
            Vector3 right = cam.right, up = cam.up;
            float now = (float)(FlowClock.Seconds % 600), ui = LabelSystem.UiScale;
            WarpState warp = GraphWarp.Current;
            for (int i = 0, v = 0; i < lights.Count; i++)
            {
                Light l = lights[i];
                Vector3 at = GraphWarp.ToWorld(l.Data);
                float unit = 1 / Mathf.Max(rig.PixelsPerUnit(at), 1e-4f), fade = GraphWarp.FocusFade(l.Data.x, warp);
                // a coal: a slow breath with a quicker flicker in it
                float glow = 0.78f + 0.16f * Mathf.Sin(now * 1.3f + l.Phase * 6.28f) + 0.06f * Mathf.Sin(now * 4.1f + l.Phase * 17);
                for (int part = 0; part < 2; part++)
                {
                    bool halo = part == 0;
                    Color c = halo ? l.Color * (0.55f * glow) : Color.Lerp(l.Color, Color.white, 0.45f) * (1.5f * glow);
                    c.a = fade;
                    float r = 0.5f * l.Px * ui * unit * (halo ? l.Halo * (0.9f + 0.1f * glow) : 1.25f);
                    vertices[v] = at;
                    colors[v++] = c;
                    for (int ring = 0; ring < 2; ring++)
                    {
                        c.a = ring == 0 ? fade * (halo ? MiddleLight : 0.8f) : 0;
                        float out1 = ring == 1 ? r : r * (halo ? Middle : 0.6f);
                        for (int k = 0; k < Rim; k++)
                        {
                            vertices[v] = at + (right * Cos[k] + up * Sin[k]) * out1;
                            colors[v++] = c;
                        }
                    }
                }
            }

            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
        }

        static readonly float[] Cos = Circle(0), Sin = Circle(-0.25f);

        static float[] Circle(float shift)
        {
            var c = new float[Rim];
            for (int i = 0; i < Rim; i++) c[i] = Mathf.Cos(2 * Mathf.PI * (i / (float)Rim + shift));
            return c;
        }
    }
}
