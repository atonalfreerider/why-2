using System.Collections.Generic;
using UnityEngine;
using Why.Matter;
using Why.UI;

namespace Why
{
    /// <summary>What a name belongs to, for bringing it back: pointing at a tier brings that tier's names.</summary>
    public enum GlanceTier : byte
    {
        /// <summary>Comes only with somebody who comes nearer.</summary>
        None,

        Sizes,
        Line,
        Lands,

        /// <summary>Made because something is pointed at: always stands.</summary>
        Pointed
    }

    /// <summary>
    /// The first picture anybody sees ("Everything") says at most fourteen things: at rest, with the camera where the view set it,
    /// only the names of the first glance stand (<see cref="LabelSpec.Glance"/>, lowest first) and one note that passes by. The
    /// others come to somebody who comes a fifth nearer, or who points at the tier they belong to. Every other view, the tour and a
    /// headset keep their names.
    /// </summary>
    public static class FirstGlance
    {
        /// <summary>The share of the view's own distance at which all the names are back.</summary>
        const float Nearer = 0.81f;

        /// <summary>Names at rest, the passing note among them.</summary>
        const int Most = 14;

        /// <summary>A tier's names stay this long after the pointer has left it (seconds): it crosses gaps on its way.</summary>
        const float Linger = 0.5f;

        /// <summary>This near the line of time (px at 1080p) the pointer is on it.</summary>
        const float LinePx = 26;

        const int LineSamples = 160;

        static float since;

        /// <summary>The picture is "Everything".</summary>
        public static bool Here { get; private set; }

        /// <summary>"Everything" at rest: the camera has not come nearer, so only the first glance's names may stand.</summary>
        public static bool Held { get; private set; }

        /// <summary>The tier under the pointer.</summary>
        public static GlanceTier Pointed { get; private set; }

        /// <summary>The quarter of the clock before the beginning, right of the Big Bang and under 3 o'clock (screen px): a space of its
        /// own will fill it, so no name and no note of the first picture stands there.</summary>
        public static Rect Kept { get; private set; }

        /// <summary>Where the passing note stands (screen px), or an empty rect.</summary>
        public static Rect Note { get; set; }

        /// <summary>Whether a name may stand now.</summary>
        public static bool Allows(LabelSpec s) =>
            // (in "Everything" "The present" names the present: the beacon's "Now" beside it would say it a second time. The end of
            // the branch says "You" instead, while that picture rests: nearer, it would stand off its tip among the years)
            !(s.AnchorKey == Axis.TimeAxisLayer.BeaconAnchor && Here) && !(s.AnchorKey == Axis.TimeAxisLayer.YouAnchor && !Held) &&
            (!Held || s.Mark || s.Glance > 0 || s.Tier == GlanceTier.Pointed || s.Tier != GlanceTier.None && s.Tier == Pointed || PointedAt(s.Ids));

        /// <summary>The thing itself is pointed at (the same rule as <see cref="ViewNames"/> has for its finer names).</summary>
        static bool PointedAt(IdRange ids) =>
            !ids.IsEmpty && Highlighter.HasHighlight && Highlighter.IsHighlighted(IdRange.Single(ids.Min)) && !Highlighter.IsHighlighted(IdRange.Single(ids.Min - 1));

        /// <summary>Once a frame, before the names are placed.</summary>
        internal static void Tick(LabelSystem labels, CameraRig rig)
        {
            GraphRoot root = GraphRoot.Instance;
            ViewPreset view = root != null ? root.CurrentPreset : null;
            Here = view != null && view.Id == "overview" && GraphScene.Current == GraphScene.Why && !root.TourActive && !Xr.XrSession.Active;
            Held = Here && rig.Pose.Distance > Nearer * view.Pose().Distance;
            Kept = Here ? Quarter(rig.Cam) : default;
            GlanceTier under = Held ? Under(labels, rig) : GlanceTier.None;
            since = under != GlanceTier.None ? 0 : since + GraphTime.Delta;
            if (under != GlanceTier.None || since > Linger || !Held) Pointed = under;
        }

