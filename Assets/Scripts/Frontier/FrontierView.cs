using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Where the camera stands when the present opens. From a low camera the nearer of two lands looks half as large again as the farther:
    /// it looks down so steeply that the larger one also looks it, and stands so that all lands are in the picture clear of the page's foot,
    /// in every year and whatever they are as large as. Written into the view the clock keeps for the present.
    /// </summary>
    static class FrontierView
    {
        const float Pitch = 58, Distance = 10.6f, TallPitch = 64, TallWidth = 13.98f;

        /// <summary>The camera's target in the world, on a wide screen and on a tall one, where the ruler stands at the left.</summary>
        static readonly Vector3 target = new Vector3(5.3f, 0.1f, -12.15f), tallTarget = new Vector3(4.9f, 0.1f, -11.95f);

        const string Words = "Land is power, lights are people, height is wealth \u00B7 each step up is ten times more";

        /// <summary>Main thread, before the view is flown to and every frame, for a window may be turned.</summary>
        public static void Set()
        {
            ViewPreset p = ViewPresets.Get(FrontierRoot.View);
            float pitch = ScreenLayout.IsPortrait ? TallPitch : Pitch;
            if (p == null || p.Id != FrontierRoot.View || p.Pitch == pitch && p.Distance == Distance) return;
            p.Pitch = pitch;
            p.Distance = Distance;
            p.FixedTarget = target;
            p.PortraitWidth = TallWidth;
            p.PortraitTarget = tallTarget;
            p.Subtitle = Words;
        }
    }
}
