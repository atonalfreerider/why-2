using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Director;
using Why.Laws;
using Why.Life;
using Why.Matter;
using Why.UI;

namespace Why.Causes
{
    /// <summary>
    /// The chain of causes, on the curve itself: each turning point is a bead at its time, cut like a stone, in its tier's colour,
    /// and one light runs along the curve from the Big Bang to now, each bead shining as it passes. At rest nothing else is added to
    /// the curve; touching a bead lights its causes and effects, and between them the stretch of the curve (<see cref="Touched"/>),
    /// and the links a walk has taken stay lit there (<see cref="Walked"/>).
    ///
    /// Beads and stretches are one mesh in world space, written again only while the camera or the warp moves or something fades; the
    /// light runs in the shader (Why/Cause).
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

        /// <summary>The link the pointer is on in the card, or null: its stretch of the curve stands out.</summary>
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
            : lightRest > 0 ? route[route.Count - 1].To : route[Mathf.Min(lightStretch, route.Count - 1)].From;

        /// <summary>How far the light has gone from there toward the next (0..1); at the end of the chain, how much of its rest is over.</summary>
        public float LightAway => lightRest > 0 ? 1 - lightRest / RestSeconds : lightAt;

        /// <summary>Where on the path the light on the chain is (arc) and how strong it still is: it fades while it rests at the end. False while none runs.</summary>
        public bool LightAt(out float arc, out float strength)
        {
            arc = lightArc;
            strength = lightRest > 0 ? lightRest / RestSeconds : 1;
            return Shown > 0 && LightOn != null;
        }

        float lightArc;

        /// <summary>The links a walk has taken.</summary>
        public readonly HashSet<CauseLink> Walked = new HashSet<CauseLink>();

        /// <summary>True once a walk has drawn the whole main chain: then every bead of it shows, however close two stand.</summary>
        public bool WholeWalked { get; set; }

        /// <summary>How present the layer is (0: a tour runs, the graph is growing or the frontier is shown).</summary>
        public float Shown { get; private set; }

        public override int Order => 24;

        public override IEnumerable<string> RequiredTexts => new[] { CauseWeb.DataPath };

        const int MaxStretches = 48, MaxSegments = 160, MaxSentences = 8, MaxBeside = 3;

        /// <summary>Closest the chain's points stand on screen before the lesser of two is left out (px at 1080p): on the clock and unrolled.</summary>
        const float GapClock = 18f, GapUnrolled = 40f;

        /// <summary>One that is named stays so until another is this much nearer.</summary>
        const float StaysBy = 0.85f;

        /// <summary>A bead's half width (px at 1080p): of the chain, beside it, of one not named, of a cause or effect of the touched one, of that one.</summary>
        const float ChainBead = 6f, BesideBead = 5.4f, FaintBead = 4f, LitBead = 6.4f, TouchedBead = 9f;

        const float LitAlpha = 1f;

        /// <summary>Seconds the light takes from one bead to the next: a start and a share of the way (px at 1080p); on the clock it leaves time to read each name.</summary>
        const float StepSeconds = 0.42f, SecondsPerPx = 0.0021f, LongestSeconds = 1.5f, ClockSeconds = 1.05f, RestSeconds = 2.2f;

        struct Dot
        {
            public Vector3 World;
            public Vector2 Screen;
            public float S, Fade, Alpha, Want, Size, WantSize, Place;
            public bool InView, Kept;
        }

        /// <summary>The curve between two turning points, where something is lit on it or the light runs.</summary>
        sealed class Stretch
        {
            public TurningPoint From, To;
            public float Alpha, Want, Width, WantWidth, Place, Length;
            public int Role;

            /// <summary>Drawn over the others: the link a card or a law is about.</summary>
            public bool Top;
        }

        GraphRoot root;
        Dot[] dots;
        readonly List<Stretch> stretches = new List<Stretch>();
        readonly Stack<Stretch> spare = new Stack<Stretch>();
        readonly List<Stretch> route = new List<Stretch>();
        readonly List<TurningPoint> kept = new List<TurningPoint>(), beside = new List<TurningPoint>();
        TurningPoint[] chainByRank;

        // the group of labels shown: names, the lit links' sentences, and what each stands for
        readonly List<LabelSpec> labels = new List<LabelSpec>();
        readonly List<TurningPoint> labelPoints = new List<TurningPoint>();
        readonly List<CauseLink> said = new List<CauseLink>();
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

