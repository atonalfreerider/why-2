using System.Collections.Generic;
using UnityEngine;

namespace Why.Personal
{
    /// <summary>
    /// The stage of "Your life": it reads whose life it is and lays it on the desk (<see cref="LifeDesk"/>), stands the one head in the
    /// middle of the world and flies the camera when another picture is opened. The pictures themselves are layers of an order above it.
    /// </summary>
    [GraphScenes(GraphScene.Personal)]
    public sealed class LifeStage : GraphLayer
    {
        string[] pastPaths, aheadPaths;
        Head head;
        bool begun;

        /// <summary>A tier below the pictures (from 40 on): they find the desk laid in Prepare and the head standing in Upload.</summary>
        public override int Order => 38;

        public override IEnumerable<string> RequiredTexts => new[] { PersonalProfile.SampleResourcePath, AheadBook.SamplePath };

        void Awake()
        {
            LifeDesk.Clear();
            pastPaths = PersonalProfile.LocalCandidatePaths();
            aheadPaths = AheadBook.Paths();
        }

        public override void Prepare(GraphContext ctx)
        {
            LifeDesk.Past = PersonalProfile.LoadActive(pastPaths, ctx.Text(PersonalProfile.SampleResourcePath));
            LifeDesk.Ahead = AheadBook.Load(aheadPaths, LifeDesk.Past.IsSample, ctx.Text(AheadBook.SamplePath), out bool unreadable);
            LifeDesk.AheadUnreadable = unreadable;
        }

        public override void Upload(GraphContext ctx)
        {
            Debug.Log($"[Why] your life: {(LifeDesk.Past.IsSample ? "the made-up person" : "an own file")}, " +
                      $"{(LifeDesk.Ahead == null ? "nothing worked out ahead" : LifeDesk.Ahead.sample ? "the made-up years ahead" : "own years ahead")}");
            head = new Head(transform, HeadShapes.Anyone, PeoplesData.Blue, 3000, "You");
            if (head.Shape != null)
            {
                float size = LifeDesk.HeadHigh / (head.Shape.Crown.y - head.Shape.Chin.y);
                Quaternion facing = Quaternion.LookRotation(Vector3.right);
                head.Place(facing * (-size * head.Shape.MindAt), facing, size);
            }

            LifeDesk.Head = head;
        }

        /// <summary>The app goes to a view, first of all when everything is loaded: its picture opens and says where the camera flies to.</summary>
        public override void OnFocus(ViewPreset preset)
        {
            LifeDesk.Set(PersonalPresets.PictureOf(preset), !begun);
            CameraRig rig = GraphRoot.Instance.Rig;
            // round the one head a drag turns the eye; the inlet, which lies flat, is also looked down on more; the earlier drawing is moved
            // about as it always was
            rig.Turns = LifeDesk.Picture == LifePicture.Before ? (Vector2?)null
                : LifeDesk.Picture == LifePicture.Narrow ? new Vector2(16, 72) : new Vector2(-4, 60);
            if (LifeDesk.Now != null)
            {
                CameraPose pose = LifeDesk.Now.Pose((float)Screen.width / Mathf.Max(1, Screen.height));
                if (begun) rig.FlyTo(pose, rig.FlightSeconds);
                else rig.SetPose(pose);
            }

            begun = true;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            // over the earlier drawing there is no head; it fades while the camera is on its way, both ways
            head.Alpha = Mathf.MoveTowards(head.Alpha, LifeDesk.Picture == LifePicture.Before ? 0 : 1, GraphTime.Delta / 1.3f);
            head.Shown = head.Alpha > 0;
            if (head.Shown) head.Tick();
        }

        void OnDestroy() => LifeDesk.Clear();
    }
}
