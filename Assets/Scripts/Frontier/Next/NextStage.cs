using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The stage of "What next": the same place and size as the chain's (<see cref="ChainRoot"/>), so that one gives way to the
    /// other without the viewer going anywhere. x is time, west to east; y is up from the ground; z is away from the viewer.
    /// The curtain stands at the year one turned to. West of it the past draws together the further back it lies, as on the
    /// clock; east of it every year ahead has the same room. Main thread.
    /// </summary>
    public static class NextStage
    {
        public static Transform Transform { get; private set; }

        public static bool Ready => Transform != null && NextState.Group != null;

        /// <summary>How much of it is there, 0 to 1.</summary>
        public static float Shown { get; private set; }

        /// <summary>What stood here before has gone, and to the eye too: a light down to 7 of 100 still looks a third as bright. Words wait for this.</summary>
        internal static bool Alone => Shown > 0.985f;

        /// <summary>How far from west to east the river has come in, and how far it has run out, both 0 to 1.</summary>
        public static float Come { get; private set; }

        public static float Gone { get; private set; }

        public static float HalfWidth { get; private set; } = 6.6f;
        public static float Height { get; private set; } = 7.4f;

        /// <summary>The screen is higher than wide.</summary>
        public static bool Upright { get; private set; }

        /// <summary>Raised when the stage changed its shape.</summary>
        public static int Version { get; private set; }

        /// <summary>How high on the screen the words at the top begin (-1 its foot, 1 its top): what is drawn goes dark under them. The bar says it.</summary>
        internal static float Under = 9;

        /// <summary>The year the curtain stands at is written at its foot: the years beside it leave room. The bar says it.</summary>
        internal static bool Footed;

        public static float Distance { get; private set; } = 11;
        public static float PixelsAtOne { get; private set; } = 1300;

        /// <summary>The camera's distance in the first view.</summary>
        public static float Far { get; private set; } = 11.2f;

        // the chain's place, over the middle of the lands
        static readonly Vector3 Place = new Vector3(5.9f, 0f, -11.85f);

        /// <summary>The first view looks down a little and along the river: it goes away into the distance, what may come opens toward the viewer, and one sees that it is a body.</summary>
        const float Pitch = 9f, Yaw = -28f, PitchUpright = 8f, YawUpright = -16f;

        /// <summary>The first time it is reached from the side: the view swings past its place, far enough to see the arms come toward it, and back.</summary>
        const float Swing = -44f, SwingSeconds = 3.4f;

        /// <summary>The wheel stops where one arm fills the screen: a share of the first view's distance.</summary>
        const float Nearest = 0.27f;

        const float FillHigh = 0.785f, FillWide = 0.86f;

        /// <summary>On a phone words stand over it and under it: it takes the middle of the screen, a little lower.</summary>
        const float FillUpright = 0.52f, Lower = 0.30f;

        /// <summary>On a wide screen it stands a little high, over the rivers and the year line at the foot.</summary>
        const float Higher = 0.42f;

        /// <summary>The view turns round a place a little east of the middle: what may come is what one came for.</summary>
        const float Along = 0.35f;

        /// <summary>The height the river runs at, a share of the stage's height, and how thick it gets: its radius at its thickest.</summary>
        const float Middle = 0.49f;

        public static float River => Middle * Height;
        public static float Radius => Upright ? 0.78f : 0.92f;

        /// <summary>Where the far west lies: the river comes from beyond the screen's edge, however wide it is.</summary>
        public static float West => Upright ? -8f : -9f * Mathf.Clamp(ScreenLayout.Aspect, 1.78f, 2.8f);

        /// <summary>Where the year stands that is told (ten years ahead, in a test the year it ends): the curtain's light comes from there and back.</summary>
        public static float Gate => (Upright ? 0.33f : 0.555f) * HalfWidth;

        /// <summary>Past it the light thins to single grains, which end here: farther ahead nothing was tested. The names stand right of the gate.</summary>
        public static float East => Gate + (Upright ? 0.36f : 0.70f);

        /// <summary>Where the river's first measured year lies when there is much of a past.</summary>
        static float Early => -1.12f * HalfWidth;

        // the curtain's stand in the first and in the last year one can turn to
        static float FirstStand => (Upright ? -0.64f : -0.60f) * HalfWidth;
        static float LastStand => (Upright ? -0.34f : -0.14f) * HalfWidth;

        public static Vector3 ToWorld(Vector3 stage) => Transform.TransformPoint(stage);

        internal static void Create(Transform graph)
        {
            GameObject go = new GameObject("What next");
            go.transform.SetParent(graph, false);
            go.transform.localPosition = Place;
            go.SetActive(false);
            Transform = go.transform;
            Shown = Come = Gone = 0;
            arriving = arrived = false;
            swing = -1;
            stoodIn = null;
            FrontierMode.Opening[(int)Mode.Next] = Opening;
            Shape();
        }

        internal static void Clear()
        {
            Transform = null;
            Limit(GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null, false);
            swing = -1;
        }

        static bool arriving, arrived, limited;
        static float swing = -1, free;
        static CameraPose from;

        /// <summary>The picture the swing set out to: it ends where that one is seen from.</summary>
        static NextPicture swingFor;

        /// <summary>The picture that stood on the stage when it last had the screen.</summary>
        static NextPicture? stoodIn;

        /// <summary>The first arrival is under way: it sets the pose in every frame, so the camera is not "flying" and yet not at rest.</summary>
        internal static bool Swinging => swing >= 0;

        /// <summary>A passage leads there: no swing past the first view is added to it.</summary>
        internal static void NoSwing()
        {
            arrived = true;
            swing = -1;
        }

        /// <summary>This way of seeing was chosen, or left.</summary>
        internal static void Turned(bool here)
        {
            arriving = here && !arrived;
            // left in the middle of the way it opens in its first view again
            if (!here && swing >= 0) FrontierMode.Forget(Mode.Next);
            if (!here) swing = -1;
        }

        /// <summary>One smooth move in place of the flight there; whoever takes the view in hand, or flies elsewhere, ends it. A headset is not turned round.</summary>
        static void Arrive(CameraRig rig)
        {
            // the pictures of the six months and of what holds stand flat before the viewer and begin when the camera is there: the swing would only pass over the dark
            if (arriving && rig.Flying && FrontierRoot.Here && rig.XrOrigin == null && NextState.Picture != NextPicture.Months && NextState.Picture != NextPicture.Holds)
            {
                from = rig.Pose;
                swing = 0;
                swingFor = NextState.Picture;
                arrived = true;
            }
            else if (swing >= 0 && (rig.UserActive || rig.Flying)) swing = -1;
            // another picture was chosen on the way: from here straight to where that one is seen from, for the goal would jump under the swing
            else if (swing >= 0 && swingFor != NextState.Picture)
            {
                swing = -1;
                rig.FlyTo(View(), 1.1f);
            }

            arriving = false;
            if (swing < 0) return;
            swing = Mathf.Min(1, swing + GraphTime.Delta / SwingSeconds);
            float e = swing * swing * swing * (swing * (swing * 6 - 15) + 10), i = 1 - e;
            CameraPose to = View();
            float yaw = from.Yaw + Mathf.DeltaAngle(from.Yaw, to.Yaw);
            rig.SetPose(new CameraPose
            {
                Target = Vector3.Lerp(from.Target, to.Target, e), Yaw = i * i * from.Yaw + 2 * e * i * (yaw + Swing) + e * e * yaw,
                Pitch = Mathf.Lerp(from.Pitch, to.Pitch, e), Distance = Mathf.Exp(Mathf.Lerp(Mathf.Log(from.Distance), Mathf.Log(to.Distance), e))
            });
            if (swing >= 1) swing = -1;
        }

        /// <summary>The first view of the tab that is open.</summary>
        static CameraPose View() => NextState.Away ? NextPictures.Now.Pose() : Opening();

        /// <summary>
        /// A picture that is no river has opened: the camera goes to where it is seen from, unless it is bound for that place already. A
        /// swing into this picture ends there by itself and is left alone; one that set out for another picture is ended by this flight,
        /// for its goal would jump under it.
        /// </summary>
        internal static void Look(CameraRig rig, CameraPose to)
        {
            // the stage opens again with the picture that stood there last: whoever opened it has sent the camera to the place it was left in
            if (rig.Flying && Shown < 0.5f && stoodIn == NextState.Picture) return;
            stoodIn = null;
            if (swing >= 0 && swingFor == NextState.Picture || Same(rig.Goal, to)) return;
            rig.FlyTo(to, Passage.Still ? 0 : 1.1f);
        }

        static bool Same(CameraPose a, CameraPose b) =>
            (a.Target - b.Target).sqrMagnitude < 1e-4f && Mathf.Abs(a.Distance - b.Distance) < 1e-2f && Mathf.Abs(Mathf.DeltaAngle(a.Yaw, b.Yaw)) + Mathf.Abs(a.Pitch - b.Pitch) < 0.1f;

        static void Limit(CameraRig rig, bool on)
        {
            if (rig == null || on == limited) return;
            limited = on;
            if (on) free = rig.MinDistance;
            rig.MinDistance = on ? Nearest * Far : free;
        }

        static bool Shape()
        {
            float aspect = ScreenLayout.Aspect;
            bool upright = aspect < 0.95f;
            // on an upright screen it is as wide as that, whatever its shape: the names right of the arms need their share of it
            float half = upright ? Mathf.Clamp(7.65f * aspect, 3.3f, 5.2f) : Mathf.Lerp(5.2f, 6.6f, Mathf.InverseLerp(1.2f, 1.7f, aspect)), high = upright ? 8.2f : 7.4f;
            if (Mathf.Abs(half - HalfWidth) < 0.05f && Mathf.Abs(high - Height) < 0.05f && upright == Upright) return false;
            HalfWidth = half;
            Height = high;
            Upright = upright;
            Version++;
            return true;
        }

        /// <summary>The first view: the whole stage.</summary>
        public static CameraPose Opening()
        {
            float half = Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f), aspect = Mathf.Max(0.3f, ScreenLayout.Aspect);
            Far = Upright ? 0.5f * Height / (FillUpright * half) : Mathf.Max(0.5f * Height / (FillHigh * half), HalfWidth / (FillWide * half * aspect));
            return new CameraPose { Target = ToWorld(new Vector3(Upright ? 0 : Along, 0.5f * Height + (Upright ? Lower : -Higher), 0)), Yaw = Upright ? YawUpright : Yaw, Pitch = Upright ? PitchUpright : Pitch, Distance = Far };
        }

        /// <summary>How high something may stand at a place so that in the first view it stays under the search at the top.</summary>
        public static float Ceiling(float x, float z)
        {
            if (Upright) return 0.985f * Height;
            CameraPose pose = Opening();
            Quaternion turn = Quaternion.Inverse(Quaternion.Euler(pose.Pitch, pose.Yaw, 0));
            Vector3 at = turn * (ToWorld(new Vector3(x, 0, z)) - pose.Target) + Vector3.forward * pose.Distance, up = turn * (ToWorld(Vector3.up) - ToWorld(Vector3.zero));
            float slope = Top * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f);
            return (slope * at.z - at.y) / (up.y - slope * up.z);
        }

        /// <summary>Where the search at the top ends, from the screen's middle to its edge.</summary>
        const float Top = 0.835f;

        /// <summary>How far west something may begin at a height and depth so that in the first view it is on the screen, with a little room beside it.</summary>
        public static float Edge(float y, float z)
        {
            CameraPose pose = Opening();
            Quaternion turn = Quaternion.Inverse(Quaternion.Euler(pose.Pitch, pose.Yaw, 0));
            Vector3 at = turn * (ToWorld(new Vector3(0, y, z)) - pose.Target) + Vector3.forward * pose.Distance, east = turn * (ToWorld(Vector3.right) - ToWorld(Vector3.zero));
            float slope = 0.94f * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f) * Mathf.Max(0.3f, ScreenLayout.Aspect);
            return -(at.x + slope * at.z) / (east.x + slope * east.z);
        }

        internal static void Tick(CameraRig rig)
        {
            float shown = FrontierMode.Shown(Mode.Next);
            Shown = FrontierRoot.Open * shown;
            if (Shown > 0.5f && FrontierMode.Now == Mode.Next) stoodIn = NextState.Picture;
            // it streams in from the west and runs out to the east: whichever way the mode is turning
            if (FrontierMode.Now == Mode.Next)
            {
                Come = Mathf.Max(Come, shown);
                Gone = Mathf.Min(Gone, 1 - shown);
            }
            else Gone = Mathf.Max(Gone, 1 - shown);
            // a passage says itself how far the river has come
            if (Passage.Come >= 0) (Come, Gone) = (Passage.Come, 0);

            bool on = Shown > 0.002f;
            if (!on) Come = Gone = 0;
            if (Transform.gameObject.activeSelf != on) Transform.gameObject.SetActive(on);
            if (Shape() && FrontierMode.Now == Mode.Next && FrontierRoot.Here) rig.FlyTo(View(), 0.8f);
            Arrive(rig);
            Limit(rig, FrontierMode.Now == Mode.Next && FrontierRoot.Here && Shown > 0.5f);
            Distance = Mathf.Max(1e-4f, rig.Pose.Distance);
            PixelsAtOne = rig.Cam != null ? rig.Cam.pixelHeight / (2 * Mathf.Tan(rig.Cam.fieldOfView * Mathf.Deg2Rad * 0.5f)) : 1300;
        }

        // ------------------------------------------------------------------ time

        /// <summary>Where the curtain stands for a year of the group.</summary>
        public static float Curtain(NextBook.Group g, float year)
        {
            int first = g.Casts[0], last = g.Casts[g.Casts.Length - 1];
            return first >= last ? LastStand : Mathf.LerpUnclamped(FirstStand, LastStand, (year - first) / (last - first));
        }

        /// <summary>The year at which the curtain would stand there.</summary>
        public static float YearAt(NextBook.Group g, float x)
        {
            int first = g.Casts[0], last = g.Casts[g.Casts.Length - 1];
            return Mathf.Clamp(first + (x - FirstStand) / (LastStand - FirstStand) * (last - first), first, last);
        }

        /// <summary>Room for a year ahead when the curtain stands at x and so many years are told.</summary>
        public static float PerYear(float x, float told) => (Gate - x) / Mathf.Max(0.5f, told);

        /// <summary>
        /// The past stands still while the light moves over it: each year lies where the light would stand for it. Before the first
        /// forecast it is drawn together the further back it lies, so that all that is known fits on the screen.
        /// x and year of the first forecast, room for a year, the years over which it is drawn together.
        /// </summary>
        public static Vector4 Behind(NextBook.Group g)
        {
            int first = g.Casts[0], last = g.Casts[g.Casts.Length - 1];
            float x = first >= last ? LastStand : FirstStand, per = (LastStand - FirstStand) / Mathf.Max(20, last - first), past = Mathf.Max(1, first - g.First), room = x - Early;
            float lo = 0.05f, hi = 1e4f;
            if (per * past > room)
            {
                for (int i = 0; i < 28; i++)
                {
                    float mid = Mathf.Sqrt(lo * hi);
                    if (per * mid * Mathf.Log(1 + past / mid) > room) hi = mid;
                    else lo = mid;
                }

                hi = lo;
            }

            return new Vector4(x, first, per, hi);
        }

        // ------------------------------------------------------------------ the bed

        /// <summary>The river's bed: how high and how far back it lies at a place. It runs straight: nothing winds that is not in the numbers (WhyNext.hlsl has the same).</summary>
        public static Vector2 Bed(float x) => new Vector2(0, -0.1f);

        /// <summary>How far the arms have parted, 0 at the curtain to 1, a share of the way ahead (WhyNext.hlsl has the same).</summary>
        public static float Part(float ahead01) => 1 - Mathf.Exp(-Mathf.Pow(Mathf.Max(0, ahead01) * 4.6f, 1.55f));
    }
}
