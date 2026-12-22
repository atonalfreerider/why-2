using System;
using System.Collections.Generic;
using UnityEngine;
using Why.UI;

namespace Why.Matter
{
    /// <summary>
    /// The shells of space answer to the pointer. The one under it lights up, or that of the body under it; a pointer that rests on it (or stands on its name)
    /// gets a small card with its name, its size and one sentence, and a click on it flies there. The labels' own clicks stay the HUD's.
    /// </summary>
    public sealed class SpacePointer
    {
        /// <summary>Under the HUD's own cards (its overlay is 200).</summary>
        const int CanvasOrder = 190;

        /// <summary>A pointer that has moved less than so far (px at 1080p) for so long (seconds) rests.</summary>
        const float RestPx = 5, RestSeconds = 0.22f;

        /// <summary>Farther than this between press and release it was a drag, not a click.</summary>
        const float ClickSlopPx = 6;

        /// <summary>A click comes closer by this share, and no farther off than so many times the shell's own width there; to a body, so many of its radii.</summary>
        const float Closer = 0.45f, Widths = 2.4f, NearestDistance = 0.3f, Radii = 7, FlySeconds = 1.6f;

        const float LightSpeed = 7;

        HudTooltip card;
        SpaceShell over, lit;
        SpaceSight.Hit hit;
        Vector3 body;
        float bodyRadius, light, still;
        Vector2 last = new Vector2(-1, -1), rested, pressedAt;
        bool onBody, looked, pressing, dragged;
        int camera = -1, law = -1;

        public void Build(Transform parent) => card = new HudTooltip(UiFactory.CreateCanvas("SpaceCard", CanvasOrder, parent).transform);

        /// <summary>Follows the pointer. Returns the shell to light and how much, as Why/SpaceShell's _Hover takes it.</summary>
        public Vector4 Tick(CameraRig rig, SpaceSight sight, IReadOnlyList<SpaceShell> shells, SpaceNames names, bool may)
        {
            float dt = GraphTime.Delta;
            SpaceShell named = null;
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
                named = ui ? null : names.Of(label);
                bool answers = !ui && label == null && !dragged && rig.Cam.pixelRect.Contains(at);
                onBody = answers && MatterBodiesLayer.Under(rig.Cam.ScreenPointToRay(at), out double size, out body, out bodyRadius) && (over = Of(shells, size)) != null;
                if (!answers) over = null;
                else if (!onBody && (!looked || at != last || rig.Version != camera || SpaceLaw.Version != law))
                    over = sight.Look(rig.Cam, at, out hit) && !BehindLife(rig.Cam, sight, at) ? shells[hit.Shell] : null;
                looked = answers && !onBody;
                camera = rig.Version;
                law = SpaceLaw.Version;
                last = at;
                still = (at - rested).sqrMagnitude < RestPx * RestPx * LabelSystem.UiScale * LabelSystem.UiScale ? still + dt : 0;
                if (still <= 0) rested = at;
            }

            SpaceShell now = named ?? over;
            if (now != null && now != lit)
            {
                lit = now;
                light = 0;
            }

            light = Mathf.MoveTowards(light, now != null ? 1 : 0, LightSpeed * dt);
            if (light <= 0 && now == null) lit = null;
            Card(now, named != null || still > RestSeconds, dt);
            return lit != null ? new Vector4((float)lit.Size, light * light * (3 - 2 * light), 0, 0) : new Vector4(-99, 0, 0, 0);
        }

        /// <summary>The shell as large as a body, the Moon's own words, or null.</summary>
        static SpaceShell Of(IReadOnlyList<SpaceShell> shells, double size)
        {
            foreach (SpaceShell shell in shells)
                if (Math.Abs(shell.Size - size) < 1e-3) return shell;
            return Math.Abs(SpaceShells.Moon.Size - size) < 1e-3 ? SpaceShells.Moon : null;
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
            CameraPose pose = rig.Pose;
            float near = onBody ? Radii * bodyRadius : Mathf.Min(pose.Distance * Closer, Mathf.Max(Widths * hit.Rho * GraphWarp.Current.RhoScale, NearestDistance));
            pose.Target = onBody ? body : hit.World;
            pose.Distance = Mathf.Min(pose.Distance, near);
            rig.FlyTo(pose, FlySeconds);
        }

        /// <summary>On the clock the tree of life lies before the shells inside the Earth's: there the pointer is not on them.</summary>
        static bool BehindLife(Camera cam, SpaceSight sight, Vector2 at) => SpaceLaw.Now.OnTheClock > 0.5f && sight.Plane(cam, at, out float u, out float rho) &&
            u < LifeBegins && u > TreeEnds && rho < SpaceLaw.Now.Rho(u, SpaceLaw.EarthSize);

        static readonly float LifeBegins = DeepTime.Arc(3.9e9), TreeEnds = DeepTime.Arc(5e6);
    }
}
