using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Laws;
using Why.UI;

namespace Why.Causes
{
    /// <summary>
    /// The chain of causes, in the empty inside of the path: each turning point is a light on the time axis in its tier's
    /// colour, and from cause to effect an arc leaps through the inside, deeper the longer the time between - across the
    /// clock's face, beside the human branch, and under the axis where a view unrolls time. At rest only the main chain is
    /// lit, with one light running along it from the Big Bang to now; touching a turning point lights its own causes and
    /// effects instead (<see cref="Touched"/>), and the links a walk has taken stay lit (<see cref="Walked"/>).
    ///
    /// The arcs are one mesh in world space, written again only while the camera or the warp moves or something fades; the
    /// lights run in the shader (Why/Cause).
    /// </summary>
    public sealed partial class CausesLayer : GraphLayer
    {
        /// <summary>The layer of the scene shown.</summary>
        public static CausesLayer Current { get; private set; }

        public CauseWeb Web { get; private set; }

        /// <summary>The turning point under the pointer, or null.</summary>
        public TurningPoint Hovered { get; private set; }

        /// <summary>The turning point the card is open on, or null (<see cref="Select"/>).</summary>
        public TurningPoint Selected { get; private set; }

        /// <summary>Raised when <see cref="Selected"/> changes.</summary>
        public event Action<TurningPoint> SelectedChanged;

        /// <summary>The turning point whose causes and effects are lit.</summary>
        public TurningPoint Touched => Hovered ?? Selected;

        /// <summary>The link the pointer is on in the card, or null: its arc stands out.</summary>
        public CauseLink Pointed
        {
            get => pointed;
            set
            {
                if (pointed == value) return;
                pointed = value;
                dirty = true;
            }
        }

        CauseLink pointed;

        /// <summary>The turning point the light on the chain reached last; null while no light runs.</summary>
        public TurningPoint LightOn => route.Count == 0 || Touched != null || litTo < Web.Chain.Count ? null
            : lightRest > 0 ? route[route.Count - 1].To : route[Mathf.Min(lightArc, route.Count - 1)].From;

        /// <summary>How far the light has gone from there toward the next (0..1); at the end of the chain, how much of its rest is over.</summary>
        public float LightAway => lightRest > 0 ? 1 - lightRest / RestSeconds : lightAt;

        /// <summary>The links a walk has taken.</summary>
        public readonly HashSet<CauseLink> Walked = new HashSet<CauseLink>();

        /// <summary>True once a walk has drawn the whole main chain: then every link of it shows, instead of arcs that stand for several.</summary>
        public bool WholeWalked { get; set; }

        /// <summary>How present the layer is (0: a tour runs, the graph is growing or the frontier is shown).</summary>
        public float Shown { get; private set; }

        public override int Order => 24;

        public override IEnumerable<string> RequiredTexts => new[] { CauseWeb.DataPath };

        const int MaxArcs = 48, MaxSegments = 44, MaxSentences = 8, MaxBeside = 3;

        /// <summary>An arc shorter than this, or hanging less far under its ends, carries no sentence (px at 1080p): it would lie on the dates.</summary>
        const float LeastSentenceArc = 200f, LeastSentenceDrop = 56f;

        /// <summary>A sentence stands on its arc; under one shorter than this, which it would cover (px at 1080p).</summary>
        const float SentenceOnArc = 400f;

        /// <summary>Closest the chain's points stand on screen before the lesser of two is left out (px at 1080p): on the clock and unrolled.</summary>
        const float GapClock = 18f, GapUnrolled = 40f;

        /// <summary>How deep an arc leaps for its width, and at most, where the path is a clock (world units).</summary>
        const float SlopeClock = 0.3f, DeepestClock = 1.2f;

        /// <summary>The same for an arc under an unrolled axis; there the room on screen is the most (<see cref="room"/>).</summary>
        const float SlopeUnrolled = 0.34f;

        /// <summary>What the arcs keep clear at the foot of the screen (canvas units): the key and the views' bar.</summary>
        const float FootLandscape = 132f;

        /// <summary>The same on a portrait screen whose view lays time across it.</summary>
        const float FootPortrait = 215f;

        /// <summary>The same in the card's own views, where a portrait screen's card lies across the foot (<see cref="CausePanel"/>).</summary>
        public float LensFoot { get; set; } = FootLandscape;

        const float RestAlpha = 0.62f, RestAlphaClock = 0.8f, DimAlpha = 0.13f, LitAlpha = 1f;

        /// <summary>With less room than this under the axis (px at 1080p) the chain's arcs would lie on the dates: they stay away.</summary>
        const float LeastRoom = 58f;

        /// <summary>Seconds the light takes over an arc: a start and a share of its length (px at 1080p); on the clock it leaves time to read each name.</summary>
        const float ArcSeconds = 0.42f, SecondsPerPx = 0.0021f, LongestArcSeconds = 1.5f, ClockArcSeconds = 1.05f, RestSeconds = 2.2f;

        struct Dot
        {
            public Vector3 World;
            public Vector2 Screen;
            public float S, Fade, Alpha, Want, Size, WantSize, Place;
            public bool InView, Kept;
        }

        sealed class Arc
        {
            public TurningPoint From, To;
            public float Alpha, Want, Width, WantWidth, Place, Length, Drop;
            public int Role;
            public bool Used;

            /// <summary>Its lowest point, in the world and on screen (pixels from the bottom left).</summary>
            public Vector3 Low;
            public Vector2 LowAt;

            /// <summary>Its way over the screen as it was last drawn, from cause to effect: what stands beside it keeps off it.</summary>
            public readonly List<Vector2> Way = new List<Vector2>(MaxSegments + 1);

            /// <summary>The law of the book that carries it, once sought.</summary>
            public Law Law;
            public bool Sought;
        }

        GraphRoot root;
        Dot[] dots;
        readonly List<Arc> arcs = new List<Arc>();
        readonly Stack<Arc> spare = new Stack<Arc>();
        readonly List<Arc> route = new List<Arc>();
        readonly List<TurningPoint> kept = new List<TurningPoint>(), beside = new List<TurningPoint>();
        TurningPoint[] chainByRank;

        // the group of labels shown: names, the lit arcs' sentences, and what each stands for
        readonly List<LabelSpec> labels = new List<LabelSpec>();
        readonly List<TurningPoint> labelPoints = new List<TurningPoint>();
        readonly List<(LabelSpec label, Arc arc, Vector2 half)> sentences = new List<(LabelSpec, Arc, Vector2)>();
        int shownHash;

        // a press on a light, for a click (a finger touches without hovering first)
        TurningPoint pressed;
        Vector2 pressedAt;

