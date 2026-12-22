using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why
{
    /// <summary>
    /// What people could do, as things: a hand axe, a hearth, a bow, each a cloud of points with an outline that stands on a line
    /// where the first one was found, faces the viewer and turns slowly to and fro. A fire flickers instead.
    /// </summary>
    public sealed class ObjectMarks
    {
        const float TurnDegrees = 24, TurnSeconds = 7;

        sealed class Mark
        {
            public Vector3 Data;
            public float Size, Top, Phase;
            public bool Fire, Below;
            public LabelSpec Name;
            public Transform Root;
            public Renderer Light, Shadow;

            // the mesh, until it is handed over
            public readonly List<Vector3> Vertices = new List<Vector3>(2048);
            public readonly List<Color> Colors = new List<Color>(2048);
            public readonly List<int> Bright = new List<int>(4096), Dark = new List<int>(64);
        }

        static readonly int AlphaId = Shader.PropertyToID("_Alpha");

        readonly List<Mark> marks = new List<Mark>();
        Material light, shadow;
        MaterialPropertyBlock block;
        bool shown;

        /// <summary>Worker thread: builds an object and its name, which the caller adds to its labels.</summary>
        /// <param name="data">Where it stands (graph data space).</param>
        /// <param name="size">World units its shape's unit takes; most shapes are one unit tall.</param>
        /// <param name="below">Its name stands under the line it stands on, not over its top.</param>
        public LabelSpec Add(PeoplesData.Mark source, PeoplesData.Shape shape, Vector3 data, float size, Color tint, int id, bool below = false)
        {
            var m = new Mark { Data = data, Size = size, Phase = Mathf.Repeat(id * 0.381f, 1), Fire = source.id == "hearth", Below = below };
            float px = 1 / (size * 186);
            Color line = Color.Lerp(tint, Color.white, 0.42f), dot = Color.Lerp(tint, Color.white, 0.25f);
            foreach (PeoplesData.Stroke s in shape.lines)
            {
                Ribbon(m, s, 0.72f * px, line);
                for (int i = 1; i < s.xy.Length; i += 2) m.Top = Mathf.Max(m.Top, s.xy[i]);
            }

            for (int i = 0; i + 1 < shape.dots.Length; i += 2)
            {
                // a flat drawing gets its body from how far a point lies inside the outline
                var p = new Vector2(shape.dots[i], shape.dots[i + 1]);
                float deep = 0.42f * Mathf.Sqrt(Mathf.Max(0, Inside(shape, p)) * 0.35f);
                Disc(m, m.Bright, new Vector3(p.x, p.y, (i / 2 % 2 == 0 ? -1 : 1) * deep), 1.25f * px, dot * (i / 2 % 2 == 0 ? 1 : 0.45f), 6, 0.55f);
            }

            Disc(m, m.Dark, new Vector3(0, 0.45f * m.Top, 0.3f), 0.95f * m.Top, new Color(0, 0, 0, 0.86f), 24, 0.5f);
            m.Name = new LabelSpec
            {
                Text = source.name, Data = data, Fixed = true, PixelOffset = new Vector2(0, below ? -14 : 12), Align = TextAlignmentOptions.Center, SizePx = 14.5f, Priority = PeoplesBackdrop.First + 7,
                Color = Color.Lerp(tint, Color.white, 0.72f), Ids = IdRange.Single(id), AnchorKey = "ability:" + source.id, Undimmed = true, OnTop = true, Hidden = true
            };
            marks.Add(m);
            Anchors.Register(new Anchor
            {
                Key = "ability:" + source.id, Label = source.name, Blurb = string.IsNullOrEmpty(source.debated) ? source.blurb : source.blurb + " " + source.debated,
                Level = source.at > 3e5 ? GraphLevel.Life : GraphLevel.Humans, YearsAgo = source.at, EndYearsAgo = source.at, Y = data.y, Rho = data.z,
                Ids = IdRange.Single(id), Tier = 2
            });
            return m.Name;
        }

        /// <summary>How far inside the nearest closed outline a point lies (0 when it lies on or outside them).</summary>
        static float Inside(PeoplesData.Shape shape, Vector2 p)
        {
            float best = 0;
            foreach (PeoplesData.Stroke s in shape.lines)
            {
                if (s.closed == 0) continue;
                bool within = false;
                float near = float.MaxValue;
                int n = s.xy.Length / 2;
                for (int i = 0, j = n - 1; i < n; j = i++)
                {
                    var a = new Vector2(s.xy[2 * j], s.xy[2 * j + 1]);
                    var b = new Vector2(s.xy[2 * i], s.xy[2 * i + 1]);
                    if (a.y > p.y != b.y > p.y && p.x < (a.x - b.x) * (p.y - b.y) / (a.y - b.y) + b.x) within = !within;
                    Vector2 d = b - a;
                    near = Mathf.Min(near, (p - a - d * Mathf.Clamp01(Vector2.Dot(p - a, d) / Mathf.Max(d.sqrMagnitude, 1e-9f))).magnitude);
                }

                if (within) best = Mathf.Max(best, near);
            }

            return best;
        }

        /// <summary>A soft-edged line: bright along its middle, nothing at its edges.</summary>
        static void Ribbon(Mark m, PeoplesData.Stroke s, float half, Color color)
        {
            int n = s.xy.Length / 2, first = m.Vertices.Count, last = s.closed != 0 ? n : n - 1;
            Color none = color;
            none.a = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 p = P(i), d = s.closed != 0 ? P((i + 1) % n) - P((i + n - 1) % n) : P(Mathf.Min(i + 1, n - 1)) - P(Mathf.Max(i - 1, 0));
                Vector2 side = new Vector2(-d.y, d.x).normalized * (half * 1.7f);
                m.Vertices.Add(p + side);
                m.Vertices.Add(p);
                m.Vertices.Add(p - side);
                m.Colors.Add(none);
                m.Colors.Add(color);
                m.Colors.Add(none);
            }

            for (int i = 0; i < last; i++)
            {
                int a = first + 3 * i, b = first + 3 * ((i + 1) % n);
                for (int k = 0; k < 2; k++)
                {
                    m.Bright.Add(a + k);
                    m.Bright.Add(b + k);
                    m.Bright.Add(a + k + 1);
                    m.Bright.Add(b + k);
                    m.Bright.Add(b + k + 1);
                    m.Bright.Add(a + k + 1);
                }
            }

            Vector2 P(int i) => new Vector2(s.xy[2 * i], s.xy[2 * i + 1]);
        }

        /// <summary>A round spot, full out to a share of its radius and gone at its edge.</summary>
        static void Disc(Mark m, List<int> tris, Vector3 at, float radius, Color color, int rim, float full)
        {
            int c = m.Vertices.Count;
            Color none = color;
            none.a = 0;
            m.Vertices.Add(at);
            m.Colors.Add(color);
            for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < rim; k++)
                {
                    float a = 2 * Mathf.PI * k / rim, r = radius * (ring == 0 ? full : 1.4f);
                    m.Vertices.Add(at + new Vector3(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0));
                    m.Colors.Add(ring == 0 ? color : none);
                }

            for (int k = 0; k < rim; k++)
            {
                int a = c + 1 + k, b = c + 1 + (k + 1) % rim;
                tris.Add(c);
                tris.Add(a);
                tris.Add(b);
                tris.Add(a);
                tris.Add(a + rim);
                tris.Add(b);
                tris.Add(b);
                tris.Add(a + rim);
                tris.Add(b + rim);
            }
        }

        public void Upload(Transform parent, int queue)
        {
            block = new MaterialPropertyBlock();
            light = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, queue + 1, true));
            shadow = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, queue));
            foreach (Material m in new[] { light, shadow }) m.SetFloat("_EdgeSoft", 0);
            foreach (Mark m in marks)
            {
                m.Root = new GameObject(m.Name.Text).transform;
                m.Root.SetParent(parent, false);
                m.Shadow = Part(m, "shade", m.Dark, shadow);
                m.Light = Part(m, "thing", m.Bright, light);
                m.Vertices.Clear();
                m.Colors.Clear();
            }
        }

        static Renderer Part(Mark m, string name, List<int> triangles, Material material)
        {
            var info = new List<Vector4>(m.Vertices.Count);
            for (int i = 0; i < m.Vertices.Count; i++) info.Add(new Vector4(m.Name.Ids.Min, 1, 0.5f, 0));
            var mesh = new Mesh { name = m.Name.Text + " " + name };
            mesh.SetVertices(m.Vertices);
            mesh.SetColors(m.Colors);
            mesh.SetUVs(0, info);
            mesh.SetTriangles(triangles, 0);
            var go = new GameObject(name);
            go.transform.SetParent(m.Root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            return r;
        }

        /// <summary>Once a frame; true when a name has to move.</summary>
        public bool Tick(CameraRig rig, float alpha, float undim)
        {
            bool on = alpha > 0.003f;
            if (on != shown)
            {
                shown = on;
                foreach (Mark m in marks) m.Light.enabled = m.Shadow.enabled = on;
            }

            if (!on) return false;
            GraphMaterials.SetAlpha(light, alpha);
            GraphMaterials.SetAlpha(shadow, alpha);
            Undimming.Set(light, undim);
            Undimming.Set(shadow, undim);
            Vector3 eye = rig.transform.position, up = Upright.For(rig);
            double now = FlowClock.Seconds;
            bool moved = false;
            foreach (Mark m in marks)
            {
                Vector3 at = GraphWarp.ToWorld(m.Data), ray = at - eye;
                Quaternion facing = Quaternion.LookRotation(ray, up);
                float size = m.Size;
                m.Root.SetPositionAndRotation(at, facing);
                if (m.Fire)
                {
                    float t = (float)(now % 100), lick = 0.05f * Mathf.Sin(t * 9.3f) + 0.035f * Mathf.Sin(t * 17.9f + 1);
                    m.Root.localScale = new Vector3(size * (1 - 0.4f * lick), size * (1 + lick), size);
                    block.SetFloat(AlphaId, alpha * (0.88f + 0.12f * Mathf.Sin(t * 13.1f) * Mathf.Sin(t * 5.3f)));
                    m.Light.SetPropertyBlock(block);
                }
                else
                {
                    m.Root.localScale = Vector3.one * size;
                    m.Light.transform.localRotation = Quaternion.Euler(0, TurnDegrees * Mathf.Sin((float)((now / TurnSeconds + m.Phase) % 1) * 2 * Mathf.PI), 0);
                }

                Vector3 named = m.Below ? at : at + facing * new Vector3(0, m.Top * size, 0);
                if ((m.Name.Data - named).sqrMagnitude < 1e-7f) continue;
                m.Name.Data = named;
                moved = true;
            }

            return moved;
        }
    }
}
