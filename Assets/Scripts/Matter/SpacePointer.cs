using System.Collections.Generic;
using UnityEngine;
using Why.Causes;
using Why.Laws;
using Why.UI;

namespace Why.Matter
{
    /// <summary>
    /// The blades of space and the icons over them answer to the pointer. What is under it lights up: a blade, an icon with the line that leads from it to our
    /// own line, and the blade with its icon. A pointer that rests there (or stands on a name) gets a small card with a name, a size and one sentence, and a
    /// click goes there. A finger has no pointer that rests: on an upright screen the first tap brings the card, which then stays, with a word that leads there and
    /// a cross. Whoever goes there sees the icon together with the moment on our own line that it stands for, and of a blade all; the title then says what it is, and
    /// leads back (<see cref="Hud.Near"/>).
    /// </summary>
    public sealed class SpacePointer
    {
        /// <summary>Under the HUD's own cards (its overlay is 200).</summary>
        const int CanvasOrder = 190;

        /// <summary>A pointer that has moved less than so far (px at 1080p) for so long (seconds) rests.</summary>
        const float RestPx = 5, RestSeconds = 0.22f;

        /// <summary>Farther than this between press and release it was a drag, not a click.</summary>
        const float ClickSlopPx = 6;

        /// <summary>What a click goes to fills this much of the picture's breadth and height, but no nearer than so many radii of an icon.</summary>
        const float FillsWide = 0.62f, FillsHigh = 0.5f, Radii = 9, FlySeconds = 1.6f;

        const float LightSpeed = 7;

        /// <summary>The pointer is on a blade of space, an icon, its line or its name.</summary>
        public static bool OnBlade => Over != null;

        /// <summary>What it is on, or what a tap holds; or null.</summary>
        public static SpaceShell Over { get; private set; }

        static SpacePointer current;

        HudTooltip card;
        SpaceShell over, lit, held;
        SpaceSight.Hit hit;
        Vector3 heldAt;
        float light, still;
        Vector2 last = new Vector2(-1, -1), rested, pressedAt;
        bool looked, pressing, dragged;
        int camera = -1, law = -1;
        string view;
        readonly List<Vector3> seen = new List<Vector3>();

        public void Build(Transform parent)
        {
            card = new HudTooltip(UiFactory.CreateCanvas("SpaceCard", CanvasOrder, parent).transform);
            current = this;
        }

        public void Drop()
        {
            if (current != this) return;
            current = null;
            Over = null;
        }

        /// <summary>Follows the pointer. Returns the blade to light and how much, as Why/SpaceBlade's _Hover takes it.</summary>
        public Vector4 Tick(CameraRig rig, SpaceSight sight, IReadOnlyList<SpaceShell> shells, bool may)
        {
            float dt = GraphTime.Delta;
            SpaceShell named = null;
            if (view != GraphRoot.Instance.CurrentPreset?.Id)
            {
                view = GraphRoot.Instance.CurrentPreset?.Id;
                held = null;
            }

            if (!may || rig == null || rig.Cam == null || !PointerInput.Available || PointerInput.IsXr || CameraRig.InputLocked)
            {
                over = held = null;
                pressing = false;
                last = new Vector2(-1, -1);
            }
            else
            {
                Vector2 at = PointerInput.Position;
                bool ui = HudKit.PointerOverUi();
                LabelSpec label = ui ? null : GraphRoot.Instance.Labels.Hovered;
                // a number is its blade; what stands between two blades (x10) is only written on them
                SpaceShell numbered = Numbered(label, shells);
                if (label != null && label.Mark && numbered == null) label = null;
                Click(rig, at, ui || label != null);
                named = numbered ?? MatterBodiesLayer.Named(label);
                // (an equation before a blade or an icon has the pointer, and so has the map of the present)
                bool answers = !ui && label == null && !dragged && rig.Cam.pixelRect.Contains(at) && !RootsLayer.Pointed && !CausesLayer.OnFormula &&
                               !FirstGlance.OnLand(rig, rig.Cam.ScreenPointToRay(at));
                SpaceShell thing = null;
                bool onBody = answers && MatterBodiesLayer.Under(rig, at, out thing);
                if (onBody) over = thing;
                if (!answers) over = null;
                else if (!onBody && (!looked || at != last || rig.Version != camera || SpaceLaw.Version != law))
                    over = sight.Look(rig.Cam, at, out hit) && !BehindLife(rig.Cam, sight, at) ? shells[hit.Shell] : null;
                looked = answers && !onBody;
                camera = rig.Version;
                law = SpaceLaw.Version;
                last = at;
                still = (at - rested).sqrMagnitude < RestPx * RestPx * LabelSystem.UiScale * LabelSystem.UiScale ? still + dt : 0;
                if (still == 0) rested = at;
            }

            SpaceShell now = held ?? named ?? over;
            Over = now;
            if (now != null && now != lit)
            {
                lit = now;
                light = 0;
            }

            light = Mathf.MoveTowards(light, now != null ? 1 : 0, LightSpeed * dt);
            if (light <= 0 && now == null) lit = null;
            Card(rig, now, named != null || still > RestSeconds, dt);
            return lit != null ? new Vector4((float)lit.Size, light * light * (3 - 2 * light), 0, 0) : new Vector4(-99, 0, 0, 0);
        }