        Mesh mesh;
        MeshRenderer view;
        Material material;
        Vector3[] pos, prev, next;
        Vector4[] a, b;
        Color[] col;
        ushort[] tris;

        /// <summary>Pieces an arc is drawn in at most.</summary>
        int segments = MaxSegments;

        int warpVersion = -1, camVersion = -1, screenVersion = -1;
        bool dirty = true, labelsDirty = true;
        readonly float[] room = { 2f, 2f, 2f, 2f, 2f }, roomWant = { 2f, 2f, 2f, 2f, 2f };
        bool cramped;

        // how steeply the view looks down (radians): the arcs under an unrolled axis hang in a plane that faces it
        float tilt = Mathf.PI * 0.5f, tiltWant = Mathf.PI * 0.5f;

        // the light on the chain: the arc of the route it is on, how far along it, and its rest at the end
        int lightArc;
        float lightAt, lightRest;

        // the main chain lights up once, from the Big Bang on (chain steps)
        float litTo;
        float beat;
        TurningPoint beatOf;

        static readonly int HeadId = Shader.PropertyToID("_CauseHead");
        static readonly int BeatId = Shader.PropertyToID("_CauseBeat");
        static readonly Comparison<TurningPoint> ByTime = (x, y) => x.Index.CompareTo(y.Index);

        public override void Prepare(GraphContext ctx)
        {
            Web = CauseWeb.Parse(ctx.Text(CauseWeb.DataPath) ?? "", ctx.NowYear);
            chainByRank = Web.Chain.ToArray();
            Array.Sort(chainByRank, (x, y) => x.Rank != y.Rank ? x.Rank.CompareTo(y.Rank) : x.Index.CompareTo(y.Index));
            dots = new Dot[Web.Points.Count];
        }

        public override void Upload(GraphContext ctx)
        {
            if (Web == null) return; // without causes.json there is no chain, and the rest of the graph goes on
            Current = this;
            root = GraphRoot.Instance;
            if (SystemInfo.deviceType == DeviceType.Handheld) segments = MaxSegments / 3;
            int arcVerts = MaxArcs * (MaxSegments + 1) * 2, verts = arcVerts + Web.Points.Count * 4;
            pos = new Vector3[verts];
            prev = new Vector3[verts];
            next = new Vector3[verts];
            a = new Vector4[verts];
            b = new Vector4[verts];
            col = new Color[verts];
            tris = new ushort[MaxArcs * MaxSegments * 6 + Web.Points.Count * 6];
            mesh = new Mesh { name = "Causes", indexFormat = IndexFormat.UInt16 };
            mesh.MarkDynamic();
            material = new Material(Shader.Find("Why/Cause")) { renderQueue = GraphMaterials.QueueOverlay };
            view = AddMesh("Causes", mesh, material);
            view.enabled = false;
            MakeFormulas();
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
            if (mesh != null) Destroy(mesh);
            if (material != null) Destroy(material);
            DropFormulas();
        }

        /// <summary>Opens the card on a turning point (null closes it).</summary>
        public void Select(TurningPoint p)
        {
            if (Selected == p) return;
            Selected = p;
            dirty = labelsDirty = true;
            SelectedChanged?.Invoke(p);
        }

        /// <summary>Where a turning point's light stands on screen (pixels from the bottom left).</summary>
        public Vector2 ScreenOf(TurningPoint p) => dots[p.Index].Screen;

        /// <summary>Something the layer draws by changed from outside (the walked links).</summary>
        public void Refresh() => dirty = labelsDirty = true;

        public override void OnFocus(ViewPreset preset)
        {
            if (preset == null || preset.Polar) return;
            MeasureRoom(preset);
        }

        /// <summary>
        /// How deep an arc may hang at five places along the view's window: its lowest point stays above the panels at the
        /// foot of the screen (landscape), or right of the screen's left edge where a portrait view runs time up the screen.
        /// </summary>
        void MeasureRoom(ViewPreset preset)
        {
            WarpState w = preset.Warp();
            CameraPose pose = preset.Pose();
            Quaternion toView = Quaternion.Inverse(Quaternion.Euler(pose.Pitch, pose.Yaw, 0));
            Vector3 eye = pose.Target - Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * Vector3.forward * pose.Distance;
            float tan = Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad), aspect = Mathf.Max(ScreenLayout.Aspect, 0.1f);
            // most portrait views run time up the screen
            bool lens = preset.FixedTarget.HasValue, up = ScreenLayout.IsPortrait && !lens && preset.Portrait == PortraitFraming.Turn;
            tiltWant = up ? Mathf.PI * 0.5f : Mathf.Clamp(pose.Pitch, 5, 90) * Mathf.Deg2Rad;
            float keep = lens ? LensFoot : ScreenLayout.IsPortrait ? FootPortrait : FootLandscape;
            float foot = up ? -0.98f : -1f + 2f * keep / UiFactory.CanvasSize.y;
            for (int k = 0; k < room.Length; k++)
            {
                double s = (k / (room.Length - 1.0) - 0.5) * 2 * w.FadeHalfLength * 0.8;
                float u = ArcAt(s, w);
                Vector3 at = GraphWarp.ToWorld(u, 0, 0, w), hang = Hang(-GraphWarp.NormalAt(u, w), tiltWant, 1);
                float deep = 0.2f;
                Vector2 axis = default, low = default;
                for (float t = 0; t < 6f; t += 0.05f)
                {
                    Vector3 v = toView * (at + hang * t - eye);
                    if (v.z <= 0.01f) break;
                    Vector2 ndc = new Vector2(v.x / (v.z * tan * aspect), v.y / (v.z * tan));
                    if (t == 0) axis = low = ndc;
                    if (ndc.y < foot || up && ndc.x < -0.95f) break;
                    low = ndc;
                    deep = Mathf.Max(t, 0.2f);
                }

                roomWant[k] = deep;
                if (k == room.Length / 2) cramped = !up && (axis.y - low.y) * 540f < LeastRoom;
            }
        }

        /// <summary>The time on the path that stands this far along an unrolled axis from the view's focus (world units).</summary>
        static float ArcAt(double s, WarpState w)
        {
            double ya = Math.Exp(Math.Log(w.FocusYearsAgo + w.LogOffset) - s / w.KLin) - w.LogOffset;
            return Mathf.Max(DeepTime.Arc(Math.Max(ya, 0)), DeepTime.NowArc);
        }

        /// <summary>
        /// The way an arc leaps: over the clock's face; under an unrolled axis down the screen, however flat the view looks over
        /// the ground (in portrait, where time runs up the screen, along the ground to the side).
        /// </summary>
        static Vector3 Hang(Vector3 inward, float tilt, float unroll) =>
            (inward * Mathf.Lerp(1, Mathf.Sin(tilt), unroll) - Vector3.up * (Mathf.Cos(tilt) * unroll)).normalized;

