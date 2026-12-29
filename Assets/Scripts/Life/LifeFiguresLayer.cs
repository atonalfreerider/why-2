using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Life
{
    /// <summary>
    /// What the strands of life became, standing among them: a trilobite, a dinosaur, a flower, a whale, each on its own branch at a
    /// time it lived, as a small body cut from facets (<see cref="LifeFigures"/>). Which stand in a view, and when, is the view's
    /// choice (<see cref="LifeNames"/>); the branches that ended let go of shards that rise as embers. They face the eye, turn a few
    /// degrees, beat their wings and sway their tails, and a light runs over their facets.
    /// </summary>
    public sealed class LifeFiguresLayer : GraphLayer
    {
        public override int Order => 33;
        public override IEnumerable<string> RequiredTexts => new[] { LifeFigures.DataPath };

        /// <summary>It turns this far to either side (degrees), and back in this many seconds.</summary>
        const float TurnDegrees = 6, TurnSeconds = 13;

        /// <summary>A light runs from tail to head this often a second.</summary>
        const float Runs = 0.19f;

        /// <summary>Living green and the yellower green of what ended (linear light).</summary>
        static readonly Color Living = new Color(0.045f, 0.62f, 0.10f), Ended = new Color(0.26f, 0.72f, 0.06f);

        /// <summary>Its name keeps this far from it (px at 1080p), and by shares of its size further: for its turning, and for its front, which leans out the more the
        /// further from the middle of the picture it stands.</summary>
        const float NameGapPx = 9, TurnShare = 0.06f, LeanShare = 0.5f;

        /// <summary>So much air other names leave it (px at 1080p).</summary>
        const float AirPx = 3;

        sealed class Kind
        {
            public string Id;
            public FacetMesh Facets;
            public MeshRenderer Renderer;
            public Standing Standing;
            public Vector2 Min, Max;
            public float Beats, Beat;
            public LifeNames.Stand? Now;
        }

        readonly List<Kind> kinds = new List<Kind>();
        ViewWatch watch;
        LifeLayer life;
        LifeFigures figures;

        // for pictures of the shapes by themselves: "specimen=<id>" or "specimen=all"
        string specimen;
        readonly List<MeshRenderer> specimens = new List<MeshRenderer>();

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            life = ctx.Shared<LifeLayer>("life.layer");
            if (life == null) return;
            figures = new LifeFigures(ctx.Text(LifeFigures.DataPath));
            int facets = 0;
            foreach (LifeNames.Stand stand in life.Stands)
            {
                if (kinds.Exists(k => k.Id == stand.Figure)) continue;
                LifeFigures.Figure figure = figures.Of(stand.Figure);
                if (figure == null)
                {
                    Debug.LogWarning($"[Why] life_figures3d.json has no '{stand.Figure}'");
                    continue;
                }

                Kind kind = new Kind
                {
                    Id = stand.Figure, Min = figure.Min, Max = figure.Max, Beats = figure.Beats, Beat = kinds.Count * 0.37f % 1f,
                    Facets = LifeFigures.Build(figure, stand.Id, stand.Ended, stand.Ended ? Ended : Living, 100 + kinds.Count)
                };
                facets += kind.Facets.Facets;
                kinds.Add(kind);
            }

            Debug.Log($"[Why] LifeFiguresLayer.Prepare {sw.ElapsedMilliseconds} ms: {kinds.Count} figures, {facets} triangles");
        }

        public override void Upload(GraphContext ctx)
        {
            current = this;
            foreach (Kind kind in kinds)
            {
                Material material = Cut(GraphMaterials.QueueLife + 5, kind.Beats, kind.Beat);
                if (material == null) return;
                kind.Renderer = AddMesh("Figure " + kind.Id, kind.Facets.ToMesh("Figure " + kind.Id, new Bounds(Vector3.zero, Vector3.one * 5)), material);
                kind.Standing = new Standing(kind.Renderer, material);
                kind.Facets = null;
            }

            ctx.Labels?.Things.Add(Under);
            ctx.Labels?.Obstacles.Add(InTheWay);
            Frontier.FrontierShots.Setting("specimen", v => specimen = v == "none" ? null : v);
        }

        static LifeFiguresLayer current;

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        /// <summary>Whether a figure of the open view has any of a place of the screen (pixels from the bottom left): asked by what looks for room beside our own line.</summary>
        public static bool Covers(Rect r)
        {
            CameraRig rig = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            if (current == null || rig == null) return false;
            float air = AirPx * LabelSystem.UiScale;
            foreach (Kind kind in current.kinds)
                if (Room(kind, rig, out Rect all) && new Rect(all.x - air, all.y - air, all.width + 2 * air, all.height + 2 * air).Overlaps(r)) return true;
            return false;
        }

        /// <summary>What a figure of the open view takes of the screen where it stands or is about to (pixels from the bottom left).</summary>
        static bool Room(Kind kind, CameraRig rig, out Rect room)
        {
            room = default;
            Standing s = kind.Standing;
            if (s == null || kind.Now == null) return false;
            Vector3 place = s.Goal, at = rig.Cam.WorldToScreenPoint(place);
            if (at.z <= 0) return false;
            float radius = s.GoalRadius * rig.PixelsPerUnit(place);
            room = Rect.MinMaxRect(at.x + kind.Min.x * radius, at.y + kind.Min.y * radius, at.x + kind.Max.x * radius, at.y + kind.Max.y * radius);
            return true;
        }

        /// <summary>No name but its own lies on a figure (nor, but for the corners it leaves empty, in its box).</summary>
        void InTheWay(List<Obstacle> into)
        {
            CameraRig rig = GraphRoot.Instance.Rig;
            foreach (Kind kind in kinds)
                if (Room(kind, rig, out Rect r)) into.Add(new Obstacle { From = r.center, To = r.center, Half = 0.4f * r.size, Of = kind.Now.Value.Name });
        }

        /// <summary>A figure under the pointer answers as its name does: the same card opens.</summary>
        LabelSpec Under(Vector2 at)
        {
            CameraRig rig = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            if (rig == null) return null;
            foreach (Kind kind in kinds)
            {
                Standing s = kind.Standing;
                if (s == null || s.Alpha < 0.5f || kind.Now == null) continue;
                Vector3 place = s.Place, middle = rig.Cam.WorldToScreenPoint(place);
                float radius = s.Radius * rig.PixelsPerUnit(place);
                if (middle.z > 0 && ((Vector2)middle - at).sqrMagnitude < radius * radius) return kind.Now.Value.Card;
            }

            return null;
        }

        static Material Cut(int queue, float beats, float start)
        {
            Material material = FacetMesh.Material(queue);
            if (material == null) return null;
            material.SetFloat("_Beat", beats);
            material.SetFloat("_Lift", 1.1f);
            material.SetVector("_Run", new Vector4(Runs, 0.45f, start, 0.8f));
            return material;
        }

        public override void OnFocus(ViewPreset preset)
        {
            if (preset == null || life == null) return;
            WarpState warp = preset.Warp();
            string view = ViewNames.Like(preset);
            foreach (Kind kind in kinds)
            {
                kind.Now = null;
                foreach (LifeNames.Stand stand in life.Stands)
                    if (stand.View == view && stand.Figure == kind.Id && stand.Here) kind.Now = stand;
                if (kind.Now.HasValue) kind.Standing?.Stand(preset, warp, kind.Now.Value.Data, kind.Now.Value.Px, kind.Now.Value.Shift, 0);
                else kind.Standing?.Leave();
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (life == null || rig == null) return;
            if (watch.Again() is ViewPreset view) OnFocus(view);
            if (specimen != null) Specimens(rig);
            Quaternion eye = rig.Cam.transform.rotation;
            bool named = false;
            foreach (Kind kind in kinds)
            {
                Standing s = kind.Standing;
                if (s == null || !s.Tick(rig)) continue;
                Transform place = s.Renderer.transform;
                place.SetPositionAndRotation(s.Place, eye * Turned(kind.Beat));
                bool keep = kind.Now.HasValue && Highlighter.HasHighlight && (PointedAt(kind.Now.Value.EndedBy) || PointedAt(kind.Now.Value.Beside));
                s.Material.SetFloat(KeepId, keep ? 1 : 0);
                if (kind.Now?.Name != null) kind.Now.Value.Name.Undimmed = keep;
                if (kind.Now?.Name != null) named |= Name(kind, rig);
            }

            if (named) life.NamesMoved(ctx);
        }

        static Quaternion Turned(float start) =>
            Quaternion.Euler(0, Mathf.Sin(2 * Mathf.PI * ((float)(FlowClock.Seconds / TurnSeconds % 1.0) + start)) * TurnDegrees, 0);

        /// <summary>One kind large in the middle of the picture, or all of them in rows, before a dark wall: the shapes by
        /// themselves, as a stranger would be shown them.</summary>
        void Specimens(CameraRig rig)
        {
            Camera cam = rig.Cam;
            bool all = specimen == "all";
            if (specimens.Count == 0)
            {
                var wall = new FacetMesh();
                FacetMesh.Face dark = FacetMesh.Face.Of(new Color(0, 0, 0), 0.5f);
                Vector3 a = new Vector3(-1, -1, 0), b = new Vector3(1, -1, 0), c = new Vector3(1, 1, 0), d = new Vector3(-1, 1, 0);
                wall.Triangle(a, b, c, dark, Vector3.back, Vector3.back, Vector3.back);
                wall.Triangle(a, c, d, dark, Vector3.back, Vector3.back, Vector3.back);
                Material black = Cut(4500, 0, 0);
                black.SetFloat("_Lift", 0);
                black.SetFloat("_Cull", 0);
                specimens.Add(AddMesh("Specimen wall", wall.ToMesh("Specimen wall", new Bounds(Vector3.zero, Vector3.one * 5)), black));
                int i = 0;
                foreach (string id in all ? figures.Ids.ToList() : new List<string> { specimen })
                {
                    LifeFigures.Figure figure = figures.Of(id);
                    if (figure == null) continue;
                    bool ended = kinds.Find(k => k.Id == id)?.Now?.EndedBy.IsEmpty == false;
                    Material material = Cut(4501, figure.Beats, i * 0.37f % 1f);
                    material.SetFloat("_Lift", 0);
                    FacetMesh mesh = LifeFigures.Build(figure, 0, false, ended ? Ended : Living, 100 + i);
                    specimens.Add(AddMesh("Specimen " + id, mesh.ToMesh("Specimen " + id, new Bounds(Vector3.zero, Vector3.one * 5)), material));
                    i++;
                }
            }

            // close before the eye, nearer than anything of the graph
            Transform eye = cam.transform;
            float far = cam.nearClipPlane * 4, height = 2 * far * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), width = height * cam.aspect;
            Transform backdrop = specimens[0].transform;
            backdrop.SetPositionAndRotation(eye.position + eye.forward * far * 1.5f, eye.rotation);
            backdrop.localScale = new Vector3(width, height, 1);
            int count = specimens.Count - 1, columns = all ? 6 : 1, rows = (count + columns - 1) / columns;
            float cellW = width / columns, cellH = height / Mathf.Max(1, rows), radius = all ? Mathf.Min(cellW, cellH) * 0.36f : height * 0.30f;
            for (int k = 0; k < count; k++)
            {
                Vector3 at = eye.right * ((k % columns + 0.5f) * cellW - width / 2) + eye.up * (height / 2 - (k / columns + 0.5f) * cellH);
                Transform place = specimens[k + 1].transform;
                place.SetPositionAndRotation(eye.position + eye.forward * far + at, eye.rotation * Turned(k * 0.37f % 1f));
                place.localScale = Vector3.one * radius;
            }
        }

        static readonly int KeepId = Shader.PropertyToID("_Keep");

        static bool PointedAt(IdRange ids) => !ids.IsEmpty && Highlighter.IsHighlighted(ids);

        /// <summary>A figure's name keeps beside it as the camera moves; true when it had to follow.</summary>
        static bool Name(Kind kind, CameraRig rig)
        {
            LabelSpec name = kind.Now.Value.Name;
            int side = kind.Now.Value.Side;
            float r = kind.Standing.OnScreen(rig, out Vector2 at);
            Vector3 seen = rig.Cam.transform.InverseTransformPoint(kind.Standing.Place);
            return Standing.Beside(name, side, at + side switch
            {
                1 => new Vector2(kind.Max.x * r + Gap(seen.x), 0),
                2 => new Vector2(kind.Min.x * r - Gap(-seen.x), 0),
                3 => new Vector2(0, kind.Max.y * r + Gap(seen.y) + 0.5f * name.SizePx),
                _ => new Vector2(0, kind.Min.y * r - Gap(-seen.y) - 0.5f * name.SizePx)
            });

            float Gap(float outward) => NameGapPx + r * (TurnShare + LeanShare * Mathf.Max(0, outward / Mathf.Max(seen.z, 0.001f)));
        }
    }
}
