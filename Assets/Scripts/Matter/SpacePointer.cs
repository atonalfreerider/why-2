using System;
using System.Collections.Generic;
using UnityEngine;
using Why.UI;

namespace Why.Matter
{
    /// <summary>
    /// The blades of space and the icons over them answer to the pointer. What is under it lights up: a blade, an icon with the line that leads from it to our
    /// own line, and the blade with its icon. A pointer that rests there (or stands on a name) gets a small card with a name, a size and one sentence, and a
    /// click flies there. The labels' own clicks stay the HUD's.
    /// </summary>
    public sealed class SpacePointer
    {
        /// <summary>Under the HUD's own cards (its overlay is 200).</summary>
        const int CanvasOrder = 190;

        /// <summary>A pointer that has moved less than so far (px at 1080p) for so long (seconds) rests.</summary>
        const float RestPx = 5, RestSeconds = 0.22f;

        /// <summary>Farther than this between press and release it was a drag, not a click.</summary>
        const float ClickSlopPx = 6;

        /// <summary>A click comes closer by this share, and no farther off than so many times how far out the place is; to an icon, so many of its radii.</summary>
        const float Closer = 0.45f, Widths = 2.4f, NearestDistance = 0.3f, Radii = 7, FlySeconds = 1.6f;

        const float LightSpeed = 7;

        /// <summary>The pointer is on a blade of space, an icon, its line or its name.</summary>
        public static bool OnBlade => Over != null;

        /// <summary>What it is on, or null.</summary>
        public static SpaceShell Over { get; private set; }

        HudTooltip card;
        SpaceShell over, lit;
        SpaceSight.Hit hit;
        Vector3 body;
        float bodyRadius, light, still;
        Vector2 last = new Vector2(-1, -1), rested, pressedAt;
        bool onBody, looked, pressing, dragged;
        int camera = -1, law = -1;

        public void Build(Transform parent) => card = new HudTooltip(UiFactory.CreateCanvas("SpaceCard", CanvasOrder, parent).transform);

        /// <summary>Follows the pointer. Returns the blade to light and how much, as Why/SpaceBlade's _Hover takes it.</summary>
        public Vector4 Tick(CameraRig rig, SpaceSight sight, IReadOnlyList<SpaceShell> shells, bool may)
        {
            float dt = GraphTime.Delta;
            SpaceShell named = null;
            bool says = true;
            if (!may || rig == null || rig.Cam == null || !PointerInput.Available || PointerInput.IsXr || CameraRig.InputLocked)
            {
                over = null;
                pressing = false;
                last = new Vector2(-1, -1);
            }
            else
            {
                Vector2 at = PointerInput.Position;
                bool ui = HudKit.PointerOverUi();
                Click(rig, at, ui);
                LabelSpec label = GraphRoot.Instance.Labels.Hovered;
                named = ui ? null : MatterBodiesLayer.Named(label, out says);
                bool answers = !ui && label == null && !dragged && rig.Cam.pixelRect.Contains(at);
                SpaceShell thing = null;
                onBody = answers && MatterBodiesLayer.Under(rig, at, out thing, out body, out bodyRadius);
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

            SpaceShell now = named ?? over;
            Over = now;
            if (now != null && now != lit)
            {
                lit = now;
                light = 0;
            }

            light = Mathf.MoveTowards(light, now != null ? 1 : 0, LightSpeed * dt);
            if (light <= 0 && now == null) lit = null;
            Card(says ? now : null, named != null || still > RestSeconds, dt);
            return lit != null ? new Vector4((float)lit.Size, light * light * (3 - 2 * light), 0, 0) : new Vector4(-99, 0, 0, 0);
        }

        void Card(SpaceShell shell, bool rests, float dt)
        {
            if (card == null) return;
            if (shell == null) card.Hide();
            else if (rests || card.IsShowing(shell)) card.Show(shell, shell.Heading, shell.Name != null ? shell.Wide : null, shell.Says);
            else card.Hide();
            float scale = Mathf.Max(UiFactory.CanvasScale, 1e-4f);
            card.Tick(last / scale, UiFactory.CanvasSize, dt);
        }

        /// <summary>A click (not a drag, not on a name, not over the UI) on a shell comes closer to the place clicked.</summary>
        void Click(CameraRig rig, Vector2 at, bool ui)
        {
            float slop = ClickSlopPx * LabelSystem.UiScale;
            if (PointerInput.PressedThisFrame)
            {
                pressing = !ui;
                pressedAt = at;
            }

            bool moved = (at - pressedAt).sqrMagnitude > slop * slop;
            dragged = PointerInput.Pressed && (dragged || (pressing && moved));
            if (!PointerInput.ReleasedThisFrame) return;
            bool click = pressing && !moved && over != null && !rig.DraggedGround;
            pressing = false;
            if (!click) return;
            still = float.NegativeInfinity; // what the picture brings under a pointer that has not moved since says nothing
            if (onBody)
            {
                Come(rig, body, bodyRadius);
                return;
            }

            CameraPose pose = rig.Pose;
            pose.Target = hit.World;
            pose.Distance = Mathf.Min(pose.Distance * Closer, Mathf.Max(Widths * hit.Outward, NearestDistance));
            rig.FlyTo(pose, FlySeconds);
        }

        /// <summary>The camera comes to an icon of so large a radius.</summary>
        public static void Come(CameraRig rig, Vector3 at, float radius)
        {
            CameraPose pose = rig.Pose;
            pose.Target = at;
            pose.Distance = Mathf.Min(pose.Distance, Radii * radius);
            rig.FlyTo(pose, FlySeconds);
        }

        /// <summary>On the clock the tree of life lies before the blades close to our line: there the pointer is not on them.</summary>
        static bool BehindLife(Camera cam, SpaceSight sight, Vector2 at) => GraphWarp.Current.Unroll < 0.5f && sight.Plane(cam, at, out float u, out float outward) &&
            u < LifeBegins && u > TreeEnds && outward > 0 && outward < TreeReaches;

        /// <summary>As far out as the tree of life reaches on the clock (world units).</summary>
        const float TreeReaches = 1;

        static readonly float LifeBegins = DeepTime.Arc(3.9e9), TreeEnds = DeepTime.Arc(5e6);
    }
}