        static Rect Quarter(Camera cam)
        {
            Vector2 hub = cam.WorldToScreenPoint(Vector3.zero);
            Vector2 bang = cam.WorldToScreenPoint(GraphWarp.ToWorld(DeepTime.Arc(DeepTime.AgeU), GraphStyle.MatterY, 0));
            Vector2 three = cam.WorldToScreenPoint(GraphWarp.ToWorld(GraphWarp.BasePath.HandoffArc, GraphStyle.HumansY, 0));
            return Rect.MinMaxRect(bang.x, hub.y - 2 * (hub.y - bang.y), three.x, hub.y);
        }

        static GlanceTier Under(LabelSystem labels, CameraRig rig)
        {
            if (!PointerInput.Available || HudKit.PointerOverUi()) return GlanceTier.None;
            LabelSpec name = labels.Hovered;
            if (name != null && name.Tier != GlanceTier.None && name.Tier != GlanceTier.Pointed) return name.Tier;
            Vector2 at = PointerInput.Position;
            Camera cam = rig.Cam;
            if (!cam.pixelRect.Contains(at)) return GlanceTier.None;
            if (OnLine(cam, at)) return GlanceTier.Line;
            Ray ray = cam.ScreenPointToRay(at);
            if (MatterBodiesLayer.Under(rig, at, out _, out _, out _)) return GlanceTier.Sizes;
            if (OnLand(rig, ray)) return GlanceTier.Lands;
            return SpacePointer.OnBlade ? GlanceTier.Sizes : GlanceTier.None;
        }

        static bool OnLine(Camera cam, Vector2 at)
        {
            float near = LinePx * LabelSystem.UiScale;
            Vector2 last = default;
            bool had = false;
            for (int i = 0; i <= LineSamples; i++)
            {
                Vector3 p = cam.WorldToScreenPoint(GraphWarp.ToWorld(i / (float)LineSamples, Axis.TimeAxisLayer.AxisY, Axis.TimeAxisLayer.RingRho));
                if (p.z > 0 && had)
                {
                    Vector2 a = last, ab = (Vector2)p - last;
                    float t = ab.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(at - a, ab) / ab.sqrMagnitude) : 0;
                    if ((at - a - ab * t).sqrMagnitude < near * near) return true;
                }

                had = p.z > 0;
                last = p;
            }

            return false;
        }

        static bool OnLand(CameraRig rig, Ray ray)
        {
            if (!Frontier.FrontierRoot.Ready || Frontier.FrontierRoot.Presence < 0.5f) return false;
            Vector3? hit = rig.Ground?.Invoke(ray);
            if (!hit.HasValue) return false;
            Vector3 p = Frontier.FrontierRoot.ToFrontier(hit.Value);
            return Frontier.FrontierRoot.Land.TileAt(new Vector2(p.x, p.z), out _, out _) >= 0;
        }

        /// <summary>What the smoke run finds wrong with "Everything" at rest: more than fourteen names, or two that lie on each other.</summary>
        public static IEnumerable<string> Check(ViewPreset view)
        {
            GraphRoot root = GraphRoot.Instance;
            if (view == null || view.Id != "overview" || !Held || root == null) yield break;
            List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>();
            root.Labels.Shown(shown);
            List<(string words, Rect box)> names = new List<(string, Rect)>();
            foreach ((LabelSpec spec, Rect letters, float _) in shown)
                if (!string.IsNullOrEmpty(spec.Text) && !spec.Mark && spec.Color.a > 0 && spec.Soft > 0.5f) names.Add((spec.Text.Replace('\n', ' '), letters));
            if (Note.width > 0) names.Add(("the passing note", Note));
            Debug.Log($"[Why] first glance: {names.Count} names: {string.Join(" | ", names.ConvertAll(n => n.words))}");
            if (names.Count > Most) yield return $"{names.Count} names stand at rest, more than {Most}";
            for (int i = 0; i < names.Count; i++)
                for (int j = i + 1; j < names.Count; j++)
                    if (names[i].box.Overlaps(names[j].box)) yield return $"'{names[i].words}' lies on '{names[j].words}'";
        }
    }
}