        /// <summary>Pieces a stretch is drawn in at most.</summary>
        int segments = MaxSegments;

        int warpVersion = -1, camVersion = -1, screenVersion = -1, iconsVersion = -1;
        bool dirty = true, labelsDirty = true;

        /// <summary>When the picture will have been at rest for a moment; 0: it has been.</summary>
        float restsAt;

        /// <summary>Where the key ended when the names were given out (its right end and its top, canvas units).</summary>
        Vector2 keyAt;

        /// <summary>Time is unrolled and our line runs up the screen, as on a tall one: what belongs to it stands to the right of it, where else it hangs under it.</summary>
        bool upright;

        /// <summary>The screen was turned, and the names have not been given out since the picture came to rest.</summary>
        bool turned;

        // the light on the chain: the stretch of the route it is on, how far along it, and its rest at the end
        int lightStretch;
        float lightAt, lightRest;

        // the main chain lights up once, from the Big Bang on (chain steps)
        float litTo;
        float beat;
        TurningPoint beatOf;

        static readonly int HeadId = Shader.PropertyToID("_CauseHead");
        static readonly int UnitId = Shader.PropertyToID("_CauseUnit");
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
            int verts = MaxStretches * (MaxSegments + 1) * 2 + Web.Points.Count * 4 + 4;
            pos = new Vector3[verts];
            prev = new Vector3[verts];
            next = new Vector3[verts];
            a = new Vector4[verts];
            b = new Vector4[verts];
            col = new Color[verts];
            tris = new ushort[MaxStretches * MaxSegments * 6 + Web.Points.Count * 6 + 6];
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

        /// <summary>The time on the path that stands this far along an unrolled axis from the view's focus (world units).</summary>
        static float ArcAt(double s, WarpState w)
        {
            double ya = Math.Exp(Math.Log(w.FocusYearsAgo + w.LogOffset) - s / w.KLin) - w.LogOffset;
            return Mathf.Max(DeepTime.Arc(Math.Max(ya, 0)), DeepTime.NowArc);
        }

        // ------------------------------------------------------------------ every frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (view == null) return;
            float dt = GraphTime.Delta;
            bool show = !root.TourActive && !GraphReveal.On && !AtFrontier(rig) && !CauseGraph.CgState.On && root.CurrentPreset?.Id != Laws.RootsFrame.View;
            float shown = Mathf.MoveTowards(Shown, show ? 1 : 0, dt * (show ? 1.8f : 4f));
            if (shown != Shown)
            {
                Shown = shown;
                dirty = labelsDirty = true;
            }

            Moments();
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
            // the names beside our line keep off what stands there: looked for again once that and the picture rest (a picture pulled
            // down and up again has its names again)
            if (moved || iconsVersion != MatterBodiesLayer.Version) restsAt = GraphTime.Now + 0.25f;
            iconsVersion = MatterBodiesLayer.Version;
            if (restsAt > 0 && GraphTime.Now >= restsAt && !rig.Flying)
            {
                restsAt = 0;
                dirty = true; // (the first light of the green line waits for it)
                labelsDirty |= turned || GraphWarp.Current.Unroll > 0.5f;
                turned = false;
            }

