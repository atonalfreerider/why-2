using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Why
{
    /// <summary>
    /// Orbit camera for a graph spanning many orders of magnitude: exponential zoom toward the cursor,
    /// orbit (right drag), pan (middle drag / shift+left drag / WASD), smooth flights between poses.
    /// Near/far planes follow the zoom level to keep depth precision. Everything works in screen pixels and
    /// the vertical field of view, so it behaves the same on a portrait screen; when the screen flips
    /// orientation, GraphRoot flies it to the current preset's framing for the new shape.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraRig : MonoBehaviour
    {
        /// <summary>Vertical field of view (degrees), set by GraphRoot; view presets frame against it.</summary>
        public const float FieldOfView = 45f;

        public float OrbitSensitivity = 0.25f;
        public float ZoomPerNotch = 0.18f;
        public float MinDistance = 0.02f;
        public float MaxDistance = 400f;

        CameraPose pose, flightFrom, flightTo;
        float flightT = 1, flightDuration = 1;
        bool dragging;

        Camera cam;

        /// <summary>
        /// The camera this rig moves. Resolved on first use: a rig serialized in the scene may be asked for it before its
        /// own Awake (GraphRoot and the modules wake first).
        /// </summary>
        public Camera Cam => cam != null ? cam : cam = GetComponent<Camera>();
        public CameraPose Pose => pose;

        /// <summary>
        /// In a headset: the tracking-space root this rig moves, turns and scales instead of the camera (the head owns
        /// the camera). The pose's target then sits <see cref="XrViewDistance"/> metres in front of the eyes and the
        /// world is scaled by the pose's distance, so every preset becomes a diorama at arm's length.
        /// </summary>
        public Transform XrOrigin { get; private set; }

        /// <summary>Metres from the eyes to the pose's target in a headset.</summary>
        public const float XrViewDistance = 1.1f;

        /// <summary>Steepest downward look (degrees) a headset pose asks for; presets that look straight down are tilted up.</summary>
        public const float XrMaxPitch = 28f;

        /// <summary>World units per metre in a headset (the origin's uniform scale).</summary>
        public float XrScale => pose.Distance / XrViewDistance;

        // head position in tracking space and the yaw the head faced when recentred
        Vector3 xrHead = new Vector3(0, 1.6f, 0);
        float xrHeadYaw;
        Vector3 lastCamPos;
        Quaternion lastCamRot;
        bool userActivePending;
        public bool Flying => flightT < 1;

        /// <summary>How much of the flight's time is up (0 to 1) and how long it takes.</summary>
        public float FlightShare => flightT;
        public float FlightSeconds => flightDuration;

        /// <summary>
        /// The camera is on its way to another view. Until it is there, or a hand takes it, nothing it leaves behind can call it back: what
        /// stood on the stage goes now, and would fly home as it always does.
        /// </summary>
        public bool Leaving
        {
            get => leaving > 0;
            set => leaving = value ? 0.3f : 0;
        }

        float leaving;

        /// <summary>Where it will come to rest: the end of its flight, else where it is.</summary>
        public CameraPose Goal => flightT < 1 ? flightTo : pose;

        /// <summary>
        /// Solid ground under a ray (world space), or null where there is none: with it, zooming goes to the place under the
        /// cursor and dragging holds it. Null: the target's height plane stands in (<see cref="Hit"/>).
        /// </summary>
        public System.Func<Ray, Vector3?> Ground { get; set; }

        /// <summary>Height of the ground under a world point: the camera stays above it, and its target settles on it close up.</summary>
        public System.Func<Vector3, float> Floor { get; set; }

        /// <summary>How close the wheel may go where there is ground to stand on (<see cref="Ground"/>).</summary>
        public float GroundMinDistance { get; set; } = 0.0016f;

        /// <summary>
        /// A body that stands upright before the camera and is looked at from the side: the place on it under a ray of the screen. With it
        /// the wheel goes to what is under the cursor, a plain drag turns the view round it (<see cref="BodyTurns"/>), and a drag with the middle
        /// button moves it across the screen. Null: the world lies flat, as a map does.
        /// </summary>
        public System.Func<Ray, Vector3?> Body { get; set; }

        /// <summary>Whether a plain drag turns the view round a <see cref="Body"/>; else what stands on the stage takes drags itself.</summary>
        public bool BodyTurns { get; set; }

        /// <summary>How close the wheel may go to a <see cref="Body"/>.</summary>
        public float BodyMinDistance { get; set; } = 0.3f;

        /// <summary>Degrees the eye looks down at least on a <see cref="Body"/>; below zero it looks up to it.</summary>
        public float Lowest { get; set; } = 5;

        /// <summary>What becomes of a pose the hand has just made, given the one before it. Null: it stays as it is.</summary>
        public System.Func<CameraPose, CameraPose, CameraPose> Keep { get; set; }

        /// <summary>The pose the app asked for last, where a flight ends: a hand that moves the camera from there does not change it.</summary>
        public CameraPose Home { get; private set; }

        float Closest => Ground != null ? GroundMinDistance : Body != null ? BodyMinDistance : MinDistance;

        /// <summary>
        /// While one thing stands in the middle of the picture and is looked at from all sides: a drag with any button turns about it,
        /// between these two tilts (degrees, the lower one first), the wheel comes nearer, and nothing pulls it out of the picture.
        /// Null: the ground is held (<see cref="Hit"/>).
        /// </summary>
        public Vector2? Turns { get; set; }

        // left drag: the ground point under the cursor when the button went down stays under it
        Vector3 held;
        bool holding, holdMoved, turning;
        Vector2 holdStart;

        /// <summary>True when the left button now going up moved the ground (a drag, so not a click).</summary>
        public bool DraggedGround { get; private set; }

        /// <summary>Incremented whenever the camera moves; label layout caches against it.</summary>
        public int Version { get; private set; }

        int widthSeen, heightSeen;

        /// <summary>
        /// Set while a recording plays the walkthrough (Why > Capture): the mouse and keyboard do not steer, and nothing
        /// counts as the viewer taking over.
        /// </summary>
        public static bool InputLocked { get; set; }

        /// <summary>True while the user is actively steering (the director pauses autoplay).</summary>
        public bool UserActive { get; private set; }

        void Awake()
        {
            pose = new CameraPose { Target = Vector3.zero, Yaw = 0, Pitch = 60, Distance = 10 };
            Apply();
        }

        public void SetPose(CameraPose p)
        {
            if (Leaving) return;
            pose = Home = p;
            flightT = 1;
            Apply();
        }

        public void FlyTo(CameraPose p, float seconds)
        {
            if (Leaving) return;
            if (seconds <= 0)
            {
                SetPose(p);
                return;
            }

            flightFrom = pose;
            flightTo = Home = p;
            // take the short way around
            flightTo.Yaw = flightFrom.Yaw + Mathf.DeltaAngle(flightFrom.Yaw, flightTo.Yaw);
            flightDuration = seconds;
            flightT = 0;
        }

        /// <summary>Hands the rig a tracking-space origin to drive (headset); see <see cref="XrOrigin"/>.</summary>
        public void AttachXr(Transform origin)
        {
            XrOrigin = origin;
            Apply();
        }

        /// <summary>
        /// Makes where the head is now (position in tracking space, facing) the reference the poses are framed from:
        /// the target appears straight ahead of the current gaze.
        /// </summary>
        public void RecenterXr(Vector3 headLocal, float headYaw)
        {
            xrHead = headLocal;
            xrHeadYaw = headYaw;
            Apply();
        }

        /// <summary>Headset locomotion: moves the target by a world-space offset.</summary>
        public void XrMove(Vector3 world)
        {
            if (world.sqrMagnitude <= 0) return;
            CancelFlight();
            pose.Target += world;
            userActivePending = true;
        }

        /// <summary>Headset zoom: scales the distance (and the world) by a factor, keeping a world point fixed.</summary>
        public void XrZoom(float factor, Vector3 pivot)
        {
            float d = Mathf.Clamp(pose.Distance * factor, MinDistance, Mathf.Max(MaxDistance, pose.Distance));
            factor = d / pose.Distance;
            if (Mathf.Approximately(factor, 1)) return;
            CancelFlight();
            pose.Target = pivot + (pose.Target - pivot) * factor;
            pose.Distance = d;
            userActivePending = true;
        }

        /// <summary>
        /// Headset twist: turns the world by some degrees (clockwise seen from above) around a world point, as when both
        /// hands rotate what they hold.
        /// </summary>
        public void XrTwist(float degrees, Vector3 pivot)
        {
            if (Mathf.Abs(degrees) < 1e-4f) return;
            CancelFlight();
            // the world turning by +d is the eye orbiting the pivot by -d
            Quaternion q = Quaternion.Euler(0, -degrees, 0);
            pose.Target = pivot + q * (pose.Target - pivot);
            pose.Yaw -= degrees;
            userActivePending = true;
        }

        /// <summary>Headset turn: orbits the world around the target.</summary>
        public void XrTurn(float degrees)
        {
            CancelFlight();
            pose.Yaw += degrees;
            userActivePending = true;
        }

        void Update()
        {
            UserActive = userActivePending;
            userActivePending = false;
            if (XrOrigin == null && !InputLocked) HandleInput();

            if (flightT < 1)
            {
                flightT = Mathf.Min(1, flightT + GraphTime.Delta / flightDuration);
                float e = flightT * flightT * flightT * (flightT * (flightT * 6 - 15) + 10);
                pose.Target = Vector3.Lerp(flightFrom.Target, flightTo.Target, e);
                pose.Yaw = Mathf.Lerp(flightFrom.Yaw, flightTo.Yaw, e);
                pose.Pitch = Mathf.Lerp(flightFrom.Pitch, flightTo.Pitch, e);
                // zoom out a little mid-flight so long journeys keep context
                float lift = 1f + 0.35f * Mathf.Sin(e * Mathf.PI) *
                    Mathf.Clamp01(Vector3.Distance(flightFrom.Target, flightTo.Target) / Mathf.Max(flightTo.Distance, 0.01f));
                pose.Distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(flightFrom.Distance), Mathf.Log(flightTo.Distance), e)) * lift;
            }
            else if (Leaving) leaving -= GraphTime.Delta;

            Settle();
            Apply();
        }

        /// <summary>The world point under a screen point: the ground, else the target's height plane.</summary>
        Vector3? Hit(Vector2 screen, float planeY)
        {
            Ray ray = Cam.ScreenPointToRay(screen);
            if (Body != null) return Body(ray);
            Vector3? ground = Ground?.Invoke(ray);
            if (ground.HasValue) return ground;
            Plane plane = new Plane(Vector3.up, new Vector3(0, planeY, 0));
            return plane.Raycast(ray, out float hit) && hit < pose.Distance * 50f ? ray.GetPoint(hit) : (Vector3?)null;
        }

        /// <summary>Plain left drag: hold the place under the cursor and pull the world along; turn the view round what stands upright.</summary>
        void HoldGround(Mouse mouse, bool overUi, bool shift)
        {
            Vector2 at = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                holdMoved = false;
                turning = Body != null;
                Vector3? hit = overUi || shift || turning ? null : Hit(at, pose.Target.y);
                holding = hit.HasValue || turning && BodyTurns && !overUi && !shift;
                holdStart = at;
                if (hit.HasValue) held = hit.Value;
            }

            if (!holding) return;
            if (!mouse.leftButton.isPressed)
            {
                DraggedGround = holdMoved;
                holding = false;
                return;
            }

            DraggedGround = false;
            // a click may wobble a few pixels
            if (!holdMoved && (at - holdStart).magnitude < 6) return;
            if (!holdMoved)
            {
                holdMoved = true;
                CancelFlight();
            }

            if (turning)
            {
                Vector2 way = mouse.delta.ReadValue();
                if (way.sqrMagnitude <= 0) return;
                pose.Yaw += way.x * OrbitSensitivity;
                pose.Pitch = Mathf.Clamp(pose.Pitch - way.y * OrbitSensitivity, Lowest, 89.5f);
                UserActive = true;
                return;
            }

            Ray ray = Cam.ScreenPointToRay(at);
            Plane plane = new Plane(Vector3.up, held);
            if (!plane.Raycast(ray, out float t) || t > pose.Distance * 30f) return;
            Vector3 move = held - ray.GetPoint(t);
            move.y = 0;
            pose.Target += Vector3.ClampMagnitude(move, pose.Distance * 2f);
            UserActive = true;
        }

        void HandleInput()
        {
            Mouse mouse = Mouse.current;
            Keyboard kb = Keyboard.current;
            if (mouse == null) return;

            CameraPose before = pose;
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Vector2 delta = mouse.delta.ReadValue();
            bool shift = kb != null && kb.shiftKey.isPressed;
            if (Turns is Vector2 tilts)
            {
                TurnAbout(mouse, overUi, delta, tilts);
                // + and - come nearer here as everywhere; moving sideways stays off
                if (!overUi && !UI.HudKit.TypingInField()) ZoomKeys(kb);
                return;
            }

            HoldGround(mouse, overUi, shift);

            if (mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame ||
                (shift && mouse.leftButton.wasPressedThisFrame))
            {
                dragging = !overUi;
            }

            if (!mouse.rightButton.isPressed && !mouse.middleButton.isPressed && !(shift && mouse.leftButton.isPressed))
            {
                dragging = false;
            }

            if (dragging && mouse.rightButton.isPressed && delta.sqrMagnitude > 0)
            {
                CancelFlight();
                pose.Yaw += delta.x * OrbitSensitivity;
                pose.Pitch = Mathf.Clamp(pose.Pitch - delta.y * OrbitSensitivity, Body != null ? Lowest : 5, 89.5f);
                UserActive = true;
            }

            if (dragging && (mouse.middleButton.isPressed || (shift && mouse.leftButton.isPressed)) &&
                delta.sqrMagnitude > 0)
            {
                CancelFlight();
                float unitsPerPixel = 2f * pose.Distance * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) /
                                      Mathf.Max(Screen.height, 1);
                Vector3 right = transform.right;
                Vector3 fwd = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                if (fwd.sqrMagnitude < 1e-4f) fwd = Vector3.ProjectOnPlane(transform.up, Vector3.up).normalized;
                if (Body != null) fwd = transform.up;
                pose.Target -= (right * delta.x + fwd * delta.y) * unitsPerPixel;
                UserActive = true;
            }

            float scroll = overUi ? 0 : mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f)
            {
                CancelFlight();
                // Windows reports 120 per wheel notch, other platforms ~1
                float notches = Mathf.Abs(scroll) > 20 ? scroll / 120f : scroll;
                float factor = Mathf.Exp(-notches * ZoomPerNotch);
                ZoomTowardCursor(factor, mouse.position.ReadValue());
                UserActive = true;
            }

            if (kb != null && !overUi && !UI.HudKit.TypingInField())
            {
                Vector3 move = Vector3.zero;
                Vector3 fwd = Body != null ? transform.up : Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
                if (kb.wKey.isPressed && !Frontier.ChainShift.TakesKey) move += fwd;
                if (kb.sKey.isPressed) move -= fwd;
                if (kb.dKey.isPressed) move += transform.right;
                if (kb.aKey.isPressed) move -= transform.right;
                if (kb.eKey.isPressed) move += Vector3.up;
                if (kb.qKey.isPressed) move -= Vector3.up;
                if (move.sqrMagnitude > 0)
                {
                    CancelFlight();
                    pose.Target += move.normalized * (pose.Distance * 0.8f * GraphTime.Delta);
                    UserActive = true;
                }

                ZoomKeys(kb);
            }

            if (UserActive && Keep != null) pose = Keep(before, pose);
        }

        void ZoomKeys(Keyboard kb)
        {
            if (kb == null) return;
            if (kb.equalsKey.isPressed || kb.numpadPlusKey.isPressed) Zoom(Mathf.Exp(-1.5f * GraphTime.Delta));
            if (kb.minusKey.isPressed || kb.numpadMinusKey.isPressed) Zoom(Mathf.Exp(1.5f * GraphTime.Delta));
        }

        /// <summary>A drag turns about what stands in the middle, the wheel comes nearer to it (<see cref="Turns"/>).</summary>
        void TurnAbout(Mouse mouse, bool overUi, Vector2 delta, Vector2 tilts)
        {
            Vector2 at = mouse.position.ReadValue();
            dragging = false;
            if (mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame || mouse.middleButton.wasPressedThisFrame) (holding, holdMoved, holdStart) = (!overUi, false, at);
            bool down = mouse.leftButton.isPressed || mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            DraggedGround = holding && !down && holdMoved;
            holding &= down;
            // a click may wobble a few pixels
            holdMoved |= holding && (at - holdStart).magnitude >= 6;
            if (holding && holdMoved && delta.sqrMagnitude > 0)
            {
                CancelFlight();
                pose.Yaw += delta.x * OrbitSensitivity;
                pose.Pitch = Mathf.Clamp(pose.Pitch - delta.y * OrbitSensitivity, Mathf.Min(tilts.x, pose.Pitch), Mathf.Max(tilts.y, pose.Pitch));
                UserActive = true;
            }

            float scroll = overUi ? 0 : mouse.scroll.ReadValue().y;
            if (Mathf.Abs(scroll) > 0.01f) Zoom(Mathf.Exp(-(Mathf.Abs(scroll) > 20 ? scroll / 120f : scroll) * ZoomPerNotch));
        }

        void Zoom(float factor)
        {
            CancelFlight();
            // a view framed beyond the limit (the stack, a story's cross-section) zooms in from where it stands, not from the limit
            pose.Distance = Mathf.Clamp(pose.Distance * factor, Closest, Mathf.Max(MaxDistance, pose.Distance));
            UserActive = true;
        }

        /// <summary>Exponential zoom that keeps the place under the cursor fixed: the ground, or a point of the target's plane.</summary>
        void ZoomTowardCursor(float factor, Vector2 screen)
        {
            float newDistance = Mathf.Clamp(pose.Distance * factor, Closest, Mathf.Max(MaxDistance, pose.Distance));
            factor = newDistance / pose.Distance;
            Vector3? hit = Hit(screen, pose.Target.y);
            if (hit.HasValue) pose.Target = hit.Value + (pose.Target - hit.Value) * factor;
            pose.Distance = newDistance;
        }

        /// <summary>
        /// Where there is ground, the target comes down to it as the camera nears (from afar it may hang over a valley) and
        /// the eye never goes under it.
        /// </summary>
        void Settle()
        {
            if (Floor == null || Flying) return;
            float ground = Floor(pose.Target);
            if (float.IsNaN(ground)) return;
            float above = pose.Target.y - ground;
            float room = 0.35f * pose.Distance;
            if (pose.Distance < 3f && Mathf.Abs(above) > 0)
            {
                // close up the target sits on the ground, far out it may stay where the view put it
                float k = Mathf.InverseLerp(3f, 0.6f, pose.Distance);
                float want = ground + Mathf.Clamp(above, -room * (1 - k), room * (1 - k));
                pose.Target.y = Mathf.MoveTowards(pose.Target.y, want, Mathf.Max(Mathf.Abs(pose.Target.y - want) * 10f, 0.02f * pose.Distance) * GraphTime.Delta);
            }

            Vector3 eye = pose.Target - Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * Vector3.forward * pose.Distance;
            float under = Floor(eye) + 0.12f * pose.Distance - eye.y;
            if (under > 0)
            {
                float sin = Mathf.Clamp((eye.y + under - pose.Target.y) / pose.Distance, -1, 0.9999f);
                pose.Pitch = Mathf.Clamp(Mathf.Max(pose.Pitch, Mathf.Asin(sin) * Mathf.Rad2Deg), 5, 89.5f);
            }
        }

        void CancelFlight()
        {
            flightT = 1;
            leaving = 0;
        }

        void Apply()
        {
            if (XrOrigin != null)
            {
                ApplyXr();
                return;
            }

            Quaternion rot = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            Vector3 pos = pose.Target - rot * Vector3.forward * pose.Distance;
            // a resized window counts as a move: every name chooses its place anew
            if (pos != transform.position || rot != transform.rotation || Cam.pixelWidth != widthSeen || Cam.pixelHeight != heightSeen)
            {
                transform.SetPositionAndRotation(pos, rot);
                widthSeen = Cam.pixelWidth;
                heightSeen = Cam.pixelHeight;
                Version++;
            }

            Cam.nearClipPlane = Mathf.Max(Ground != null ? 0.00004f : 0.0005f, pose.Distance * (Ground != null && pose.Distance < 0.05f ? 0.03f : 0.01f));
            Cam.farClipPlane = Mathf.Max(100f, pose.Distance * 400f);
        }

        /// <summary>
        /// Headset placement: the eye sits where the pose's camera would (pitch limited to a comfortable downward look),
        /// the origin is turned by the pose's yaw only (the horizon stays level) and scaled so the target is
        /// <see cref="XrViewDistance"/> metres away. The head moves freely inside it.
        /// </summary>
        void ApplyXr()
        {
            float s = XrScale;
            float pitch = Mathf.Clamp(pose.Pitch, 5f, XrMaxPitch);
            Vector3 eye = pose.Target - Quaternion.Euler(pitch, pose.Yaw, 0) * Vector3.forward * pose.Distance;
            Quaternion yaw = Quaternion.Euler(0, pose.Yaw - xrHeadYaw, 0);
            Vector3 origin = eye - yaw * (xrHead * s);
            XrOrigin.SetPositionAndRotation(origin, yaw);
            XrOrigin.localScale = Vector3.one * s;

            // clip planes in world units: 4 cm in front of the eyes, far enough for the whole graph
            Cam.nearClipPlane = Mathf.Max(1e-4f, 0.04f * s);
            Cam.farClipPlane = Mathf.Max(100f, pose.Distance * 400f);

            // the head moves every frame: labels re-place whenever the eye does
            if (transform.position != lastCamPos || transform.rotation != lastCamRot)
            {
                lastCamPos = transform.position;
                lastCamRot = transform.rotation;
                Version++;
            }
        }

        /// <summary>Screen pixels per world unit at a world position (for sizing labels).</summary>
        public float PixelsPerUnit(Vector3 world)
        {
            float depth = Vector3.Dot(world - transform.position, transform.forward);
            if (depth <= 1e-5f) return 0;
            return Cam.pixelHeight / (2f * depth * Mathf.Tan(Cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
        }
    }
}
