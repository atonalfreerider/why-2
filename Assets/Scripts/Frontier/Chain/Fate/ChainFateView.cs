using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The camera of <see cref="ChainFateStage"/> and the hand on it. As long as the stage is on, only the stage sends the camera: whoever else sets
    /// out (the tree after something was picked, a screen that was turned) finds it back in its place in the same frame. A hand turns the crowns
    /// round their stems, and they swing back when it lets go; the wheel or two fingers bring them nearer. Main thread.
    /// </summary>
    internal sealed class ChainFateView
    {
        /// <summary>How near and how far one may go, in parts of the distance the stage is made for.</summary>
        const float Nearest = 0.55f, Furthest = 1.30f;

        /// <summary>Degrees a crown turns for a point the hand goes, and at most; how firmly it swings back, and how soon it comes to rest.</summary>
        const float PerPoint = 0.22f, Most = 42, Firm = 26, Rest = 8;

        CameraPose from, to;
        float flown = 1, seconds = 1, zoom = 1, wants = 1, pulled, pace;
        Vector2 aside, goes;
        bool held;

        /// <summary>How far the crowns are turned, in degrees.</summary>
        public float Turned => Most * (float)System.Math.Tanh(pulled / Most);

        /// <summary>A hand is on them, or they still swing.</summary>
        public bool Moves => held || Mathf.Abs(pulled) > 0.2f;

        /// <summary>The camera is where it belongs.</summary>
        public bool There => flown >= 1;

        /// <summary>The headset moves by itself; and once another view is asked for the camera is no longer the stage's.</summary>
        static bool Mine(CameraRig rig) => rig.XrOrigin == null && FrontierMode.Now == Mode.Why && GraphRoot.Instance.CurrentPreset != null && GraphRoot.Instance.CurrentPreset.Id == FrontierRoot.View;

        /// <summary>Sets out for a place before the stage.</summary>
        public void Fly(CameraRig rig, CameraPose there, float takes)
        {
            from = rig.Pose;
            from.Yaw = there.Yaw + Mathf.DeltaAngle(there.Yaw, from.Yaw);
            (to, seconds, flown, zoom, wants) = (there, takes, 0, 1, 1);
            aside = goes = Vector2.zero;
            if (rig.XrOrigin != null) rig.FlyTo(there, takes);
        }

        /// <param name="waits">What it flies to is not there yet.</param>
        public void Tick(CameraRig rig, bool waits, float dt)
        {
            if (!waits) flown = Mathf.Min(1, flown + dt / seconds);
            float near = 1 - Mathf.Exp(-9 * dt);
            zoom = Mathf.Lerp(zoom, wants, near);
            aside = Vector2.Lerp(aside, goes, near);
            if (!held)
            {
                pace += (-Firm * pulled - Rest * pace) * Mathf.Min(dt, 0.05f);
                pulled += pace * Mathf.Min(dt, 0.05f);
                if (Mathf.Abs(pulled) < 0.05f && Mathf.Abs(pace) < 0.05f) pulled = pace = 0;
            }

            Hold(rig);
        }

        /// <summary>Puts the camera where it is to be at this moment, whoever moved it meanwhile.</summary>
        public void Hold(CameraRig rig)
        {
            if (!Mine(rig)) return;
            float t = flown * flown * flown * (flown * (6 * flown - 15) + 10);
            Quaternion look = Quaternion.Euler(to.Pitch, to.Yaw, 0);
            CameraPose there = new CameraPose { Target = to.Target + look * new Vector3(aside.x, aside.y, 0), Distance = to.Distance * zoom, Yaw = to.Yaw, Pitch = to.Pitch };
            if (t >= 1)
            {
                rig.SetPose(there);
                return;
            }

            // the eye goes straight there; how far off that is which it looks at says nothing of the way
            Vector3 eye = Vector3.Lerp(Eye(from), Eye(there), t);
            CameraPose pose = new CameraPose { Distance = Mathf.Lerp(from.Distance, there.Distance, t), Yaw = Mathf.Lerp(from.Yaw, there.Yaw, t), Pitch = Mathf.Lerp(from.Pitch, there.Pitch, t) };
            pose.Target = eye + Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * Vector3.forward * pose.Distance;
            rig.SetPose(pose);
        }

        static Vector3 Eye(CameraPose p) => p.Target - Quaternion.Euler(p.Pitch, p.Yaw, 0) * Vector3.forward * p.Distance;

        // ---------------------------------------------------------------- the hand

        /// <summary>The hand went so many points to the right.</summary>
        public void Pull(float points)
        {
            if (!held) pulled = Turned;
            held = true;
            pace = 0;
            pulled += PerPoint * points;
        }

        public void LetGo() => held = false;

        /// <summary>So many times nearer (less than 1) or further; what lies under this place of the screen stays under it.</summary>
        public void Zoom(float times, Vector2 at)
        {
            if (flown < 1) return;
            float half = to.Distance * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f), was = wants;
            Vector2 from = (at - 0.5f * new Vector2(Screen.width, Screen.height)) / (0.5f * Screen.height) * half;
            wants = Mathf.Clamp(wants * times, Nearest, Furthest);
            goes += from * (was - wants);
            float room = Mathf.Max(0, 1 - wants) * half;
            goes = new Vector2(Mathf.Clamp(goes.x, -room * Screen.width / Screen.height, room * Screen.width / Screen.height), Mathf.Clamp(goes.y, -room, room));
        }
    }
}