        // ------------------------------------------------------------------ every frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (view == null) return;
            float dt = GraphTime.Delta;
            bool show = !root.TourActive && !GraphReveal.On && !AtFrontier(rig) && root.CurrentPreset?.Id != Laws.RootsFrame.View;
            float shown = Mathf.MoveTowards(Shown, show ? 1 : 0, dt * (show ? 1.8f : 4f));
            if (shown != Shown)
            {
                Shown = shown;
                dirty = labelsDirty = true;
            }

            if (Shown <= 0)
            {
                if (view.enabled) view.enabled = false;
                if (Hovered != null) Hovered = null;
                if (labelsDirty) Label();
                TickFormulas(rig, dt);
                return;
            }

            bool moved = GraphWarp.Version != warpVersion || rig.Version != camVersion || ScreenLayout.Version != screenVersion;
            if (GraphWarp.Version != warpVersion || dirty) PlaceDots();
            if (moved || dirty) ProjectDots(rig.Cam);
            warpVersion = GraphWarp.Version;
            camVersion = rig.Version;
            screenVersion = ScreenLayout.Version;
            Touch();
            if (litTo < Web.Chain.Count)
            {
                litTo += dt * Web.Chain.Count / 2.2f;
                dirty = true;
            }

            if (moved || dirty) Choose();
            bool easing = Ease(dt);
            if (moved || dirty || easing) Build(rig.Cam);
            RunLight(dt);
            if (labelsDirty) Label();
            else if ((named.Count > 0 || nowName != null) && GraphTime.Now >= nextTwins) HideTwins();
            if (easing || moved) PlaceSentences();
            dirty = false;
            if (!view.enabled) view.enabled = true;
            TickFormulas(rig, dt);
        }

        /// <summary>The frontier has the screen: the clock's names are put away for it, or the camera is near in its own view.</summary>
        bool AtFrontier(CameraRig rig) =>
            root.Labels.DataLabelsHidden || root.CurrentPreset != null && root.CurrentPreset.Id == "frontier" && rig.Pose.Distance < 22;

        void PlaceDots()
        {
            WarpState w = GraphWarp.Current;
            for (int i = 0; i < dots.Length; i++)
            {
                float u = Web.Points[i].Arc;
                dots[i].World = GraphWarp.ToWorld(u, 0, 0);
                dots[i].S = GraphWarp.UnrolledS(u, w);
                dots[i].Fade = GraphWarp.FocusFade(u, w);
            }
        }

        void ProjectDots(Camera cam)
        {
            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            float w = cam.pixelWidth, h = cam.pixelHeight, half = GraphWarp.Current.FadeHalfLength * 1.03f;
            bool unrolled = GraphWarp.Current.Unroll > 0.5f;
            for (int i = 0; i < dots.Length; i++)
            {
                bool ahead = Screen(m, dots[i].World, w, h, out Vector2 at);
                dots[i].Screen = at;
                dots[i].InView = ahead && at.x > 4 && at.x < w - 4 && at.y > 4 && at.y < h - 4 && (!unrolled || Mathf.Abs(dots[i].S) <= half);
            }
        }

        static bool Screen(in Matrix4x4 m, Vector3 p, float w, float h, out Vector2 at)
        {
            float cw = m.m30 * p.x + m.m31 * p.y + m.m32 * p.z + m.m33;
            bool ahead = cw > 1e-3f;
            cw = Mathf.Max(cw, 1e-3f);
            at = new Vector2((m.m00 * p.x + m.m01 * p.y + m.m02 * p.z + m.m03) / cw * 0.5f * w + 0.5f * w,
                (m.m10 * p.x + m.m11 * p.y + m.m12 * p.z + m.m13) / cw * 0.5f * h + 0.5f * h);
            return ahead;
        }

        /// <summary>The turning point under the pointer: its light, or its name.</summary>
        void Touch()
        {
            TurningPoint under = null;
            if (PointerInput.Available && !HudKit.PointerOverUi())
            {
                Vector2 p = PointerInput.Position;
                float near = 15f * ScreenLayout.UiScale;
                float best = near * near;
                for (int i = 0; i < dots.Length; i++)
                {
                    if (!dots[i].InView || dots[i].Want <= 0.02f) continue;
                    float d = (dots[i].Screen - p).sqrMagnitude;
                    if (d >= best) continue;
                    best = d;
                    under = Web.Points[i];
                }

                LabelSpec label = under == null ? root.Labels.Hovered : null;
                for (int i = 0; i < labels.Count && label != null; i++)
                {
                    if (labels[i] == label) under = labelPoints[i];
                }
            }

            Click(under);
            if (under == Hovered) return;
            Hovered = under;
            dirty = labelsDirty = true;
        }

        /// <summary>A press and release on the same light opens its card.</summary>
        void Click(TurningPoint under)
        {
            if (!PointerInput.Available) return;
            if (PointerInput.PressedThisFrame)
            {
                pressed = under;
                pressedAt = PointerInput.Position;
            }

            if (!PointerInput.ReleasedThisFrame || pressed == null) return;
            float slop = 6f * ScreenLayout.UiScale;
            if (under == pressed && (PointerInput.Position - pressedAt).sqrMagnitude <= slop * slop) Select(under);
            pressed = null;
        }

        // ------------------------------------------------------------------ what is lit

        /// <summary>Which points and arcs show, and how brightly.</summary>
        void Choose()
        {
            bool unrolled = GraphWarp.Current.Unroll > 0.5f;
            TurningPoint touched = Touched;
            float scale = ScreenLayout.UiScale;
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].Want = unrolled && dots[i].InView ? touched == null ? 0.4f : 0.16f : 0;
                dots[i].WantSize = 2.2f;
                dots[i].Place = -1;
            }

            foreach (Arc arc in arcs)
            {
                arc.Want = 0;
                arc.Role = 0;
                arc.Place = -1;
            }

            // the main chain: its foremost points that stand apart, in time order
            float gap = WholeWalked ? 0 : (unrolled ? GapUnrolled : GapClock) * scale;
            kept.Clear();
            foreach (TurningPoint p in chainByRank)
            {
                ref Dot d = ref dots[p.Index];
                bool free = d.InView;
                float need = d.Kept ? gap * 0.85f : gap;
                for (int k = 0; k < kept.Count && free; k++) free = (dots[kept[k].Index].Screen - d.Screen).sqrMagnitude >= need * need;
                d.Kept = free;
                if (free) kept.Add(p);
            }

            kept.Sort(ByTime);
            Beside(unrolled && touched == null && kept.Count < 2);

            // the names go with what is in view: written again when that changes
            int hash = unrolled ? 17 : 19;
            foreach (TurningPoint p in kept) hash = hash * 31 + p.Index * 4 + Edge(p);
            foreach (TurningPoint p in beside) hash = hash * 37 + p.Index * 4 + Edge(p);
            if (touched != null)
            {
                hash = hash * 31 + Edge(touched);
                foreach (CauseLink l in touched.Causes) hash = hash * 5 + Edge(l.From);
                foreach (CauseLink l in touched.Effects) hash = hash * 5 + Edge(l.To);
            }

            if (hash != shownHash)
            {
                shownHash = hash;
                labelsDirty = true;
            }

            float onChain = LightStep();
            Arc on = route.Count > 0 ? route[Mathf.Min(lightArc, route.Count - 1)] : null;
            route.Clear();
            float rest = unrolled && cramped ? 0 : touched != null ? DimAlpha : unrolled ? RestAlpha : RestAlphaClock;
            if (kept.Count > 0)
            {
                // where a view shows a stretch of time the chain comes in from the past and goes on toward now
                TurningPoint first = kept[0], last = kept[kept.Count - 1];
                if (unrolled && first.Step > 0) Chain(Web.Chain[first.Step - 1], first, rest);
                for (int k = 0; k < kept.Count; k++)
                {
                    TurningPoint p = kept[k];
                    ref Dot d = ref dots[p.Index];
                    d.Want = p.Step <= litTo ? touched == null ? 1 : 0.3f : 0;
                    d.WantSize = 3.4f;
                    if (k + 1 < kept.Count) Chain(p, kept[k + 1], rest);
                }

                if (unrolled && last.Step < Web.Chain.Count - 1) Chain(last, Web.Chain[last.Step + 1], rest);
            }

            foreach (TurningPoint p in beside)
            {
                foreach (CauseLink l in p.Causes) Branch(l, rest);
                foreach (CauseLink l in p.Effects) Branch(l, rest);
            }

            // the line the viewer has walked stays; on the clock it steps back while a turning point is touched
            bool back = !unrolled && touched != null;
            foreach (CauseLink l in Walked) Light(l, unrolled ? 0.9f : back ? 0.3f : 1.3f, unrolled ? 2.2f : back ? 1.7f : 2.8f, 0, back ? 0.35f : 1);
            if (touched != null)
            {
                // while the card of a law stands, the link it is at work on stands out as under the pointer
                CauseLink stress = pointed ?? Carrier(touched, LawDesk.Shown);
                foreach (CauseLink l in touched.Causes) Light(l, stress == null || stress == l ? LitAlpha : 0.4f, stress == l ? 3f : 2.2f, 1);
                foreach (CauseLink l in touched.Effects) Light(l, stress == null || stress == l ? LitAlpha : 0.4f, stress == l ? 3f : 2.2f, 2);
                dots[touched.Index].Want = 1;
                dots[touched.Index].WantSize = 5.2f;
            }

            // the pointer is on a law's name somewhere: the arc where it works stands out
            Law lit = touched == null ? LawDesk.Pointed : null;
            if (lit != null)
            {
                foreach (Arc arc in route)
                {
                    if (!Carries(arc, lit)) continue;
                    arc.Want = LitAlpha;
                    arc.WantWidth = 3f;
                }

                // and the arcs beside the chain that carry it: many a law works only there
                LawBook book = LawDesk.Book;
                foreach (TurningPoint p in Web.Points)
                {
                    foreach (CauseLink l in p.Causes)
                    {
                        if (book != null && book.Between(l.From.Id, l.To.Id) == lit && (dots[l.From.Index].InView || dots[l.To.Index].InView)) Light(l, LitAlpha, 3f, 0);
                    }
                }
            }

            int still = on != null ? route.IndexOf(on) : -1;
            if (still >= 0) lightArc = still;
            else FindLight(onChain);
        }

        /// <summary>
        /// A view of an event the main chain passes by (the asteroid, the Great Dying) shows that event's own links: the
        /// turning points beside the chain in view, the ones nearest the middle first.
        /// </summary>
        void Beside(bool wanted)
        {
            beside.Clear();
            if (!wanted) return;
            for (int n = 0; n < MaxBeside; n++)
            {
                TurningPoint best = null;
                foreach (TurningPoint p in Web.Points)
                {
                    if (p.Step >= 0 || !dots[p.Index].InView || p.Causes.Count + p.Effects.Count == 0 || beside.Contains(p)) continue;
                    if (best == null || Mathf.Abs(dots[p.Index].S) < Mathf.Abs(dots[best.Index].S)) best = p;
                }

                if (best == null) break;
                beside.Add(best);
            }

            beside.Sort(ByTime);
        }

        /// <summary>A link beside the main chain, lit at rest; the light runs over it as well.</summary>
        void Branch(CauseLink l, float want)
        {
            Arc arc = Find(l.From, l.To);
            if (arc == null || route.Contains(arc)) return;
            arc.Want = Mathf.Max(arc.Want, want);
            arc.WantWidth = 1.7f;
            route.Add(arc);
            LightDot(l.From);
            LightDot(l.To);
        }

        /// <summary>Where the light is on the main chain, in its steps (the arcs shown may stand for several).</summary>
        float LightStep()
        {
            if (route.Count == 0) return 0;
            Arc arc = route[Mathf.Min(lightArc, route.Count - 1)];
            return Mathf.Lerp(arc.From.Step, arc.To.Step, lightAt);
        }

        /// <summary>Puts the light back where it was on the chain after the arcs shown changed; out of view it starts again.</summary>
        void FindLight(float step)
        {
            for (int i = 0; i < route.Count; i++)
            {
                float from = route[i].From.Step, to = route[i].To.Step;
                if (step < from || step > to) continue;
                lightArc = i;
                lightAt = Mathf.Clamp01((step - from) / Mathf.Max(to - from, 1e-3f));
                return;
            }

            lightArc = 0;
            lightAt = 0;
        }

        /// <summary>An arc of the main chain, which may stand for several of its links where they are too close to tell apart.</summary>
        void Chain(TurningPoint from, TurningPoint to, float want)
        {
            Arc arc = Find(from, to);
            if (arc == null) return;
            arc.Want = Mathf.Max(arc.Want, to.Step <= litTo ? want : 0);
            arc.WantWidth = 1.7f;
            route.Add(arc);
        }

        void Light(CauseLink l, float want, float width, int role, float ends = 1)
        {
            Arc arc = Find(l.From, l.To);
            if (arc == null) return;
            arc.Want = Mathf.Max(arc.Want, want);
            arc.WantWidth = width;
            arc.Role = role;
            LightDot(l.From, ends);
            LightDot(l.To, ends);
        }

        void LightDot(TurningPoint p, float want = 1)
        {
            ref Dot d = ref dots[p.Index];
            d.Want = Mathf.Max(d.Want, want);
            d.WantSize = Mathf.Max(d.WantSize, 3.4f);
        }

        Arc Find(TurningPoint from, TurningPoint to)
        {
            foreach (Arc arc in arcs)
            {
                if (arc.From == from && arc.To == to) return arc;
            }

            if (arcs.Count >= MaxArcs) return null;
            Arc made = spare.Count > 0 ? spare.Pop() : new Arc();
            made.From = from;
            made.To = to;
            made.Alpha = 0;
            made.Want = 0;
            made.Width = 1.7f;
            made.Role = 0;
            made.Place = -1;
            made.Law = null;
            made.Sought = false;
            arcs.Add(made);
            return made;
        }

        bool Ease(float dt)
        {
            bool easing = false;
            for (int i = 0; i < dots.Length; i++)
            {
                float alpha = Mathf.MoveTowards(dots[i].Alpha, dots[i].Want, dt * 4.5f);
                float size = Mathf.MoveTowards(dots[i].Size, dots[i].WantSize, dt * 18f);
                easing |= alpha != dots[i].Alpha || size != dots[i].Size && alpha > 0;
                dots[i].Alpha = alpha;
                dots[i].Size = size;
            }

            for (int i = arcs.Count - 1; i >= 0; i--)
            {
                Arc arc = arcs[i];
                float alpha = Mathf.MoveTowards(arc.Alpha, arc.Want, dt * 4f);
                float width = Mathf.MoveTowards(arc.Width, arc.WantWidth, dt * 6f);
                easing |= alpha != arc.Alpha || width != arc.Width;
                arc.Alpha = alpha;
                arc.Width = width;
                if (alpha > 0 || arc.Want > 0) continue;
                arcs.RemoveAt(i);
                spare.Push(arc);
            }

            float glide = 1 - Mathf.Exp(-3.2f * dt);
            if (Mathf.Abs(tilt - tiltWant) > 1e-3f)
            {
                tilt = Mathf.Lerp(tilt, tiltWant, glide);
                easing = true;
            }

            for (int k = 0; k < room.Length; k++)
            {
                if (Mathf.Abs(room[k] - roomWant[k]) < 1e-3f) continue;
                room[k] = Mathf.Lerp(room[k], roomWant[k], glide);
                easing = true;
            }

            return easing;
        }

        // ------------------------------------------------------------------ the mesh

        /// <summary>The tiers' colours at equal strength to the eye: green reads twice as bright as red.</summary>
        static Color Hue(GraphLevel level) =>
            GraphStyle.Level(level) * (level == GraphLevel.Matter ? 1.7f : level == GraphLevel.Life ? 0.95f : 1.5f);

        void Build(Camera cam)
        {
            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            float w = cam.pixelWidth, h = cam.pixelHeight;
            float unroll = Mathf.Clamp01(GraphWarp.Current.Unroll);
            int v = 0, t = 0;

            float place = 0;
            for (int k = 0; k < route.Count; k++)
            {
                Arc arc = route[k];
                arc.Place = place;
                dots[arc.From.Index].Place = place;
                BuildArc(arc, m, w, h, unroll, ref v, ref t);
                place += arc.Length;
                dots[arc.To.Index].Place = place;
            }

            foreach (Arc arc in arcs)
            {
                if (arc.Place < 0) BuildArc(arc, m, w, h, unroll, ref v, ref t);
            }

            for (int i = 0; i < dots.Length; i++)
            {
                float alpha = dots[i].Alpha * dots[i].Fade * Shown;
                if (alpha <= 0.004f) continue;
                Color c = Hue(Web.Points[i].Level);
                c.a = alpha;
                Vector4 along = new Vector4(0, 0, dots[i].Place, Web.Points[i] == Touched ? 3 : 0);
                for (int k = 0; k < 4; k++)
                {
                    pos[v + k] = prev[v + k] = next[v + k] = dots[i].World;
                    a[v + k] = new Vector4(k == 0 || k == 3 ? -1 : 1, dots[i].Size, 1, k < 2 ? -1 : 1);
                    b[v + k] = along;
                    col[v + k] = c;
                }

                tris[t++] = (ushort)v;
                tris[t++] = (ushort)(v + 2);
                tris[t++] = (ushort)(v + 1);
                tris[t++] = (ushort)v;
                tris[t++] = (ushort)(v + 3);
                tris[t++] = (ushort)(v + 2);
                v += 4;
            }

            mesh.Clear(true);
            mesh.SetVertices(pos, 0, v);
            mesh.SetUVs(0, prev, 0, v);
            mesh.SetUVs(1, next, 0, v);
            mesh.SetUVs(2, a, 0, v);
            mesh.SetUVs(3, b, 0, v);
            mesh.SetColors(col, 0, v);
            mesh.SetIndices(tris, 0, t, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e4f);
        }

        /// <summary>How far under its chord an arc hangs on the screen at the most (pixels); in perspective not always halfway.</summary>
        static float Below(in Matrix4x4 m, Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float w, float h, Vector2 s0, Vector2 s3)
        {
            Vector2 chord = s3 - s0, down = new Vector2(chord.y, -chord.x).normalized;
            if (down.y > 0) down = -down;
            float most = 0;
            for (int i = 1; i < 8; i++)
            {
                Screen(m, Bezier(p0, p1, p2, p3, i / 8f), w, h, out Vector2 at);
                // straight down the picture, as the eye measures it
                float under = down.y < -0.1f ? Vector2.Dot(at - s0, down) / -down.y : 0;
                most = Mathf.Max(most, under);
            }

            return most;
        }

        /// <summary>
        /// One arc: a leap from cause to effect through the inside, as deep as its width asks for and the place allows. Its
        /// hue is the cause's until halfway, then the effect's.
        /// </summary>
        void BuildArc(Arc arc, in Matrix4x4 m, float w, float h, float unroll, ref int v, ref int t)
        {
            Dot from = dots[arc.From.Index], to = dots[arc.To.Index];
            Vector3 p0 = from.World, p3 = to.World, chord = p3 - p0;
            float width = chord.magnitude;
            Vector3 inward = -(GraphWarp.NormalAt(arc.From.Arc, GraphWarp.Current) + GraphWarp.NormalAt(arc.To.Arc, GraphWarp.Current));
            inward = Hang(inward.sqrMagnitude > 1e-6f ? inward.normalized : -p0.normalized, tilt, unroll);
            float most = Mathf.Lerp(DeepestClock, RoomAt(0.5f * (from.S + to.S)), unroll);
            float slope = Mathf.Lerp(SlopeClock, SlopeUnrolled, unroll);
            // on the clock a short leap stays flat, so that neighbours do not turn into beads
            float asked = slope * width + 0.06f * (1 - unroll) * width * width;
            float deep = most * (1 - Mathf.Exp(-asked / Mathf.Max(most, 1e-3f)));
            Vector3 p1 = p0 + chord * 0.2f + inward * (deep / 0.75f), p2 = p3 - chord * 0.2f + inward * (deep / 0.75f);

            Screen(m, p0, w, h, out Vector2 s0);
            Screen(m, p3, w, h, out Vector2 s3);
            int n = Mathf.Clamp(Mathf.CeilToInt((s3 - s0).magnitude / (12f * ScreenLayout.UiScale)) + 8, 8, segments);
            arc.Low = 0.125f * (p0 + p3) + 0.375f * (p1 + p2);
            Screen(m, arc.Low, w, h, out arc.LowAt);
            arc.Drop = (0.5f * (s0 + s3) - arc.LowAt).magnitude;
            // close by, in the views of space, a leap stays within a tenth of the picture below the line: deeper it is a curve from nowhere
            if (unroll > 0.5f && GraphRoot.Instance.CurrentPreset?.Id is "cosmos" or "stars" or "earth" && Below(m, p0, p1, p2, p3, w, h, s0, s3) is float below && below > 0.1f * h)
            {
                float within = 0.1f * h / below;
                p1 = Vector3.Lerp(p0 + chord * 0.2f, p1, within);
                p2 = Vector3.Lerp(p3 - chord * 0.2f, p2, within);
                arc.Low = 0.125f * (p0 + p3) + 0.375f * (p1 + p2);
                Screen(m, arc.Low, w, h, out arc.LowAt);
                arc.Drop = (0.5f * (s0 + s3) - arc.LowAt).magnitude;
            }

            if (arc.Alpha * Shown <= 0.004f && arc.Place < 0) return;
            Color c0 = Hue(arc.From.Level), c3 = Hue(arc.To.Level);
            bool crossing = arc.From.Level != arc.To.Level;
            WarpState warp = GraphWarp.Current;
            int start = v;
            arc.Way.Clear();
            float along = 0;
            Vector2 last = s0;
            Vector3 before = p0, here = p0;
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n;
                Vector3 after = i < n ? Bezier(p0, p1, p2, p3, (i + 1) / (float)n) : p3;
                Screen(m, here, w, h, out Vector2 at);
                arc.Way.Add(at);
                along += (at - last).magnitude;
                last = at;
                float fade = 1;
                if (warp.FadeAmount > 0)
                {
                    float s = Mathf.Abs(Mathf.LerpUnclamped(from.S, to.S, k));
                    float out01 = Mathf.Clamp01((s - warp.FadeHalfLength * 0.94f) / (0.35f * warp.FadeSoftness));
                    fade = 1 - warp.FadeAmount * out01;
                }

                Color c = crossing ? Color.LerpUnclamped(c0, c3, Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.38f) / 0.24f))) : c0;
                // it gathers light on the way from cause to effect, so a still frame says which way it leads
                c.a = arc.Alpha * fade * Shown * Mathf.Lerp(0.42f, 1.12f, k * k * (3 - 2 * k));
                for (int side = 0; side < 2; side++)
                {
                    pos[v] = here;
                    prev[v] = before;
                    next[v] = after;
                    a[v] = new Vector4(side == 0 ? -1 : 1, arc.Width, 0, 0);
                    b[v] = new Vector4(along, 0, arc.Place, arc.Role);
                    col[v] = c;
                    v++;
                }

                if (i < n)
                {
                    int q = v - 2;
                    tris[t++] = (ushort)q;
                    tris[t++] = (ushort)(q + 1);
                    tris[t++] = (ushort)(q + 2);
                    tris[t++] = (ushort)(q + 1);
                    tris[t++] = (ushort)(q + 3);
                    tris[t++] = (ushort)(q + 2);
                }

                before = here;
                here = after;
            }

            arc.Length = along;
            for (int i = start; i < v; i++) b[i].y = along;
        }

        static Vector3 Bezier(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float t)
        {
            float q = 1 - t;
            return q * q * q * p0 + 3 * q * q * t * p1 + 3 * q * t * t * p2 + t * t * t * p3;
        }

        float RoomAt(float s)
        {
            float x = Mathf.Clamp01(s / Mathf.Max(GraphWarp.Current.FadeHalfLength * 1.6f, 1e-3f) + 0.5f) * (room.Length - 1);
            int k = Mathf.Min((int)x, room.Length - 2);
            return Mathf.Lerp(room[k], room[k + 1], x - k);
        }

        // ------------------------------------------------------------------ the lights

        /// <summary>The light on the chain runs from cause to effect and starts again; a touched point beats: in from its causes, out to its effects.</summary>
        void RunLight(float dt)
        {
            float scale = ScreenLayout.UiScale;
            float strength = Touched == null && litTo >= Web.Chain.Count ? 1 : 0;
            if (route.Count > 0)
            {
                if (lightArc >= route.Count) lightArc = 0;
                if (lightRest > 0)
                {
                    lightRest -= dt;
                    if (lightRest <= 0) lightArc = 0;
                }
                else
                {
                    float seconds = GraphWarp.Current.Unroll < 0.5f ? ClockArcSeconds
                        : Mathf.Min(ArcSeconds + route[lightArc].Length / scale * SecondsPerPx, LongestArcSeconds);
                    lightAt += dt / seconds;
                    if (lightAt >= 1)
                    {
                        lightAt = 0;
                        if (++lightArc >= route.Count)
                        {
                            lightRest = RestSeconds;
                            lightArc = route.Count - 1;
                            lightAt = 1;
                        }
                    }
                }

                Arc arc = route[Mathf.Min(lightArc, route.Count - 1)];
                float eased = Mathf.Lerp(lightAt, Mathf.SmoothStep(0, 1, lightAt), 0.6f);
                float head = arc.Place + eased * arc.Length + (lightRest > 0 ? (RestSeconds - lightRest) * 160f * scale : 0);
                if (lightRest <= 0 && lightAt >= 1) lightAt = 0;
                material.SetVector(HeadId, new Vector4(head, 46f * scale, strength, scale));
            }

            if (Touched != beatOf)
            {
                beatOf = Touched;
                beat = 0;
            }

            beat = Mathf.Repeat(beat + dt / 2.6f, 1);
            material.SetVector(BeatId, new Vector4(Mathf.Clamp01(beat / 0.4f), Mathf.Clamp01((beat - 0.42f) / 0.42f), Touched != null ? 1 : 0, 0));
        }

        // ------------------------------------------------------------------ names

        // nearly opaque: a bright arc shines through anything less and strikes the words out
        static readonly Color PlateColor = new Color(0.008f, 0.009f, 0.013f, 0.97f);

        // labels of other layers that name the same events, by anchor or name; hidden while a name here says it
        readonly Dictionary<string, List<LabelSpec>> twins = new Dictionary<string, List<LabelSpec>>(StringComparer.Ordinal);
        readonly HashSet<string> named = new HashSet<string>(StringComparer.Ordinal);
        readonly List<(LabelSpec spec, Rect letters, float em)> onScreen = new List<(LabelSpec, Rect, float)>();
        float nextTwins;

        // the post at the end of the path says "Now" itself wherever its top is in view: then the light at its foot is not named
        LabelSpec nowName;
        bool postNamed;

        /// <summary>
        /// The names and sentences that go with what is lit, as one group: the chain's names under the axis where a view
        /// unrolls time; a touched point's with its date, those of its causes and effects, and on each arc between them how
        /// the one led to the other, where there is room.
        /// </summary>
        void Label()
        {
            labelsDirty = false;
            labels.Clear();
            labelPoints.Clear();
            sentences.Clear();
            bool unrolled = GraphWarp.Current.Unroll > 0.5f;
            TurningPoint touched = Touched;
            if (Shown > 0.5f)
            {
                if (touched != null)
                {
                    if (unrolled) AddName(touched, 400); // else the clock's face says it (CausePanel)
                    foreach (CauseLink l in touched.Causes) AddName(l.From, 300 + 10 * l.Need);
                    foreach (CauseLink l in touched.Effects) AddName(l.To, 300 + 10 * l.Need);
                    foreach (CauseLink l in touched.Causes) AddSentence(l);
                    foreach (CauseLink l in touched.Effects) AddSentence(l);
                }
                else if (unrolled)
                {
                    foreach (TurningPoint p in kept) AddName(p, 26 - 0.1f * p.Rank);
                    foreach (TurningPoint p in beside) AddName(p, 45); // over a strand's name, which stands along the strand as well
                    foreach (TurningPoint p in beside)
                    {
                        // the view is about this event: it says at rest what came of it
                        foreach (CauseLink l in p.Causes) AddSentence(l);
                        foreach (CauseLink l in p.Effects) AddSentence(l);
                    }
                }

                if (Hovered != null)
                {
                    // clear letters on the light itself: no other label answers the pointer there, and a click on it is ours
                    TurningPoint p = Hovered;
                    Put(new LabelSpec
                    {
                        Text = "OO", Data = new Vector3(p.Arc, 0, 0), SizePx = 17, Align = TextAlignmentOptions.Center, Color = Color.clear,
                        Priority = 500, OnClick = () => Select(p), Tier = GlanceTier.Pointed
                    }, p);
                }
            }

            named.Clear();
            nowName = null;
            for (int i = 0; i < labelPoints.Count; i++)
            {
                TurningPoint p = labelPoints[i];
                if (p == null) continue;
                if (p == Web.Now && touched != Web.Now)
                {
                    nowName = labels[i];
                    nowName.Hidden = postNamed;
                    continue;
                }

                named.Add(p.Name);
                if (IsEvent(p.Anchor)) named.Add(p.Anchor);
            }

            root.Labels.Replace(this, labels);
            HideTwins();
            PlaceSentences();
        }

        /// <summary>One event, one name: the event labels of the life and matter layers rest while a name here says the same.</summary>
        void HideTwins()
        {
            nextTwins = GraphTime.Now + 0.4f;
            onScreen.Clear();
            root.Labels.Shown(onScreen);
            bool post = false;
            foreach ((LabelSpec spec, Rect _, float _) in onScreen)
            {
                bool isPost = spec.AnchorKey == Axis.TimeAxisLayer.BeaconAnchor || spec.AnchorKey == Axis.TimeAxisLayer.YouAnchor;
                post |= isPost;
                // a name that is no event's may say the same too ("First mammals"); the chain's own are never silenced, nor the name
                // of a thing that stands beside the line (the head of "Homo sapiens" over the event of that name)
                if (!isPost && !IsEvent(spec.AnchorKey) && (labels.Contains(spec) || spec.Fixed)) continue;
                string by = named.Contains(spec.AnchorKey) ? spec.AnchorKey : spec.Text; // the Great Dying is in both layers' data
                if (by == null || !named.Contains(by)) continue;
                if (!twins.TryGetValue(by, out List<LabelSpec> same)) twins[by] = same = new List<LabelSpec>();
                if (!same.Contains(spec)) same.Add(spec);
            }

            if (Touched != Web.Now) postNamed = post;
            if (nowName != null && nowName.Hidden != postNamed)
            {
                nowName.Hidden = postNamed;
                root.Labels.MarkDirty();
            }

            foreach (KeyValuePair<string, List<LabelSpec>> twin in twins)
            {
                bool hide = named.Contains(twin.Key);
                foreach (LabelSpec spec in twin.Value)
                {
                    if (spec.Twin == hide) continue;
                    spec.Twin = hide; // not Hidden, which its own layer sets again every frame
                    root.Labels.MarkDirty();
                }
            }
        }

        static bool IsEvent(string anchor) =>
            anchor != null && (anchor.StartsWith("lifeevent:", StringComparison.Ordinal) || anchor.StartsWith("epoch:", StringComparison.Ordinal));

        void Put(LabelSpec label, TurningPoint p)
        {
            labels.Add(label);
            labelPoints.Add(p);
        }

        /// <summary>Which edge of the screen a name centred on its light would cross: 1 the left, 2 the right, 0 none; 3 out of view.</summary>
        int Edge(TurningPoint p)
        {
            if (!dots[p.Index].InView) return 3;
            float half = NameWidth(p) * 0.5f + 6 * ScreenLayout.LabelScale, x = dots[p.Index].Screen.x;
            return x < half ? 1 : x > root.Rig.Cam.pixelWidth - half ? 2 : 0;
        }

        /// <summary>About how wide a name stands on screen (px).</summary>
        float NameWidth(TurningPoint p) =>
            (p == Touched ? (p.Name.Length + p.When.Length + 2) * 9.2f : p.Name.Length * 7.8f) * ScreenLayout.LabelScale;

        void AddName(TurningPoint p, float priority)
        {
            if (!dots[p.Index].InView || labelPoints.Contains(p)) return;
            bool touched = p == Touched;
            LabelSpec label = new LabelSpec
            {
                Text = touched && p.YearsAgo > 0 ? p.Name + "  <color=#" + UiFactory.Hex(GraphStyle.TextDim) + ">" + p.When + "</color>" : p.Name,
                Data = new Vector3(p.Arc, 0, 0), SizePx = touched ? 18 : 15, Align = TextAlignmentOptions.Center,
                Color = Color.Lerp(Color.white, GraphStyle.Level(p.Level), 0.3f), Plate = PlateColor, Priority = priority, OnClick = () => Select(p),
                Tier = GlanceTier.Pointed
            };
            Vector2 inside = InsideOnScreen(p);
            bool clock = GraphWarp.Current.Unroll < 0.5f && p.YearsAgo > GraphWarp.BasePath.HandoffYearsAgo;
            if (clock && Mathf.Abs(inside.x) < 0.6f)
            {
                // over or under the clock's ring: its face says what is touched
                float up = -Mathf.Sign(inside.y);
                label.PixelOffset = new Vector2(0, 22 * up);
                label.Fallbacks = new[] { new Vector2(0, 44 * up), new Vector2(0, 66 * up), new Vector2(0, 88 * up) };
            }
            else if (!clock && inside.y < -0.7f)
            {
                // under the axis, on the first row that has room, a little aside before one row lower; at the screen's edge it
                // leans away from it
                int edge = Edge(p);
                float x = edge == 1 ? -9 : edge == 2 ? 9 : 0;
                if (edge > 0) label.Align = edge == 1 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                label.PixelOffset = new Vector2(x, -52);
                label.Fallbacks = new[]
                {
                    new Vector2(x - 22, -52), new Vector2(x + 22, -52), new Vector2(x, -74), new Vector2(x - 22, -74), new Vector2(x + 22, -74),
                    new Vector2(x, -96), new Vector2(x, -118)
                };
            }
            else
            {
                // beside it: outside the clock, else on the inside of the path
                bool right = inside.x > 0 != clock;
                if (!right && dots[p.Index].Screen.x < NameWidth(p) + 20 * ScreenLayout.LabelScale) right = true;
                label.Align = right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                label.PixelOffset = new Vector2(right ? 16 : -16, 14 * inside.y);
                label.Fallbacks = new[]
                {
                    new Vector2(right ? 16 : -16, -16), new Vector2(right ? 16 : -16, 16), new Vector2(right ? 16 : -16, -34), new Vector2(right ? 16 : -16, 34)
                };
            }

            Put(label, p);
        }

        /// <summary>The way into the empty inside at a turning point, on screen.</summary>
        public Vector2 InsideOnScreen(TurningPoint p)
        {
            Camera cam = root.Rig.Cam;
            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            Vector3 inward = -GraphWarp.NormalAt(p.Arc, GraphWarp.Current);
            Screen(m, dots[p.Index].World + inward * 0.05f, cam.pixelWidth, cam.pixelHeight, out Vector2 at);
            return (at - dots[p.Index].Screen).normalized;
        }

        void AddSentence(CauseLink l)
        {
            if (sentences.Count >= MaxSentences || GraphWarp.Current.Unroll < 0.5f) return;
            foreach ((LabelSpec _, Arc arc, Vector2 _) in sentences)
            {
                if (arc.From == l.From && arc.To == l.To) return;
            }

            foreach (Arc arc in arcs)
            {
                if (arc.From != l.From || arc.To != l.To) continue;
                LabelSpec label = new LabelSpec
                {
                    Text = Wrap(l.How, 32), Role = LabelRole.Name, SizePx = 15, Align = TextAlignmentOptions.Center,
                    Priority = 200 + 10 * l.Need, Color = GraphStyle.Text, Plate = PlateColor, Hidden = true, Tier = GlanceTier.Pointed
                };
                int lines = 1, longest = 0, letters = 0;
                foreach (char c in label.Text)
                {
                    lines += c == '\n' ? 1 : 0;
                    letters = c == '\n' ? 0 : letters + 1;
                    longest = Mathf.Max(longest, letters);
                }

                sentences.Add((label, arc, new Vector2(3.3f * longest + 6, 9.5f * lines)));
                Put(label, null);
                return;
            }
        }

        /// <summary>Keeps each sentence on the lowest point of its arc, or under a short one; an arc too short for one shows none.</summary>
        void PlaceSentences()
        {
            if (sentences.Count == 0) return;
            Camera cam = root.Rig.Cam;
            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            WarpState w = GraphWarp.Current;
            float scale = ScreenLayout.LabelScale, wide = cam.pixelWidth;
            foreach ((LabelSpec label, Arc arc, Vector2 half) in sentences)
            {
                // placed by its time and depth under the axis, not by a point in the world: a view that clears its picture of
                // other layers' labels lets those at the axis be
                float u = ArcAt(0.5 * (dots[arc.From.Index].S + dots[arc.To.Index].S), w);
                Vector3 off = arc.Low - GraphWarp.ToWorld(u, 0, 0, w);
                label.Data = new Vector3(u, off.y / w.YScale, Vector3.Dot(off, GraphWarp.NormalAt(u, w)) / w.RhoScale);
                Screen(m, GraphWarp.ToWorld(label.Data.x, label.Data.y, label.Data.z, w), wide, cam.pixelHeight, out Vector2 at);

                // on the arc's lowest point, a little aside where the screen ends
                float edge = (half.x + 14) * scale;
                Vector2 place = arc.LowAt;
                if (place.x > 0 && place.x < wide) place.x = Mathf.Clamp(place.x, edge, wide - edge);
                label.PixelOffset = (place - at) / scale - new Vector2(0, arc.Length < SentenceOnArc * scale ? half.y + 8 : 0);
                label.Hidden = arc.Length < LeastSentenceArc * scale || arc.Drop < LeastSentenceDrop * scale || arc.Want < 0.3f;
            }

            root.Labels.MarkDirty();
        }

        /// <summary>Breaks a sentence into lines of about so many letters.</summary>
        internal static string Wrap(string s, int letters)
        {
            StringBuilder sb = new StringBuilder(s.Length + 4);
            int line = 0;
            foreach (string word in s.Split(' '))
            {
                if (line > 0 && line + 1 + word.Length > letters)
                {
                    sb.Append('\n');
                    line = 0;
                }
                else if (line > 0)
                {
                    sb.Append(' ');
                    line++;
                }

                sb.Append(word);
                line += word.Length;
            }

            return sb.ToString();
        }
    }
}
