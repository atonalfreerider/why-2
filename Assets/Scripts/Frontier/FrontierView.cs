using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Where the camera stands when the present opens. From a low camera the nearer of two lands looks half as large again as the farther:
    /// it looks down so steeply that the larger one also looks it, and stands so that all lands are in the picture clear of the page's foot,
    /// in every year and whatever they are as large as. A tall screen looks from the south-west: the long way of the map runs from its lower
    /// left to its upper right and the lands stand much larger, beside the ruler and over the key. Written into the view the clock keeps
    /// for the present.
    /// </summary>
    static class FrontierView
    {
        const float Pitch = 58, Distance = 10.6f, TallPitch = 64, TallWidth = 10.25f, TallYaw = 55;

        /// <summary>The camera's target in the world, on a wide screen and on a tall one.</summary>
        static readonly Vector3 target = new Vector3(5.3f, 0.1f, -12.15f), tallTarget = new Vector3(3.8f, 0.1f, -12.3f);

        const string Words = "Land is power, lights are people, height is wealth \u00B7 each step up is ten times more";

        /// <summary>Which way the map is looked at: north on a wide screen, north-east on a tall one.</summary>
        public static float Yaw => ScreenLayout.IsPortrait ? TallYaw : 0;

        /// <summary>
        /// How much nearer a tall screen stands for that than one that looked north with the whole width of the lands across it. What
        /// is shown from how far off is reckoned as if it stood there.
        /// </summary>
        public const float TallNearer = 13.98f / TallWidth;

        /// <summary>Main thread, before the view is flown to and every frame, for a window may be turned.</summary>
        public static void Set()
        {
            ViewPreset p = ViewPresets.Get(FrontierRoot.View);
            float pitch = ScreenLayout.IsPortrait ? TallPitch : Pitch;
            if (p == null || p.Id != FrontierRoot.View || p.Pitch == pitch && p.Distance == Distance && p.FixedYaw == Yaw) return;
            p.Pitch = pitch;
            p.FixedYaw = Yaw;
            p.Distance = Distance;
            p.FixedTarget = target;
            p.PortraitWidth = TallWidth;
            p.PortraitTarget = tallTarget;
            p.Subtitle = Words;
        }
    }
}
