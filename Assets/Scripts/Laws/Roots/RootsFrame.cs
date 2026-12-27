using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// Where the roots stand: under the Big Bang, upright before the camera of the open view. What the view "The rules" needs of this,
    /// its stretch of time, its camera and the middle of its picture, is said here.
    /// </summary>
    public static class RootsFrame
    {
        /// <summary>The id of the view.</summary>
        public const string View = "rules";

        /// <summary>The camera of "The rules": it looks outward over our line, so that the first blades stand behind the Big Bang and not before it.</summary>
        public const float Yaw = 180, Pitch = 8, Distance = 11.6f, PortraitWidth = 15.4f;

        /// <summary>How far below the Big Bang the middle of the picture lies, in the fan's units, and how far a tall screen stretches the fan.</summary>
        const float Middle = 3.0f, PortraitStretch = 2.3f;

        /// <summary>The stretch of time the view unrolls: the beginning of the path, straight, with the first blades. All else is out of it.</summary>
        public static WarpState Warp()
        {
            WarpState w = WarpState.Window(13.8e9, 12.4e9, 4e8, 7);
            // the fade reaches much farther than the window: on the way to and from another view the path and the first blades stay whole
            // at the Big Bang and are not torn off it
            w.FadeHalfLength *= 4;
            return w;
        }

        public static float Stretch(bool portrait) => portrait ? PortraitStretch : 1;

        /// <summary>The Big Bang on our line under a warp.</summary>
        public static Vector3 BigBang(WarpState warp) => GraphWarp.ToWorld(DeepTime.Arc(DeepTime.AgeU), GraphStyle.MatterY, 0, warp);

        /// <summary>The middle of the view's picture.</summary>
        public static Vector3 Target(bool portrait) =>
            BigBang(Warp()) + Quaternion.Euler(Pitch, Yaw, 0) * new Vector3(0, -Middle * Stretch(portrait), 0);
    }
}