        void Card(CameraRig rig, SpaceShell shell, bool rests, float dt)
        {
            if (card == null) return;
            if (shell == null || card.Held && held == null || held == null && !rests && !card.IsShowing(shell)) card.Hide();
            else if (!card.IsShowing(shell)) card.Show(shell, shell.Name, Wide(shell), shell.Says, true);
            if (held != null && !card.Held) card.Hold("Go there \u203a", () => Go(GraphRoot.Instance.Rig, held), () => held = null);
            Rect thing = shell == null || rig == null || rig.Cam == null ? default : MatterBodiesLayer.OnScreen(rig, shell);
            if (held != null && thing.width <= 0)
            {
                Vector2 at = rig.Cam.WorldToScreenPoint(heldAt);
                thing = new Rect(at - 8 * Vector2.one, 16 * Vector2.one);
            }

            float scale = Mathf.Max(UiFactory.CanvasScale, 1e-4f);
            card.Tick(last / scale, UiFactory.CanvasSize, dt, new Rect(thing.position / scale, thing.size / scale));
        }

        /// <summary>How wide it is, and of a blade also the number that stands at its rim.</summary>
        static string Wide(SpaceShell shell) => shell.Wide + (shell.Round != null && shell.Size > 0.5 ? " \u00b7 " + SpaceTens.Power(shell.Size, true) : "");

        /// <summary>The blade whose number a name on the screen is, or null.</summary>
        static SpaceShell Numbered(LabelSpec label, IReadOnlyList<SpaceShell> shells)
        {
            if (SpaceTens.Named(label) is not { } size) return null;
            foreach (SpaceShell shell in shells)
                if (System.Math.Abs(shell.Size - size) < 0.01) return shell;

            return null;
        }

        /// <summary>A click (not a drag, not on a name, not over the UI) goes to what it is on; where there is nothing it lets go of what a tap held.</summary>
        void Click(CameraRig rig, Vector2 at, bool elsewhere)
        {
            float slop = ClickSlopPx * LabelSystem.UiScale;
            if (PointerInput.PressedThisFrame)
            {
                pressing = !elsewhere;
                pressedAt = at;
            }

            bool moved = (at - pressedAt).sqrMagnitude > slop * slop;
            dragged = PointerInput.Pressed && (dragged || (pressing && moved));
            if (!PointerInput.ReleasedThisFrame) return;
            bool click = pressing && !moved && !rig.DraggedGround;
            pressing = false;
            if (!click) return;
            if (over != null) Meet(over);
            else held = null;
        }

        /// <summary>A click on the name of an icon is one on the icon, one on a number at a rim is one on that blade.</summary>
        public static void Pick(SpaceShell shell) => current?.Meet(shell);

        void Meet(SpaceShell shell)
        {
            still = float.NegativeInfinity; // what the picture brings under a pointer that has not moved since says nothing
            if (ScreenLayout.IsPortrait && held != shell)
            {
                held = shell;
                heldAt = shell == over ? hit.World : SpaceTens.At(shell) ?? hit.World;
                return;
            }

            Go(GraphRoot.Instance.Rig, shell);
        }

        /// <summary>Lets go of what a tap holds; false when it holds nothing.</summary>
        public static bool LetGo()
        {
            if (current?.held == null) return false;
            current.held = null;
            return true;
        }

        /// <summary>The camera comes as near as it can with all of it in the picture: an icon and the place on our line it stands for, or the blade.</summary>
        void Go(CameraRig rig, SpaceShell shell)
        {
            held = null;
            if (rig == null || shell == null) return;
            seen.Clear();
            float nearest = MatterBodiesLayer.Around(shell, seen) * Radii;
            if (seen.Count == 0)
            {
                SpaceLaw now = SpaceLaw.Now;
                double all = now.Ends - Tip;
                for (int i = 0; i <= 12; i++) seen.Add(GraphWarp.OnPath(now.Along(shell.Size, all * i / 12), now.Outward(all * i / 12), GraphStyle.MatterY));
            }

            CameraPose pose = Framed(rig.Pose, seen);
            pose.Distance = Mathf.Max(pose.Distance, nearest);
            rig.FlyTo(pose, FlySeconds);
            Hud.Near(shell.Name + ", " + shell.Wide + ". " + shell.Says);
        }

        /// <summary>The last e-folds of a blade, where hardly any of it is left to see.</summary>
        const double Tip = 0.6;

        /// <summary>The camera moved, without turning, so that all of the places fill the middle of the picture.</summary>
        static CameraPose Framed(CameraPose pose, List<Vector3> places)
        {
            Quaternion turn = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            Vector3 right = turn * Vector3.right, up = turn * Vector3.up, ahead = turn * Vector3.forward, from = pose.Target;
            float tan = Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad);
            float x = Middle(right, FillsWide * tan * ScreenLayout.Aspect, out float farX), y = Middle(up, FillsHigh * tan, out float farY);
            float far = Mathf.Max(farX, farY);
            pose.Target = from + right * x + up * y;
            pose.Distance = far;
            return pose;

            // how far off the camera must stand for all to lie within so steep a cone, and where its middle is then
            float Middle(Vector3 side, float steep, out float distance)
            {
                float high = float.MinValue, low = float.MaxValue;
                foreach (Vector3 p in places)
                {
                    float at = Vector3.Dot(p - from, side), deep = Vector3.Dot(p - from, ahead);
                    high = Mathf.Max(high, at - deep * steep);
                    low = Mathf.Min(low, at + deep * steep);
                }

                distance = 0.5f * (high - low) / steep;
                return 0.5f * (high + low);
            }
        }

        /// <summary>On the clock the tree of life lies before the blades close to our line: there the pointer is not on them.</summary>
        static bool BehindLife(Camera cam, SpaceSight sight, Vector2 at) => GraphWarp.Current.Unroll < 0.5f && sight.Plane(cam, at, out float u, out float outward) &&
            u < LifeBegins && u > TreeEnds && outward > 0 && outward < TreeReaches;

        /// <summary>As far out as the tree of life reaches on the clock (world units).</summary>
        const float TreeReaches = 1;

        static readonly float LifeBegins = DeepTime.Arc(3.9e9), TreeEnds = DeepTime.Arc(5e6);
    }
}
