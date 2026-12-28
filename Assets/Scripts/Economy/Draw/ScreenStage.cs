using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Director;
using Why.Economy.UI;

namespace Why.Economy.Draw
{
    /// <summary>
    /// A picture laid out in the pixels of a screen (x to the right, y down) that stands in the world, facing a camera pose:
    /// its forms are solids in front of it and behind it, its words are read at the size they are written in. It fits the
    /// screen's shape and moves beside the tour's card when that is up.
    /// </summary>
    public sealed class ScreenStage
    {
        public readonly GameObject Root;
        public Transform At => Root.transform;

        readonly List<Rect> shown = new List<Rect>(24);
        HudBlocks blocks;
        float fit = -1;
        Vector2 offset;
        Material ink;

        public ScreenStage(Transform parent, string name)
        {
            Root = new GameObject(name);
            Root.transform.SetParent(parent, false);
        }

        /// <summary>The next <see cref="Place"/> goes there at once.</summary>
        public void Reset() => fit = -1;

        /// <summary>The point of the layout on the stage; z negative toward the viewer.</summary>
        public static Vector3 V(Vector2 p, float z = 0) => new Vector3(p.x, -p.y, z);

        /// <summary>Stands the stage before a pose: a layout of <paramref name="size"/> pixels on the screen, and
        /// <paramref name="bounds"/> of it (what must be seen) clear of the tour's card.</summary>
        public void Place(CameraPose pose, Vector2 size, Rect bounds)
        {
            float wide = Screen.width, high = Screen.height;
            float scale = Mathf.Min(wide / size.x, high / size.y);
            var shift = new Vector2(.5f * (wide - scale * size.x), .5f * (high - scale * size.y));

            // tall panels at a side (the player's card, "What if?") and the tour's card leave less of the screen
            var free = new Rect(0, 0, wide, high);
            var root = GraphRoot.Instance;
            if (root != null)
            {
                blocks ??= new HudBlocks(root);
                shown.Clear();
                blocks.ScreenRects(shown, root.Rig.Cam);
                foreach (Rect panel in shown)
                {
                    if (panel.height < .3f * high || panel.width > .45f * wide) continue;
                    if (panel.center.x < .5f * wide) free.xMin = Mathf.Max(free.xMin, panel.xMax + 12);
                    else free.xMax = Mathf.Min(free.xMax, panel.xMin - 12);
                }
            }

            var director = DirectorMode.Current;
            if (director != null && director.TourRunning && director.TryGetCardRect(out Rect card))
            {
                float k = UiFactory.CanvasScale;
                // in pixels from the top left
                Rect held = Rect.MinMaxRect(card.xMin * k, high - card.yMax * k, card.xMax * k, high - card.yMin * k);
                if (held.width < .7f * wide)
                {
                    if (held.center.x < .5f * wide) free.xMin = Mathf.Max(free.xMin, held.xMax + 12 * scale);
                    else free.xMax = Mathf.Min(free.xMax, held.xMin - 12 * scale);
                }
                else if (held.center.y > .5f * high) free.yMax = held.yMin - 8 * scale;
                else free.yMin = held.yMax + 8 * scale;
            }

            if (free.width < wide - .5f || free.height < high - .5f)
            {
                scale = Mathf.Min(scale, free.width / bounds.width, free.height / bounds.height);
                shift = free.center - scale * bounds.center;
            }

            if (fit < 0)
            {
                fit = scale;
                offset = shift;
            }
            else
            {
                float ease = 1 - Mathf.Exp(-GraphTime.Delta * 7);
                fit = Mathf.Abs(fit - scale) < 1e-4f ? scale : Mathf.Lerp(fit, scale, ease);
                offset = (offset - shift).sqrMagnitude < .05f ? shift : Vector2.Lerp(offset, shift, ease);
            }

            float unit = 2 * pose.Distance * Mathf.Tan(CameraRig.FieldOfView * .5f * Mathf.Deg2Rad) / high;
            Quaternion facing = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            At.SetPositionAndRotation(pose.Target + facing * new Vector3((offset.x - .5f * wide) * unit, (.5f * high - offset.y) * unit, 0), facing);
            float s = fit * unit;
            var all = new Vector3(s, s, s);
            if (At.localScale != all) At.localScale = all;
        }

        /// <summary>Stands the stage before the camera as it is now, over the whole screen at a depth: a point of the layout
        /// is the screen's pixel divided by <paramref name="pixel"/>, from the top left.</summary>
        public void Over(Camera cam, float depth, float pixel)
        {
            float unit = 2 * depth * Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) / Screen.height;
            Transform eye = cam.transform;
            At.SetPositionAndRotation(eye.position + eye.forward * depth + eye.rotation * new Vector3(-.5f * Screen.width * unit, .5f * Screen.height * unit, 0), eye.rotation);
            float s = unit * pixel;
            var all = new Vector3(s, s, s);
            if (At.localScale != all) At.localScale = all;
        }

        /// <summary>Words of so many of the layout's pixels, drawn after all forms; turn them to the camera each frame.</summary>
        public TextMeshPro Label(string name, float pixels, Color colour, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var go = new GameObject(name);
            go.transform.SetParent(At, false);
            var t = go.AddComponent<TextMeshPro>();
            // TextMeshPro sets .1 units a point of font size: ten points a pixel of the layout
            t.fontSize = pixels * 10;
            t.color = colour;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            t.rectTransform.sizeDelta = new Vector2(900, pixels * 1.5f);
            Align(t, align);
            if (ink == null) ink = new Material(t.fontSharedMaterial) { name = "Stage words", renderQueue = 3320 };
            t.fontSharedMaterial = ink;
            return t;
        }

        /// <summary>Where a label's point lies on it: its middle, its left or its right.</summary>
        public static void Align(TextMeshPro t, TextAlignmentOptions align)
        {
            float side = align == TextAlignmentOptions.Left ? 0 : align == TextAlignmentOptions.Right ? 1 : .5f;
            if (t.rectTransform.pivot.x == side && t.alignment == align) return;
            t.rectTransform.pivot = new Vector2(side, .5f);
            t.alignment = align;
        }

        /// <summary>The point at depth <paramref name="z"/> that the eye sees where it sees the stage's point.</summary>
        public Vector3 Before(Camera cam, Vector2 point, float z)
        {
            Vector3 eye = At.InverseTransformPoint(cam.transform.position), on = V(point);
            return eye.z < z ? eye + (on - eye) * ((z - eye.z) / -eye.z) : on;
        }

        /// <summary>Where the pointer meets the stage, in the layout's pixels.</summary>
        public bool Pointed(Ray ray, out Vector2 point)
        {
            var plane = new Plane(At.forward, At.position);
            if (!plane.Raycast(ray, out float d))
            {
                point = default;
                return false;
            }

            Vector3 local = At.InverseTransformPoint(ray.GetPoint(d));
            point = new Vector2(local.x, -local.y);
            return true;
        }

        public void Destroy()
        {
            if (Root != null) Object.Destroy(Root);
            if (ink != null) Object.Destroy(ink);
        }
    }
}
