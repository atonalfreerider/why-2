using UnityEngine;

namespace Why.Laws
{
    /// <summary>
    /// Where the rules stand: E8 under the Big Bang, one flat drawing upright before the camera. What the view "The rules" needs of this, its
    /// stretch of time, its camera and the middle of its picture, is said here, in the canvas units the layouts count in (Tools/laws/shapes.py).
    /// </summary>
    public static class RootsFrame
    {
        /// <summary>The id of the view.</summary>
        public const string View = "rules";

        /// <summary>The camera of "The rules": our line runs out of the Big Bang to the right.</summary>
        public const float Yaw = 180, Pitch = 8, Distance = 11.6f, PortraitWidth = 9.6f;

        /// <summary>The screens the two layouts were made for, and where the Big Bang stands on them, from the upper left.</summary>
        public static readonly Vector2 Wide = new Vector2(1920, 1080), WideBang = new Vector2(812, 160), Tall = new Vector2(500, 889), TallBang = new Vector2(250, 136);

        static float Tan => Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad);

        /// <summary>The stretch of time the view unrolls: the beginning of the path, straight. All else is out of it.</summary>
        public static WarpState Warp()
        {
            WarpState w = WarpState.Window(13.8e9, 12.4e9, 4e8, 7);
            // the fade reaches much farther than the window: on the way to and from another view the path stays whole at the Big Bang and is
            // not torn off it
            w.FadeHalfLength *= 4;
            return w;
        }

        /// <summary>One canvas unit of a layout in the world.</summary>
        public static float Unit(bool portrait) => portrait ? PortraitWidth / Tall.x : 2 * Distance * Tan / Wide.y;

        /// <summary>The Big Bang on our line under a warp.</summary>
        public static Vector3 BigBang(WarpState warp) => GraphWarp.ToWorld(DeepTime.Arc(DeepTime.AgeU), GraphStyle.MatterY, 0, warp);

        /// <summary>A place of the drawing, in canvas units from the Big Bang.</summary>
        public static Vector3 At(Vector2 place, bool portrait) => BigBang(Warp()) + Quaternion.Euler(Pitch, Yaw, 0) * (place * Unit(portrait));

        /// <summary>The middle of the screen in a layout of this shape, from the Big Bang.</summary>
        public static Vector2 Middle(bool portrait)
        {
            Vector2 screen = portrait ? Tall : Wide, bang = portrait ? TallBang : WideBang;
            return new Vector2(screen.x * 0.5f - bang.x, bang.y - screen.y * 0.5f);
        }

        /// <summary>The middle of the view's picture.</summary>
        public static Vector3 Target(bool portrait) => At(Middle(portrait), portrait);
    }
}
