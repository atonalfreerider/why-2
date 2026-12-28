using System.Collections.Generic;
using System.Reflection;
using TMPro;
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
        public static LifeStage Instance { get; private set; }

        string[] pastPaths, aheadPaths;
        /// <summary>The text of the made-up person's years ahead.</summary>
        string madeUp;
        Head head;
        bool begun;

        /// <summary>A tier below the pictures (from 40 on): they find the desk laid in Prepare and the head standing in Upload.</summary>
        public override int Order => 38;

        public override IEnumerable<string> RequiredTexts => new[] { PersonalProfile.SampleResourcePath, AheadBook.SamplePath };

        void Awake()
        {
            Instance = this;
            LifeDesk.Clear();
            pastPaths = PersonalProfile.LocalCandidatePaths();
            aheadPaths = AheadBook.Paths();
            if (!PersonalProfile.Pictured) Hush(true);
        }

        bool hushed;

        /// <summary>
        /// TextMesh Pro writes every letter it has no shape for into the log, and here such a letter may come out of an own file or be typed in
        /// the drawer: while this scene is open it keeps them to itself. It has no switch for that which code may turn.
        /// </summary>
        void Hush(bool on)
        {
            FieldInfo quiet = typeof(TMP_Settings).GetField("m_warningsDisabled", BindingFlags.Instance | BindingFlags.NonPublic);
            TMP_Settings settings = TMP_Settings.instance;
            if (quiet == null || settings == null)
            {
                Debug.LogWarning("[Why] your life: TextMesh Pro cannot be kept from naming letters it lacks");
                return;
            }

            if (on == TMP_Settings.warningsDisabled) return;
            quiet.SetValue(settings, on);
            hushed = on;
        }

        public override void Prepare(GraphContext ctx)
        {
            madeUp = ctx.Text(AheadBook.SamplePath);
            LifeDesk.Past = PersonalProfile.LoadActive(pastPaths, ctx.Text(PersonalProfile.SampleResourcePath));
            LifeDesk.Ahead = AheadBook.Load(aheadPaths, LifeDesk.Past.IsSample, madeUp, out bool unreadable);
            LifeDesk.AheadUnreadable = unreadable;
        }

        /// <summary>Another life is opened while the scene runs (the drawer's Narrate tab), with its own years ahead or none: from now on every picture shows it. Main thread.</summary>
        public void Take(PersonalProfile life)
        {
            LifeDesk.Ahead = AheadBook.Load(AheadBook.PathsFor(life, pastPaths, aheadPaths), life.IsSample, madeUp, out bool unreadable);
            LifeDesk.AheadUnreadable = unreadable;
            LifeDesk.Past = life;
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

        void OnDestroy()
        {
            if (hushed) Hush(false);
            if (Instance == this) Instance = null;
            LifeDesk.Clear();
        }
    }
}
