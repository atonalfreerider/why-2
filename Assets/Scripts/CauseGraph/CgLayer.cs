using System;
using System.Collections.Generic;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.CauseGraph
{
    /// <summary>One part of the graph's picture or frame, built and ticked by <see cref="CgLayer"/> in a fixed order.</summary>
    public interface ICgPart
    {
        /// <summary>Main thread, once, after the stones and links stand.</summary>
        void Build(CgLayer graph);

        /// <summary>Every frame. on: the graph has the screen, or is coming or going (<see cref="CgState.On"/>).</summary>
        void Tick(CgLayer graph, CameraRig rig, float seconds, bool on);

        void Drop();
    }

    /// <summary>A part whose own shapes can be pointed at: asked before the discs of the stones. -1: none of them.</summary>
    public interface ICgHits
    {
        int Under(CameraRig rig, Vector2 at);
    }

    /// <summary>
    /// The graph of causes over the clock: everything that has a cause here, reduced to bodies and links, from the laws of matter at its foot to four
    /// kinds of players at its top (Tools/graph, Docs/theory/THEORY-5.md). It is a state on top of the view "Everything", not a view of its own: the clock
    /// keeps its warp, every body goes from its moment on the clock to its place in the graph and back (<see cref="CgPlaces"/>), and the camera goes along.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed class CgLayer : GraphLayer
    {
        /// <summary>After the clock's bodies, the ground of the present and the white star, whose light it takes back.</summary>
        public override int Order => 66;
        public override string[] Needs => Nothing;
        public override IEnumerable<string> RequiredTexts => new[] { CgBook.Path };

        public static CgLayer Current { get; private set; }

        /// <summary>The box around all that shows now, in the world.</summary>
        public static Bounds Around { get; private set; }

        public CgBook Book { get; private set; }
        public CgDraw Draw { get; private set; }
        public GraphRoot Root { get; private set; }

        /// <summary>The parts, in the order they tick: heads and streams move first, names and the frame come last.</summary>
        readonly ICgPart[] parts = { new CgHeads(), new CgStreams(), new CgNames(), new CgScreen(), new CgWords() };

        const string Home = "overview";

        /// <summary>How far the clock steps back at the stair and in the graph (0 not at all, 1 gone).</summary>
        const float BackAtStair = 0.45f, BackInGraph = 0.93f;

        static readonly int BackId = Shader.PropertyToID("_WhyBack");
        static readonly Vector2 Tilts = new Vector2(-12, 78);

        bool built, wasOn, turnsOurs, entering, backOurs;
        int seen;

        public override void Prepare(GraphContext ctx) => Book = CgBook.Load(ctx.Text(CgBook.Path));

        public override void Upload(GraphContext ctx)
        {
            built = false;
            CgState.Reset();
            Shader stone = Shader.Find("Why/CgStone"), line = Shader.Find("Why/CgLink"), branch = Shader.Find("Why/CgBranch");
            if (Book == null || stone == null || line == null || branch == null)
            {
                Debug.LogError("[Why] the graph of causes: its data or a shader is missing");
                return;
            }

            Current = this;
            Root = GraphRoot.Instance;
            CgProposals.Join(Book);
            CgBook.Current = Book;
            CgPlaces.Build(Book, ViewPresets.Get(Home).Warp(), ScreenLayout.IsPortrait);
            Draw = new CgDraw(Book, AddMesh, stone, line, branch);
            foreach (ICgPart p in parts) p.Build(this);
            Draw.Write();
            Draw.Show(false);
            Root.FocusChanged += Focused;
            Root.OrientationChanged += Turned;
            built = true;
        }

        void OnDestroy()
        {
            if (Root != null)
            {
                Root.FocusChanged -= Focused;
                Root.OrientationChanged -= Turned;
            }

            foreach (ICgPart p in parts) p.Drop();
            Draw?.Drop();
            if (backOurs) Shader.SetGlobalFloat(BackId, 0);
            CgDraw.FocusBloom = 1f;
            if (Root?.Bloom != null && bloomBase > 0f) Root.Bloom.intensity.Override(bloomBase);
            if (Current == this) (Current, CgBook.Current) = (null, null);
            CgState.Reset();
        }

        // ------------------------------------------------------------------ every frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!built) return;
            float dt = GraphTime.Delta;
            if (CgState.On && !entering && (Root.TourActive || GraphReveal.On)) CgState.Snap(0);
            Lead(rig, dt);
            Groups(dt);
            bool on = CgState.On;
            StepBack();
            if (on || wasOn)
            {
                if (Laws.RootsLayer.StarNow(out Vector3 star, out float reach)) CgPlaces.Star(star, reach, rig.Cam.transform);
                using (LayerClock.Measure("graph: places")) CgPlaces.Step(dt);
                Around = Extent(CgState.Blend);
                using (LayerClock.Measure("graph: light")) Draw.Tick(dt, rig.Cam);
                Draw.Show(CgState.Blend > 0);
            }

            foreach (ICgPart p in parts) p.Tick(this, rig, dt, on);
            if (on) Pointer(rig);
            else if (wasOn) CgState.Point(-1);
            Turn(rig);
            wasOn = on;
        }

        void Groups(float dt)
        {
            for (int g = 0; g < Book.groups.Length; g++) CgState.Open[g] = Mathf.MoveTowards(CgState.Open[g], CgState.Asked[g] ? 1 : 0, dt / 1.1f);
            CgState.WhenShown = Mathf.MoveTowards(CgState.WhenShown, CgState.When, dt / 1.4f);
        }

        /// <summary>The clock steps back as the graph rises out of it.</summary>
        void StepBack()
        {
            float b = CgState.Blend;
            if (b <= 0 && !backOurs) return;
            float back = b < 0.5f ? Mathf.Lerp(0, BackAtStair, 2 * b) : Mathf.Lerp(BackAtStair, BackInGraph, 2 * b - 1);
            Shader.SetGlobalFloat(BackId, Mathf.Max(FrontierRoot.Back, back));
            backOurs = b > 0;
        }

        // ------------------------------------------------------------------ the camera

        float from;
        bool leading;
        (int what, Vector4 room) framed = (-1, default);

        static float Smooth(float t) => t * t * t * (t * (t * 6 - 15) + 10);

        /// <summary>The way between the stops: the blend goes with the camera's flight, or with the hand on the switch.</summary>
        void Lead(CameraRig rig, float dt)
        {
            if (seen != CgState.Version)
            {
                seen = CgState.Version;
                Steer(rig);
            }

            if (CgState.Held)
            {
                leading = false;
                CgState.Blend = CgState.Want;
                rig.SetPose(Along(CgState.Blend));
                return;
            }

            if (!rig.Flying) leading = false;
            CgState.Blend = leading ? Mathf.Lerp(from, CgState.Want, Smooth(rig.FlightShare)) : Mathf.MoveTowards(CgState.Blend, CgState.Want, dt / 1.6f);
        }

        float wanted;

        float bloomBase;
        int closeFocus = -1;
        float closeScale = 0.34f, closeYaw = 14f;

        /// <summary>Flies the camera in close to one causal node and boosts HDR bloom on that node and its connected causal links (-1 restores overview).</summary>
        public void FocusClose(int nodeIndex, float distScale, float yawDeg)
        {
            closeFocus = nodeIndex;
            closeScale = Mathf.Clamp(distScale, 0.16f, 0.9f);
            closeYaw = yawDeg;
            CgDraw.FocusBloom = nodeIndex >= 0 ? 2.25f : 1f;
            if (Root?.Bloom != null)
            {
                if (bloomBase <= 0f) bloomBase = Root.Bloom.intensity.value;
                Root.Bloom.intensity.Override(nodeIndex >= 0 ? bloomBase * 1.65f : bloomBase);
            }

            CgState.Choose(nodeIndex);
            if (Root?.Rig == null) return;
            if (nodeIndex >= 0 && nodeIndex < Book.nodes.Length)
            {
                CameraPose full = Pose(1f);
                Vector3 at = CgPlaces.At[nodeIndex];
                float dist = Mathf.Max(1.6f, full.Distance * closeScale);
                Root.Rig.FlyTo(new CameraPose { Target = at, Yaw = closeYaw, Pitch = 10f, Distance = dist }, 1.65f);
                seen = CgState.Version; // prevent Steer from overriding this close-up flight
            }
            else
            {
                Root.Rig.FlyTo(Pose(1f), 1.6f);
                seen = CgState.Version;
            }
        }

        /// <summary>The room has changed: the camera is asked again in the next frame.</summary>
        internal void Reframe() => seen = -1;

        /// <summary>Something else is asked for: go there.</summary>
        void Steer(CameraRig rig)
        {
            if (CgState.Held)
            {
                Enter();
                wanted = -1;
                return;
            }

            if (CgState.Want != wanted)
            {
                float way = Mathf.Abs(CgState.Want - CgState.Blend);
                wanted = CgState.Want;
                if (wanted > 0) Enter();
                if (way < 0.001f && !CgState.On) return;
                from = CgState.Blend;
                leading = true;
                framed = Frame();
                rig.FlyTo(wanted <= 0 ? ViewPresets.Get(Home).Pose() : Pose(wanted), Mathf.Lerp(1.4f, 3.2f, way));
                return;
            }

            if (wanted <= 0) return;
            // a group opened or shut, another year, something chosen: look at it
            var now = Frame();
            if (now == framed) return;
            framed = now;
            // (a flight between two stops goes on from where it has come to)
            if (leading) from = CgState.Blend;
            rig.FlyTo(Pose(wanted), 1.3f);
        }

        /// <summary>
        /// What the camera looks at: the groups that are open, whether a card stands, whether it is that of a law or a stream, and the room that is left.
        /// (The players by name have room for all their years from the beginning.)
        /// </summary>
        static (int, Vector4) Frame()
        {
            int f = 0;
            for (int g = 0; g < CgState.Asked.Length; g++) if (CgState.Asked[g]) f |= 1 << g;
            // a card takes a side of the screen
            if (CgState.Chosen >= 0) f |= 1 << 16;
            if (AtLaws) f |= 1 << 17;
            // every stream has its own place to be seen from
            if (AtStream) f |= (CgState.Chosen + 1) << 18;
            return (f, ScreenLayout.IsPortrait ? RoomTall : Room);
        }

        /// <summary>For tests and pictures, after <see cref="CgState.Snap"/>: the camera and all bodies stand where they belong, without a flight.</summary>
        internal void Arrive()
        {
            if (CgState.On) Enter();
            (wanted, seen, leading, framed) = (CgState.Want, CgState.Version, false, Frame());
            Root.Rig.SetPose(Along(CgState.Blend));
            CgPlaces.Settle();
        }

        /// <summary>The view under the graph is always "Everything".</summary>
        void Enter()
        {
            if (Root.CurrentPreset != null && Root.CurrentPreset.Id == Home) return;
            entering = true;
            Root.Focus(Home, 1.6f);
            entering = false;
        }

        /// <summary>Another view was chosen: the graph goes, and that view's flight leads.</summary>
        void Focused(ViewPreset to)
        {
            if (entering || !CgState.On) return;
            from = CgState.Blend;
            CgState.Go(0);
            (wanted, seen, leading) = (0, CgState.Version, true);
        }

        void Turned()
        {
            CgPlaces.Turn(ScreenLayout.IsPortrait);
            if (CgState.On && CgState.Want > 0) Root.Rig.FlyTo(Pose(CgState.Want), 0.6f);
        }

        /// <summary>The camera at any place of the switch: over the clock, by the stair, to the graph.</summary>
        public static CameraPose Along(float blend)
        {
            CameraPose clock = ViewPresets.Get(Home).Pose();
            return blend < 0.5f ? Mix(clock, Pose(0.5f), 2 * blend) : Mix(Pose(0.5f), Pose(1), 2 * blend - 1);
        }

        static CameraPose Mix(CameraPose a, CameraPose b, float t) => new CameraPose
        {
            Target = Vector3.Lerp(a.Target, b.Target, t), Yaw = Mathf.LerpAngle(a.Yaw, b.Yaw, t), Pitch = Mathf.Lerp(a.Pitch, b.Pitch, t),
            Distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(a.Distance), Mathf.Log(b.Distance), t))
        };

        /// <summary>
        /// Where the stair and the graph are seen from: the whole; when groups are open, what was opened, near enough to read it. Always clear of the frame's own panels.
        /// </summary>
        public static CameraPose Pose(float stop)
        {
            bool tall = ScreenLayout.IsPortrait;
            if (stop < 0.75f) return Fit(CgPlaces.Box(n => n.IsLaw || n.Kind == CgKind.Player, 0.5f), 0, tall ? 30 : 24);
            return Fit(Looked(), 0, 7);
        }

        /// <summary>A good or a proposal is chosen: its stream is looked at from near.</summary>
        static bool AtStream => CgState.Chosen >= 0 && (CgPlaces.Node(CgState.Chosen).Kind == CgKind.Good || CgPlaces.Node(CgState.Chosen).Kind == CgKind.Proposal);

        /// <summary>A law is chosen: what rests on it reaches through the whole graph.</summary>
        static bool AtLaws => CgState.Chosen >= 0 && CgPlaces.Node(CgState.Chosen).IsLaw;

        /// <summary>The box around what one came to see: the open groups with their players, or everything.</summary>
        static Bounds Looked()
        {
            CgBook book = CgBook.Current;
            if (AtStream) return CgStreams.Around(book, book.nodes[CgState.Chosen]);
            if (AtLaws || Array.TrueForAll(CgState.Asked, a => !a)) return Extent(1);
            bool names = Open(book.GroupOf("names")), streams = Open(book.GroupOf("streams"));
            // (the players by name stand over firms and states, the streams under the swarms: those come along)
            bool Seen(string level) => Open(book.GroupOf(level)) || names && (level == "firm" || level == "state") || streams && level == "swarm";
            Bounds box = CgPlaces.Box(n => n.Kind == CgKind.Player ? Seen(n.id) : n.Kind == CgKind.Drive ? Seen(n.level) : n.Group >= 0 && Open(n.Group), 1);
            if (streams) CgStreams.Whole(book, ref box);
            return box;

            static bool Open(int g) => g >= 0 && CgState.Asked[g];
        }

        /// <summary>The box around all that stands or is asked to open, at its place of rest.</summary>
        static Bounds Extent(float blend) => CgPlaces.Box(n => n.IsLaw || n.Kind == CgKind.Player || n.Kind == CgKind.Drive || n.Group >= 0 && CgState.Asked[n.Group], blend);

        /// <summary>The room the frame leaves to the picture, as shares of the screen: left, right, below, above.</summary>
        public static Vector4 Room = new Vector4(0.04f, 0.04f, 0.10f, 0.11f), RoomTall = new Vector4(0.05f, 0.05f, 0.14f, 0.12f);

        /// <summary>The nearest place, under the given angles, from which all corners of a box are inside the room.</summary>
        public static CameraPose Fit(Bounds box, float yaw, float pitch)
        {
            Vector4 room = ScreenLayout.IsPortrait ? RoomTall : Room;
            float up = Mathf.Tan(0.5f * CameraRig.FieldOfView * Mathf.Deg2Rad), side = up * Mathf.Max(0.3f, ScreenLayout.Aspect);
            // the middle of the room, and half its size, as slopes from the eye
            float midX = side * (room.x - room.y), midY = up * (room.z - room.w), halfX = side * (1 - room.x - room.y), halfY = up * (1 - room.z - room.w);
            Quaternion look = Quaternion.Euler(pitch, yaw, 0), back = Quaternion.Inverse(look);
            Vector3 aim = Vector3.zero;
            float far = 1;
            for (int round = 0; round < 24; round++)
            {
                float left = float.MaxValue, right = float.MinValue, low = float.MaxValue, high = float.MinValue, need = 0;
                for (int c = 0; c < 8; c++)
                {
                    Vector3 p = box.center + Vector3.Scale(box.extents, new Vector3((c & 1) == 0 ? -1 : 1, (c & 2) == 0 ? -1 : 1, (c & 4) == 0 ? -1 : 1));
                    Vector3 e = back * (p - box.center) - aim;
                    float z = Mathf.Max(0.1f, e.z + far), x = e.x / z - midX, y = e.y / z - midY;
                    (left, right, low, high) = (Mathf.Min(left, x), Mathf.Max(right, x), Mathf.Min(low, y), Mathf.Max(high, y));
                }

                aim += new Vector3(0.5f * (left + right), 0.5f * (low + high), 0) * far;
                need = Mathf.Max(0.5f * (right - left) / halfX, 0.5f * (high - low) / halfY);
                far *= Mathf.Lerp(1, need, 0.8f);
            }

            return new CameraPose { Target = box.center + look * aim, Yaw = yaw, Pitch = pitch, Distance = far };
        }

        /// <summary>At rest in the graph a drag turns it.</summary>
        void Turn(CameraRig rig)
        {
            bool turning = CgState.Blend > 0.99f && !CgState.Held && !Root.TourActive && CgPlaces.Pulled < 0;
            if (turning) rig.Turns = Tilts;
            else if (turnsOurs) rig.Turns = null;
            turnsOurs = turning;
        }

        // ------------------------------------------------------------------ the pointer

        Vector2 pressedAt;
        int pressed = -1;
        bool down;
        Plane sheet;
        Vector3 grip;

        /// <summary>Points at bodies, chooses one with a click, and pulls one with a drag.</summary>
        void Pointer(CameraRig rig)
        {
            bool free = PointerInput.Available && !HudKit.PointerOverUi() && rig.Cam != null && CgState.Blend > 0.4f && !CgState.Held && (!CameraRig.InputLocked || CgPlaces.Pulled >= 0);
            if (!free && CgPlaces.Pulled < 0)
            {
                // (over the frame's panels: what a row of the list points at stays)
                if (!forced) CgState.Point(CgState.Listed);
                if (!PointerInput.Available || PointerInput.ReleasedThisFrame) down = false;
                return;
            }

            Vector2 at = PointerInput.Position;
            if (CgPlaces.Pulled >= 0)
            {
                Ray r = PointerInput.WorldRay(rig.Cam);
                if (sheet.Raycast(r, out float d)) CgPlaces.Pull(CgPlaces.Pulled, r.GetPoint(d) + grip);
                if (!PointerInput.ReleasedThisFrame && PointerInput.Pressed) return;
                CgPlaces.LetGo();
                CameraRig.InputLocked = false;
                (down, pressed) = (false, -1);
                return;
            }

            int over = Under(rig, at);
            if (over >= 0 || !forced) CgState.Point(over);
            if (PointerInput.PressedThisFrame) (down, pressedAt, pressed) = (true, at, over);
            float far = (at - pressedAt).magnitude;
            float dragPx = (PointerInput.IsXr ? 28f : 8f) * LabelSystem.UiScale;
            if (down && pressed >= 0 && PointerInput.Pressed && far > dragPx && CgState.Blend > 0.99f)
            {
                sheet = new Plane(-rig.Cam.transform.forward, CgPlaces.At[pressed]);
                Ray r = PointerInput.WorldRay(rig.Cam);
                grip = sheet.Raycast(r, out float d) ? CgPlaces.At[pressed] - r.GetPoint(d) : Vector3.zero;
                CgPlaces.Pull(pressed, CgPlaces.At[pressed]);
                CameraRig.InputLocked = true;
                return;
            }

            if (!PointerInput.ReleasedThisFrame || !down) return;
            down = false;
            if (far <= dragPx)
            {
                int pick = over >= 0 ? over : pressed;
                if (pick >= 0 || !PointerInput.IsXr) CgState.Choose(pick);
            }
        }

        /// <summary>A test holds the pointer on a body.</summary>
        bool forced;

        internal void Hold(int node)
        {
            forced = node >= 0;
            CgState.Point(node);
        }

        /// <summary>The body under a point of the screen (or exact 3D hand ray in VR): the nearest whose disc/sphere holds the pointer. -1: none.</summary>
        public int Under(CameraRig rig, Vector2 at)
        {
            if (PointerInput.IsXr)
            {
                Ray ray = PointerInput.WorldRay(rig.Cam);
                float bestT = float.MaxValue;
                int hit = -1;
                for (int i = 0; i < Book.nodes.Length; i++)
                {
                    float r = CgPlaces.Radius[i];
                    if (r <= 0.001f) continue;
                    Vector3 to = CgPlaces.At[i] - ray.origin;
                    float t = Vector3.Dot(to, ray.direction);
                    if (t <= 0.05f || t >= bestT) continue;
                    float tall = CgHeads.Half(i);
                    float hitR = Mathf.Max(tall > 0f ? tall * 1.15f : r * 1.55f, t * 0.024f);
                    float perp2 = (to - ray.direction * t).sqrMagnitude;
                    if (perp2 <= hitR * hitR)
                    {
                        bestT = t;
                        hit = i;
                    }
                }
                return hit;
            }

            foreach (ICgPart p in parts)
                if (p is ICgHits hits && hits.Under(rig, at) is int own && own >= 0) return own;
            var map = new ScreenMap(rig.Cam);
            float best = float.MaxValue;
            int found = -1;
            float least = (PointerInput.IsXr ? 26f : 9f) * LabelSystem.UiScale;
            for (int i = 0; i < Book.nodes.Length; i++)
            {
                float r = CgPlaces.Radius[i];
                if (r <= 0.001f) continue;
                Vector3 p = map.Point(CgPlaces.At[i]);
                if (p.z <= 0) continue;
                float disc = r * rig.PixelsPerUnit(CgPlaces.At[i]), off = ((Vector2)p - at).magnitude;
                // a head is no disc: the pointer is on it anywhere in the upright oval it is drawn in
                float tall = CgHeads.Half(i) * rig.PixelsPerUnit(CgPlaces.At[i]);
                if (tall > 0)
                {
                    float x = (at.x - p.x) / (CgHeads.Broad(i) * tall), y = (at.y - p.y) / tall;
                    if (x * x + y * y > 1) continue;
                    off = 0;
                    disc = tall;
                }

                if (off > Mathf.Max(least, disc)) continue;
                // inside a disc the nearer to the eye wins; beside small ones the nearest to the pointer
                float score = (off <= disc ? 0 : 1000 + off) + p.z;
                if (score >= best) continue;
                best = score;
                found = i;
            }

            return found;
        }
    }
}