            // and off the key, whose words come with the view
            Vector2 key = new Vector2(PanelPlacement.LegendRight, PanelPlacement.LegendTop);
            if ((key - keyAt).sqrMagnitude > 1)
            {
                keyAt = key;
                labelsDirty = true;
            }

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
            Screen(m, GraphWarp.OnPath(-1, 0, 0), w, h, out Vector2 before);
            Screen(m, GraphWarp.OnPath(1, 0, 0), w, h, out Vector2 after);
            bool up = unrolled && RunsUp(before, after);
            if (up != upright) turned = labelsDirty = true;
            upright = up;
            for (int i = 0; i < dots.Length; i++)
            {
                bool ahead = Screen(m, dots[i].World, w, h, out Vector2 at);
                dots[i].Screen = at;
                dots[i].InView = ahead && at.x > 4 && at.x < w - 4 && at.y > 4 && at.y < h - 4 && (!unrolled || Mathf.Abs(dots[i].S) <= half);
            }
        }

        /// <summary>Whether our line, between two of its places on the screen, runs more up it than across.</summary>
        static bool RunsUp(Vector2 a, Vector2 b) => Mathf.Abs(b.y - a.y) > Mathf.Abs(b.x - a.x);

        /// <summary>The names that will stand beside our line in a view whose line runs up the screen (none where it lies across), each as the room it takes there (pixels
        /// from the bottom left), off what is <paramref name="taken"/>: for those who place something else in that view.</summary>
        public void NamesIn(in WarpState warp, in CameraPose pose, float wide, float high, Predicate<Rect> taken, List<Rect> into)
        {
            if (warp.Unroll < 0.5f || !RunsUp(SpaceChain.Project(GraphWarp.OnPath(-1, 0, 0, warp), pose, wide, high), SpaceChain.Project(GraphWarp.OnPath(1, 0, 0, warp), pose, wide, high))) return;
            // (all that may stand there, whichever view one comes from)
            float gap = StaysBy * GapUnrolled * ScreenLayout.UiScale, half = warp.FadeHalfLength * 1.03f;
            List<Vector2> at = new List<Vector2>();
            foreach (TurningPoint p in chainByRank)
            {
                Vector3 s = SpaceChain.Project(GraphWarp.ToWorld(p.Arc, 0, 0, warp), pose, wide, high);
                if (s.z <= 0 || s.x < 4 || s.x > wide - 4 || s.y < 4 || s.y > high - 4 || Mathf.Abs(GraphWarp.UnrolledS(p.Arc, warp)) > half) continue;
                if (at.Exists(o => (o - (Vector2)s).sqrMagnitude < gap * gap)) continue;
                at.Add(s);
                Rect room = Aside(p, s, BesideTheLine[0]);
                foreach (Vector2 offset in BesideTheLine)
                {
                    if (taken(Aside(p, s, offset))) continue;
                    room = Aside(p, s, offset);
                    break;
                }

                into.Add(room);
            }
        }

        /// <summary>Where a name stands beside our line where that runs up the screen, the first of these that is free (px at 1080p).</summary>
        static readonly Vector2[] BesideTheLine = { new Vector2(20, -15), new Vector2(20, 15), new Vector2(20, -34), new Vector2(20, 34) };

        /// <summary>And the rows under it where it lies across the screen, how far down and how far aside.</summary>
        static readonly (float, float)[] UnderTheLine = { (-52, 0), (-52, -22), (-52, 22), (-74, 0), (-74, -22), (-74, 22), (-96, 0), (-118, 0) };

        /// <summary>The room a turning point's name takes beside our line, so far from its light.</summary>
        Rect Aside(TurningPoint p, Vector2 light, Vector2 offset)
        {
            float px = ScreenLayout.LabelScale;
            return new Rect(light.x + offset.x * px, light.y + (offset.y - 10) * px, NameWidth(p), 20 * px);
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

        /// <summary>Which beads and stretches show, and how brightly.</summary>
        void Choose()
        {
            bool unrolled = GraphWarp.Current.Unroll > 0.5f;
            TurningPoint touched = Touched;
            float scale = ScreenLayout.UiScale;
            for (int i = 0; i < dots.Length; i++)
            {
                dots[i].Want = unrolled && dots[i].InView ? touched == null ? 0.55f : 0.25f : 0;
                dots[i].WantSize = FaintBead;
                dots[i].Place = -1;
            }

            foreach (Stretch s in stretches)
            {
                s.Want = 0;
                s.Role = 0;
                s.Place = -1;
                s.Top = false;
            }

            // the main chain: its foremost points that stand apart, in time order
            float gap = WholeWalked ? 0 : (unrolled ? GapUnrolled : GapClock) * scale;
            kept.Clear();
            foreach (TurningPoint p in chainByRank)
            {
                ref Dot d = ref dots[p.Index];
                bool free = d.InView;
                float need = d.Kept ? gap * StaysBy : gap;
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
            Stretch on = route.Count > 0 ? route[Mathf.Min(lightStretch, route.Count - 1)] : null;
            route.Clear();
            if (kept.Count > 0)
            {
                // where a view shows a stretch of time the chain comes in from the past and goes on toward now
                TurningPoint first = kept[0], last = kept[kept.Count - 1];
                if (unrolled && first.Step > 0) Chain(Web.Chain[first.Step - 1], first);
                for (int k = 0; k < kept.Count; k++)
                {
                    TurningPoint p = kept[k];
                    ref Dot d = ref dots[p.Index];
                    d.Want = p.Step <= litTo ? touched == null ? 1 : 0.45f : 0;
                    d.WantSize = ChainBead;
                    if (k + 1 < kept.Count) Chain(p, kept[k + 1]);
                }

                if (unrolled && last.Step < Web.Chain.Count - 1) Chain(last, Web.Chain[last.Step + 1]);
            }

            LightMoments();
            foreach (TurningPoint p in beside)
            {
                LightDot(p, 1, BesideBead);
                foreach (CauseLink l in p.Causes) Branch(l);
                foreach (CauseLink l in p.Effects) Branch(l);
            }

            // the line the viewer has walked stays; it steps back while a turning point is touched
            bool back = touched != null;
            foreach (CauseLink l in Walked) Light(l.From, l.To, back ? 0.3f : 0.75f, back ? 2.6f : 3.4f, 0, back ? 0.45f : 1);
            if (touched != null)
            {
                // from the earliest cause to the touched one, and from it to the latest effect
                TurningPoint since = touched, until = touched;
                foreach (CauseLink l in touched.Causes)
                {
                    if (l.From.Index < since.Index) since = l.From;
                    LightDot(l.From, 1, LitBead);
                }

                foreach (CauseLink l in touched.Effects)
                {
                    if (l.To.Index > until.Index) until = l.To;
                    LightDot(l.To, 1, LitBead);
                }

                // while the card of a law stands, the link it is at work on stands out as under the pointer
                CauseLink stress = pointed ?? Carrier(touched, LawDesk.Shown);
                float soft = stress == null ? 1 : 0.45f;
                if (since != touched) Light(since, touched, soft * 0.95f, 3.6f, 1);
                if (until != touched) Light(touched, until, soft * 0.95f, 3.6f, 2);
                if (stress != null) Stress(stress, stress.To == touched ? 1 : 2);
                dots[touched.Index].Want = 1;
                dots[touched.Index].WantSize = TouchedBead;
            }

            // the pointer is on a law's name somewhere: the stretch where it works stands out
            Law lit = touched == null ? LawDesk.Pointed : null;
            if (lit != null)
            {
                foreach (Stretch s in route)
                {
                    if (!Carries(s, lit)) continue;
                    s.Want = LitAlpha;
                    s.WantWidth = 4.6f;
                    s.Top = true;
                }

                // and the links beside the chain that carry it: many a law works only there
                LawBook book = LawDesk.Book;
                foreach (TurningPoint p in Web.Points)
                {
                    foreach (CauseLink l in p.Causes)
                    {
                        if (book != null && book.Between(l.From.Id, l.To.Id) == lit && (dots[l.From.Index].InView || dots[l.To.Index].InView)) Stress(l, 0);
                    }
                }
            }

            int still = on != null ? route.IndexOf(on) : -1;
            if (still >= 0) lightStretch = still;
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

        /// <summary>A link beside the main chain: the light runs over it as well.</summary>
        void Branch(CauseLink l)
        {
            Stretch s = Find(l.From, l.To);
            if (s == null || route.Contains(s)) return;
            s.WantWidth = 3.4f;
            route.Add(s);
            LightDot(l.From, 1, ChainBead);
            LightDot(l.To, 1, ChainBead);
        }

        /// <summary>Where the light is on the main chain, in its steps (the stretches shown may stand for several).</summary>
        float LightStep()
        {
            if (route.Count == 0) return 0;
            Stretch s = route[Mathf.Min(lightStretch, route.Count - 1)];
            return Mathf.Lerp(s.From.Step, s.To.Step, lightAt);
        }

        /// <summary>Puts the light back where it was on the chain after the stretches shown changed; out of view it starts again.</summary>
        void FindLight(float step)
        {
            for (int i = 0; i < route.Count; i++)
            {
                float from = route[i].From.Step, to = route[i].To.Step;
                if (step < from || step > to) continue;
                lightStretch = i;
                lightAt = Mathf.Clamp01((step - from) / Mathf.Max(to - from, 1e-3f));
                return;
            }

            lightStretch = 0;
            lightAt = 0;
        }

        /// <summary>A stretch of the main chain, which may stand for several of its links where they are too close to tell apart.</summary>
        void Chain(TurningPoint from, TurningPoint to)
        {
            Stretch s = Find(from, to);
            if (s == null) return;
            s.WantWidth = 3.4f;
            route.Add(s);
        }

        void Light(TurningPoint from, TurningPoint to, float want, float width, int role, float ends = 1)
        {
            Stretch s = Find(from, to);
            if (s == null) return;
            s.Want = Mathf.Max(s.Want, want);
            s.WantWidth = width;
            s.Role = role;
            LightDot(from, ends, LitBead);
            LightDot(to, ends, LitBead);
        }

        void Stress(CauseLink l, int role)
        {
            Light(l.From, l.To, LitAlpha, 4.6f, role);
            Stretch s = Find(l.From, l.To);
            if (s != null) s.Top = true;
        }

        void LightDot(TurningPoint p, float want, float size)
        {
            ref Dot d = ref dots[p.Index];
            d.Want = Mathf.Max(d.Want, want);
            d.WantSize = Mathf.Max(d.WantSize, size);
        }

        Stretch Find(TurningPoint from, TurningPoint to)
        {
            foreach (Stretch s in stretches)
            {
                if (s.From == from && s.To == to) return s;
            }

            if (stretches.Count >= MaxStretches) return null;
            Stretch made = spare.Count > 0 ? spare.Pop() : new Stretch();
            made.From = from;
            made.To = to;
            made.Alpha = 0;
            made.Want = 0;
            made.Width = 3.4f;
            made.WantWidth = 3.4f;
            made.Role = 0;
            made.Place = -1;
            made.Top = false;
            stretches.Add(made);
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

            for (int i = stretches.Count - 1; i >= 0; i--)
            {
                Stretch s = stretches[i];
                float alpha = Mathf.MoveTowards(s.Alpha, s.Want, dt * 4f);
                float width = Mathf.MoveTowards(s.Width, s.WantWidth, dt * 8f);
                easing |= alpha != s.Alpha || width != s.Width;
                s.Alpha = alpha;
                s.Width = width;
                if (alpha > 0 || s.Want > 0 || route.Contains(s)) continue;
                stretches.RemoveAt(i);
                spare.Push(s);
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
            float unit = ScreenLayout.UiScale;
            int v = 0, t = 0;

            float place = 0;
            for (int k = 0; k < route.Count; k++)
            {
                Stretch s = route[k];
                s.Place = place;
                dots[s.From.Index].Place = place;
                if (!s.Top) BuildStretch(s, m, w, h, ref v, ref t);
                else s.Length = Length(s, m, w, h);
                place += s.Length;
                dots[s.To.Index].Place = place;
            }

            foreach (Stretch s in stretches)
            {
                if (s.Place < 0 && !s.Top) BuildStretch(s, m, w, h, ref v, ref t);
            }

            foreach (Stretch s in stretches)
            {
                if (s.Top) BuildStretch(s, m, w, h, ref v, ref t);
            }

            for (int i = 0; i < dots.Length; i++)
            {
                float alpha = dots[i].Alpha * dots[i].Fade * Shown;
                if (alpha > 0.004f) Bead(dots[i].World, Web.Points[i].Level, alpha, dots[i].Size, dots[i].Place, Web.Points[i] == Touched ? 3 : 0, ref v, ref t);
            }

            // in Early Earth the green line begins with a light of its own
            if (LifeNames.Begins is Vector3 begins && root.CurrentPreset?.Id == "earth" && !root.Rig.Flying)
                Bead(GraphWarp.ToWorld(begins), GraphLevel.Life, (Touched == null ? 1 : 0.45f) * Shown, ChainBead, -1, 0, ref v, ref t);

            material.SetFloat(UnitId, unit);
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

        /// <summary>One light: four corners about its point.</summary>
        void Bead(Vector3 at, GraphLevel level, float alpha, float size, float place, float role, ref int v, ref int t)
        {
            Color c = Hue(level);
            c.a = alpha;
            for (int k = 0; k < 4; k++)
            {
                pos[v + k] = prev[v + k] = next[v + k] = at;
                a[v + k] = new Vector4(k == 0 || k == 3 ? -1 : 1, size, 1, k < 2 ? -1 : 1);
                b[v + k] = new Vector4(0, 0, place, role);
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

        /// <summary>The part of the path a stretch covers that the view shows: its two times, and how many pieces to draw it in.</summary>
        int Span(Stretch s, out float from, out float to)
        {
            WarpState w = GraphWarp.Current;
            from = s.From.Arc;
            to = s.To.Arc;
            if (w.Unroll > 0.5f)
            {
                float late = ArcAt(w.FadeHalfLength * 1.15, w), early = ArcAt(-w.FadeHalfLength * 1.15, w);
                from = Mathf.Clamp(from, late, early);
                to = Mathf.Clamp(to, late, early);
            }

            float chord = (dots[s.From.Index].Screen - dots[s.To.Index].Screen).magnitude / ScreenLayout.UiScale;
            return Mathf.Clamp(Mathf.CeilToInt(Mathf.Max((from - to) * 160f, Mathf.Min(chord, 4000f) / 16f)) + 10, 10, segments);
        }

        float Length(Stretch s, in Matrix4x4 m, float w, float h)
        {
            int n = Span(s, out float from, out float to);
            Vector2 last = default;
            float along = 0;
            for (int i = 0; i <= n; i++)
            {
                Screen(m, GraphWarp.ToWorld(Mathf.Lerp(from, to, i / (float)n), 0, 0), w, h, out Vector2 at);
                if (i > 0) along += (at - last).magnitude;
                last = at;
            }

            return along;
        }

        /// <summary>
        /// One stretch of the curve from a cause to its effect. Its hue is the cause's until halfway, then the effect's. It is written
        /// while the light runs on it, though nothing steady shows there.
        /// </summary>
        void BuildStretch(Stretch s, in Matrix4x4 m, float w, float h, ref int v, ref int t)
        {
            if (s.Alpha * Shown <= 0.004f && s.Place < 0) return;
            int n = Span(s, out float from, out float to);
            Color c0 = Hue(s.From.Level), c1 = Hue(s.To.Level);
            bool crossing = s.From.Level != s.To.Level;
            WarpState warp = GraphWarp.Current;
            int start = v;
            float along = 0;
            Vector3 here = GraphWarp.ToWorld(from, 0, 0), before = here;
            Screen(m, here, w, h, out Vector2 last);
            for (int i = 0; i <= n; i++)
            {
                float k = i / (float)n, u = Mathf.Lerp(from, to, k);
                Vector3 after = i < n ? GraphWarp.ToWorld(Mathf.Lerp(from, to, (i + 1) / (float)n), 0, 0) : here;
                Screen(m, here, w, h, out Vector2 at);
                along += (at - last).magnitude;
                last = at;

                Color c = crossing ? Color.LerpUnclamped(c0, c1, Mathf.SmoothStep(0, 1, Mathf.Clamp01((k - 0.38f) / 0.24f))) : c0;
                c.a = GraphWarp.FocusFade(u, warp) * Shown;
                for (int side = 0; side < 2; side++)
                {
                    pos[v] = here;
                    prev[v] = before;
                    next[v] = after;
                    a[v] = new Vector4(side == 0 ? -1 : 1, s.Width, 0, s.Alpha);
                    b[v] = new Vector4(along, 0, s.Place, s.Role);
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

            s.Length = along;
            for (int i = start; i < v; i++) b[i].y = along;
        }

        // ------------------------------------------------------------------ the lights

        /// <summary>The light on the chain runs from cause to effect and starts again; a touched point beats: in from its causes, out to its effects.</summary>
        void RunLight(float dt)
        {
            float scale = ScreenLayout.UiScale;
            float strength = Touched == null && litTo >= Web.Chain.Count ? 1 : 0;
            material.SetFloat(UnitId, scale);
            if (route.Count > 0)
            {
                if (lightStretch >= route.Count) lightStretch = 0;
                if (lightRest > 0)
                {
                    lightRest -= dt;
                    if (lightRest <= 0) lightStretch = 0;
                }
                else
                {
                    float seconds = GraphWarp.Current.Unroll < 0.5f ? ClockSeconds
                        : Mathf.Min(StepSeconds + route[lightStretch].Length / scale * SecondsPerPx, LongestSeconds);
                    lightAt += dt / seconds;
                    if (lightAt >= 1)
                    {
                        lightAt = 0;
                        if (++lightStretch >= route.Count)
                        {
                            lightRest = RestSeconds;
                            lightStretch = route.Count - 1;
                            lightAt = 1;
                        }
                    }
                }

                Stretch s = route[Mathf.Min(lightStretch, route.Count - 1)];
                float eased = Mathf.Lerp(lightAt, Mathf.SmoothStep(0, 1, lightAt), 0.6f);
                float head = s.Place + eased * s.Length + (lightRest > 0 ? (RestSeconds - lightRest) * 160f * scale : 0);
                lightArc = Mathf.Lerp(s.From.Arc, s.To.Arc, eased);
                if (lightRest <= 0 && lightAt >= 1) lightAt = 0;
                material.SetVector(HeadId, new Vector4(head, 56f * scale, strength, 0));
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

        // nearly opaque: a bright stretch shines through anything less and strikes the words out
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
        /// unrolls time; a touched point's with its date, those of its causes and effects, and under each of those how the one
        /// led to the other, where there is room.
        /// </summary>
        void Label()
        {
            labelsDirty = false;
            labels.Clear();
            labelPoints.Clear();
            said.Clear();
            bool unrolled = GraphWarp.Current.Unroll > 0.5f;
            TurningPoint touched = Touched;
            if (Shown > 0.5f)
            {
                SeeLanes();
                if (touched != null)
                {
                    if (unrolled) AddName(touched, 400); // else the clock's face says it (CausePanel)
                    foreach (CauseLink l in touched.Causes) AddName(l.From, 300 + 10 * l.Need);
                    foreach (CauseLink l in touched.Effects) AddName(l.To, 300 + 10 * l.Need);
                    foreach (CauseLink l in touched.Causes) AddSentence(l, l.From);
                    foreach (CauseLink l in touched.Effects) AddSentence(l, l.To);
                }
                else if (unrolled)
                {
                    // the moments a law stands over come first: its line ends at their mark, and there their name is to stand
                    if (OverHere) for (int i = 0; i < moments.Count; i++) AddName(moments[i].at, 47 - 0.1f * i);
                    foreach (TurningPoint p in kept) AddName(p, 26 - 0.1f * p.Rank);
                    foreach (TurningPoint p in beside) AddName(p, 45); // over a strand's name, which stands along the strand as well
                    foreach (TurningPoint p in beside)
                    {
                        // the view is about this event: it says at rest what came of it
                        foreach (CauseLink l in p.Causes) AddSentence(l, p);
                        foreach (CauseLink l in p.Effects) AddSentence(l, p);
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
            // (in Early Earth the beginning of the green line says it: LifeNames)
            if (Touched == null && p.Id == "life" && root.CurrentPreset?.Id == "earth") return;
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
                // under the axis, on the first row that has room, a little aside before one row lower, but not beside the key; at the screen's
                // edge it leans away from it, and where the line runs aslant a long name slides along until neither end meets that
                int edge = Edge(p);
                if (edge > 0) label.Align = edge == 1 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                Vector2 At(float row, float aside)
                {
                    float x = edge == 1 ? -9 : edge == 2 ? 9 : Slide(p, row);
                    return new Vector2(edge > 0 || x == 0 ? x + aside : x + Mathf.Sign(x) * (aside + Mathf.Abs(aside)), row);
                }

                List<Vector2> places = new List<Vector2>();
                foreach ((float row, float aside) in UnderTheLine)
                {
                    Vector2 at = At(row, aside);
                    Rect room = Aside(p, dots[p.Index].Screen, at);
                    room.x -= edge == 1 ? 0 : edge == 2 ? room.width : 0.5f * room.width;
                    // off the white line of the rules, which runs up into the Big Bang there
                    float wood = RootsLayer.ClearOfWood(root.Rig.Cam, room, 8 * ScreenLayout.LabelScale);
                    if (wood > 0) (at.x, room.x) = (at.x + wood / ScreenLayout.LabelScale, room.x + wood);
                    if (touched || !PanelPlacement.BesideLegend(room)) places.Add(at);
                }

                if (!Offer(label, places)) return;
            }
            else if (upright && !touched)
            {
                // to the right of the line that runs up the screen, clear of what comes to it or stands there (no plate, for nothing lies behind it); where an icon's
                // line, a figure of life or the lanes of the peoples leave no place, the name comes with the pointer
                label.Align = TextAlignmentOptions.Left;
                label.Plate = default;
                List<Vector2> places = new List<Vector2>();
                foreach (Vector2 offset in BesideTheLine)
                    if (!Taken(Aside(p, dots[p.Index].Screen, offset))) places.Add(offset);
                if (!Offer(label, places)) return;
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

        /// <summary>Gives a name its places, the best first; false when there is none.</summary>
        static bool Offer(LabelSpec label, List<Vector2> places)
        {
            if (places.Count == 0) return false;
            label.PixelOffset = places[0];
            label.Fallbacks = places.GetRange(1, places.Count - 1).ToArray();
            return true;
        }

        /// <summary>How far aside of its light (px at 1080p) the middle of a name stands in a row so far under that, so that our line, which may run aslant over it, keeps off both its ends.</summary>
        float Slide(TurningPoint p, float row)
        {
            Camera cam = root.Rig.Cam;
            float px = ScreenLayout.LabelScale;
            Vector2 light = dots[p.Index].Screen, older = cam.WorldToScreenPoint(GraphWarp.ToWorld(p.Arc + 0.004f, 0, 0)), younger = cam.WorldToScreenPoint(GraphWarp.ToWorld(p.Arc - 0.004f, 0, 0)),
                rim = cam.WorldToScreenPoint(dots[p.Index].World + GraphWarp.NormalAt(p.Arc, GraphWarp.Current) * SpaceThread.HalfBreadth(p.Arc));
            float across = younger.x - older.x, half = 0.5f * NameWidth(p) / px;
            if (Mathf.Abs(across) < 1) return 0;
            // between the upper edge of its letters and the lower edge of the line, at the light
            float slope = (younger.y - older.y) / across, room = Mathf.Max(0, -row - 15 - (rim - light).magnitude / px);
            return Mathf.Abs(slope) * half <= room ? 0 : Mathf.Sign(slope) * (half - room / Mathf.Abs(slope));
        }

        /// <summary>Whether something of the picture stands where a name beside our line would (pixels from the bottom left).</summary>
        bool Taken(Rect r)
        {
            foreach ((Vector2 a, Vector2 b) in lanes)
            {
                if (Crosses(r, a, b)) return true;
            }

            return MatterBodiesLayer.Covers(r) || Life.LifeFiguresLayer.Covers(r);
        }

        /// <summary>The way into the empty inside at a turning point, on screen; under the axis where the path lies across it, to the right where it runs up.</summary>
        public Vector2 InsideOnScreen(TurningPoint p)
        {
            if (GraphWarp.Current.Unroll > 0.5f) return upright ? Vector2.right : Vector2.down;
            Camera cam = root.Rig.Cam;
            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            Vector3 inward = -GraphWarp.NormalAt(p.Arc, GraphWarp.Current);
            Screen(m, dots[p.Index].World + inward * 0.05f, cam.pixelWidth, cam.pixelHeight, out Vector2 at);
            return (at - dots[p.Index].Screen).normalized;
        }

        /// <summary>How the one led to the other, where no card says it, past the name of a bead: under the axis, or to the right of the line that runs up the
        /// screen.</summary>
        void AddSentence(CauseLink l, TurningPoint at)
        {
            if (said.Count >= MaxSentences || GraphWarp.Current.Unroll < 0.5f || !dots[at.Index].InView || said.Contains(l)) return;
            if (CausePanel.Current != null && CausePanel.Current.Says(l)) return;
            said.Add(l);
            string text = Wrap(l.How, 30);
            int lines = 1, longest = 0, letters = 0;
            foreach (char c in text)
            {
                lines += c == '\n' ? 1 : 0;
                letters = c == '\n' ? 0 : letters + 1;
                longest = Mathf.Max(longest, letters);
            }

            // from its bead the way the name went, past the name
            Vector2 half = new Vector2(3.6f * longest + 8, 9.5f * lines + 4), inside = InsideOnScreen(at);
            float out_ = (upright ? BesideTheLine[0].x + NameWidth(at) / ScreenLayout.LabelScale + 10 : 68f) + Mathf.Abs(inside.x) * half.x + Mathf.Abs(inside.y) * half.y;
            Vector2 here = inside * out_, along = new Vector2(-inside.y, inside.x);
            Put(new LabelSpec
            {
                Text = text, Role = LabelRole.Name, SizePx = 15, Align = TextAlignmentOptions.Center, Priority = 200 + 10 * l.Need,
                Color = GraphStyle.Text, Plate = PlateColor, Tier = GlanceTier.Pointed, Data = new Vector3(at.Arc, 0, 0), PixelOffset = here,
                Fallbacks = new[]
                {
                    here + along * half.x, here - along * half.x, here + inside * (2 * half.y + 8), here + along * (2 * half.x + 12),
                    here - along * (2 * half.x + 12), here + inside * (4 * half.y + 16)
                }
            }, null);
        }

        /// <summary>Breaks a sentence into as few lines of at most so many letters as it takes, and these as even as they can be: no word stands alone on the last.</summary>
        internal static string Wrap(string s, int letters)
        {
            string[] words = s.Split(' ');
            string best = Lines(letters, out int lines);
            for (int less = letters - 1; lines > 1 && less > 0; less--)
            {
                string next = Lines(less, out int more);
                if (more > lines) break;
                best = next;
            }

            return best;

            string Lines(int most, out int count)
            {
                StringBuilder sb = new StringBuilder(s.Length + 4);
                int line = 0;
                count = 1;
                foreach (string word in words)
                {
                    if (line > 0 && line + 1 + word.Length > most)
                    {
                        sb.Append('\n');
                        line = 0;
                        count++;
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
}
