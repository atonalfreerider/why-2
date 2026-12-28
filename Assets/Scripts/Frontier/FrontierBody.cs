using System;
using UnityEngine;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The lands lie under the eye like a map: a drag pulls them along. The tree and the river of forecasts stand before it like a body, and
    /// the hand does with them what one does with a body: the wheel goes to what is under the cursor, a drag turns the view round it, and
    /// nothing can be pushed out of sight, for the further one backs off, the nearer it comes to where it stood at first.
    /// </summary>
    public sealed class FrontierBody : GraphModule
    {
        /// <summary>How far what one looks at may be pushed aside, in halves of the screen, beyond what coming nearer to things needs.</summary>
        const float Slack = 0.3f;

        /// <summary>Degrees by which one may walk round a thing that was set up to be seen from the front, and look down on it.</summary>
        const float Aside = 55, Above = 45;

        /// <summary>Degrees the eye looks down at least where nothing else is said.</summary>
        const float Under = 5;

        public override int Order => 79;

        /// <summary>The tree or the river of forecasts is before the eye.</summary>
        public static bool Stands { get; private set; }

        // the last frame in which there was something to let go of
        static int busy;

        GraphRoot root;
        Func<Ray, Vector3?> meets;
        Func<CameraPose, CameraPose, CameraPose> keeps;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            Stands = false;
            busy = 0;
            meets = Meets;
            keeps = Keep;
        }

        void Update()
        {
            if (root == null || root.Rig == null) return;
            CameraRig rig = root.Rig;
            Stands = FrontierRoot.Ready && FrontierRoot.Here && FrontierMode.Now != Mode.Where && !root.TourActive;
            if (!Stands)
            {
                // (only its own: "The rules" is a flat drawing before the eye and has a hand of its own)
                if (rig.Body == meets) rig.Body = null;
                if (rig.Keep == keeps) rig.Keep = null;
                return;
            }

            rig.Body = meets;
            rig.Keep = keeps;
            if (Own || FrontierState.Picked != null || ChainState.Shock != null || FrontierState.Placing || FrontierWalk.Running || ChainScene.Now != Scene.None ||
                PersonState.Self != null || HudKit.TypingInField() || NextState.Picked != null || NextState.Example != null || NextState.Stop != null) busy = Time.frameCount;
            // a law is pulled aside like a picture, and somebody in the river has handles of their own
            rig.BodyTurns = ChainScene.Now != Scene.Law && ChainScene.Now != Scene.Years && PersonState.Self == null;
            rig.BodyMinDistance = Own ? 0.12f * rig.Home.Distance : 0.3f;
            // the ring is looked at from below: from there one may look up to it still
            rig.Lowest = Own ? Mathf.Min(Under, rig.Home.Pitch - 8) : Under;
        }

        /// <summary>Escape, with nothing left to let go of: the whole of it stands there again.</summary>
        internal static void Whole()
        {
            GraphRoot root = GraphRoot.Instance;
            if (!Stands || root == null || root.Rig.Flying || Time.frameCount - busy < 3) return;
            CameraPose at = root.Rig.Pose;
            if (!(FrontierMode.Opening[(int)FrontierMode.Now]?.Invoke() is CameraPose first)) return;
            if ((at.Target - first.Target).magnitude > 0.01f * first.Distance || Mathf.Abs(at.Distance / first.Distance - 1) > 0.01f || Mathf.Abs(Mathf.DeltaAngle(at.Yaw, first.Yaw)) + Mathf.Abs(at.Pitch - first.Pitch) > 0.5f)
                FrontierMode.Open();
        }

        void OnDisable()
        {
            Stands = false;
            if (root == null || root.Rig == null) return;
            root.Rig.Body = null;
            root.Rig.Keep = null;
        }

        /// <summary>Something has been set up before the tree, or out of it, to be seen from the front: a pick, the ring, a moat, a look ahead.</summary>
        static bool Own => FrontierMode.Now == Mode.Why && (ChainScene.Before || ChainState.Main != null || ChainState.Land >= 0 || FrontierState.Picked != null);

        /// <summary>The place under the cursor: on the thing it points at, else on the upright plane through what one looks at.</summary>
        Vector3? Meets(Ray ray)
        {
            Camera cam = root.Rig.Cam;
            Transform eye = cam.transform;
            float deep = root.Rig.Pose.Distance;
            Pick pick = ChainScene.Before ? null : FrontierPicks.Near(cam, cam.WorldToScreenPoint(ray.GetPoint(1)));
            if (pick != null) deep = Mathf.Max(2 * cam.nearClipPlane, Vector3.Dot(pick.World - eye.position, eye.forward));
            return new Plane(eye.forward, eye.position + deep * eye.forward).Raycast(ray, out float t) ? ray.GetPoint(t) : (Vector3?)null;
        }

        /// <summary>What becomes of a pose the hand has just made, so that nobody loses what they look at.</summary>
        CameraPose Keep(CameraPose was, CameraPose now)
        {
            // "Who stays", "What we said", "Six months" and "What holds" are pages: a drag or the wheel does not take their forms over the words
            if ((NextState.Picture == NextPicture.Stays || NextState.Picture == NextPicture.Said || NextState.Picture == NextPicture.Months || NextState.Picture == NextPicture.Holds) && FrontierMode.Now == Mode.Next) return root.Rig.Home;
            bool own = Own;
            CameraPose home = own ? root.Rig.Home : FrontierMode.Opening[(int)FrontierMode.Now]?.Invoke() ?? root.Rig.Home;
            float high = Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f), wide = high * Mathf.Max(0.3f, ScreenLayout.Aspect);
            Quaternion look = Quaternion.Euler(0, now.Yaw, 0), back = Quaternion.Inverse(look);
            Vector3 off = back * (now.Target - home.Target), old = back * (was.Target - home.Target), most = new Vector3(wide, high, wide);
            // whoever comes back from somewhere far aside does so bit by bit, never with a jump
            float room = Room(home, now), had = Room(home, was), eases = Mathf.Pow(Mathf.Min(1, was.Distance / Mathf.Max(1e-4f, now.Distance)), 2);
            for (int i = 0; i < 3; i++)
            {
                float far = most[i] * room + eases * Mathf.Max(0, Mathf.Abs(old[i]) - most[i] * had);
                off[i] = Mathf.Clamp(off[i], -far, far);
            }

            now.Target = home.Target + look * off;
            if (!own && FrontierMode.Now == Mode.Why) return now;
            float side = Mathf.Max(Aside, Mathf.Abs(was.Yaw - home.Yaw));
            now.Yaw = home.Yaw + Mathf.Clamp(now.Yaw - home.Yaw, -side, side);
            now.Pitch = Mathf.Min(now.Pitch, Mathf.Max(was.Pitch, home.Pitch + Above));
            return now;
        }

        /// <summary>
        /// How far from the middle of the first view one may look from a distance: closer, everything that view showed can be reached;
        /// back where all of it is seen, and beyond, it stands in the middle again.
        /// </summary>
        static float Room(CameraPose home, CameraPose pose) =>
            Mathf.Max(0, home.Distance - pose.Distance) + Slack * pose.Distance * Mathf.SmoothStep(1, 0, Mathf.InverseLerp(0.8f, 1.25f, pose.Distance / home.Distance));
    }
}
