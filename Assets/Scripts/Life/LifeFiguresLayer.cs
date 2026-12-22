using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Life
{
    /// <summary>
    /// What the strands of life became, standing among them: a trilobite, a dinosaur, a flower, a whale, each on its own branch at a
    /// time it lived, as a cloud of points with an outline (<see cref="LifeFigures"/>). Which stand in a view, and when, is the
    /// view's choice (<see cref="LifeNames"/>); the branches that ended lose points that rise as embers. They face the eye, turn a
    /// little and move as such a thing moves.
    /// </summary>
    public sealed class LifeFiguresLayer : GraphLayer
    {
        public override int Order => 33;
        public override IEnumerable<string> RequiredTexts => new[] { LifeFigures.DataPath };

        /// <summary>How a kind moves: a wave along it (height, waves a unit), a lean at its top, wings (share of the width, of the
        /// height they fold by), beats a second.</summary>
        readonly struct Motion
        {
            public readonly float Wave, Waves, Lean, FoldX, FoldY, Beats;

            public Motion(float wave, float waves, float lean, float foldX, float foldY, float beats)
            {
                Wave = wave;
                Waves = waves;
                Lean = lean;
                FoldX = foldX;
                FoldY = foldY;
                Beats = beats;
            }
        }

        static readonly Motion Swims = new Motion(0.045f, 0.42f, 0, 0, 0, 0.32f), Walks = new Motion(0.012f, 0.5f, 0.012f, 0, 0, 0.30f),
            Sways = new Motion(0, 0, 0.05f, 0, 0, 0.11f), Drifts = new Motion(0.02f, 0.3f, 0, 0, 0.10f, 0.22f);

        static Motion MotionOf(string figure) => figure switch
        {
            "fish" or "armoured_fish" or "whale" or "plesiosaur" or "sea_scorpion" or "bacterium" => Swims,
            "conifer" or "tree" or "flower" or "frond" => Sways,
            "butterfly" => new Motion(0, 0, 0, 0.42f, 0, 0.55f),
            "pterosaur" => new Motion(0, 0, 0, 0.14f, 0, 0.30f),
            "swallow" => new Motion(0, 0, 0, 0, 0.22f, 0.60f),
            "dragonfly" => new Motion(0, 0, 0, 0, 0.10f, 0.9f),
            "jellyfish" or "ammonite" or "cell" => Drifts,
            _ => Walks
        };

        /// <summary>It turns this far to either side (degrees), and back in this many seconds.</summary>
        const float TurnDegrees = 16, TurnSeconds = 11;

        /// <summary>Living green and the yellower green of what ended (linear light), and the dark a figure stands on.</summary>
        static readonly Color Living = new Color(0.045f, 0.62f, 0.10f), Ended = new Color(0.26f, 0.72f, 0.06f);

        static readonly Color32 Ground = MoteMaterials.Tint(0.002f, 0.012f, 0.005f);

        const float NameGapPx = 9;

        sealed class Kind
        {
            public string Id;
            public MoteMeshBuilder Points;
            public Standing Standing;
            public Vector2 Min, Max;
            public Motion Motion;
            public float Beat;
            public LifeNames.Stand? Now;
        }

        readonly List<Kind> kinds = new List<Kind>();
        ViewWatch watch;
        LifeLayer life;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            life = ctx.Shared<LifeLayer>("life.layer");
            if (life == null) return;
            LifeFigures figures = new LifeFigures(ctx.Text(LifeFigures.DataPath));
            int points = 0;
            foreach (LifeNames.Stand stand in life.Stands)
            {
                if (kinds.Exists(k => k.Id == stand.Figure)) continue;
                LifeFigures.Figure figure = figures.Of(stand.Figure);
                if (figure == null)
                {
                    Debug.LogWarning($"[Why] life_figures.json has no '{stand.Figure}'");
                    continue;
                }

                Kind kind = new Kind
                {
                    Id = stand.Figure, Min = figure.Min, Max = figure.Max, Motion = MotionOf(stand.Figure), Beat = kinds.Count * 0.37f % 1f,
                    Points = LifeFigures.Build(figure, stand.Id, stand.Ended, stand.Ended ? Ended : Living, Ground, 100 + kinds.Count)
                };
                points += kind.Points.Count;
                kinds.Add(kind);
            }

            Debug.Log($"[Why] LifeFiguresLayer.Prepare {sw.ElapsedMilliseconds} ms: {kinds.Count} figures, {points} points");
        }

        public override void Upload(GraphContext ctx)
        {
            foreach (Kind kind in kinds)
            {
                Material material = MoteMaterials.Motes(GraphMaterials.QueueLife + 5);
                if (material == null) return;
                material.SetVector("_Sway", new Vector4(kind.Motion.Wave, kind.Motion.Waves, kind.Motion.Lean, kind.Motion.Beats));
                kind.Standing = new Standing(AddMesh("Figure " + kind.Id, kind.Points.ToMesh("Figure " + kind.Id, new Bounds(Vector3.zero, Vector3.one * 5)), material), material);
                kind.Points = null;
            }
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
            Quaternion eye = rig.Cam.transform.rotation;
            bool named = false;
            foreach (Kind kind in kinds)
            {
                Standing s = kind.Standing;
                if (s == null || !s.Tick(rig)) continue;
                Motion m = kind.Motion;
                float turn = Mathf.Sin(2 * Mathf.PI * ((float)(FlowClock.Seconds / TurnSeconds % 1.0) + kind.Beat)) * TurnDegrees;
                float beat = 0.5f - 0.5f * Mathf.Cos(2 * Mathf.PI * (float)((FlowClock.Seconds * m.Beats + kind.Beat) % 1.0));
                Transform place = s.Renderer.transform;
                place.SetPositionAndRotation(s.Place, eye * Quaternion.Euler(0, turn, 0));
                place.localScale = new Vector3(s.Radius * (1 - m.FoldX * beat), s.Radius * (1 - m.FoldY * beat), s.Radius);
                bool keep = kind.Now.HasValue && Highlighter.HasHighlight && (PointedAt(kind.Now.Value.EndedBy) || PointedAt(kind.Now.Value.Beside));
                s.Material.SetFloat(KeepId, keep ? 1 : 0);
                if (kind.Now?.Name != null) kind.Now.Value.Name.Undimmed = keep;
                if (kind.Now?.Name != null) named |= Name(kind, rig);
            }

            if (named) life.NamesMoved(ctx);
        }

        static readonly int KeepId = Shader.PropertyToID("_Keep");

        static bool PointedAt(IdRange ids) => !ids.IsEmpty && Highlighter.IsHighlighted(ids);

        /// <summary>A figure's name keeps beside it as the camera moves; true when it had to follow.</summary>
        static bool Name(Kind kind, CameraRig rig)
        {
            LabelSpec name = kind.Now.Value.Name;
            int side = kind.Now.Value.Side;
            float r = kind.Standing.OnScreen(rig, out Vector2 at);
            return Standing.Beside(name, side, at + side switch
            {
                1 => new Vector2(kind.Max.x * r + NameGapPx, 0),
                2 => new Vector2(kind.Min.x * r - NameGapPx, 0),
                3 => new Vector2(0, kind.Max.y * r + NameGapPx + 0.5f * name.SizePx),
                _ => new Vector2(0, kind.Min.y * r - NameGapPx - 0.5f * name.SizePx)
            });
        }
    }
}
