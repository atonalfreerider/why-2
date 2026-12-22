using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;

namespace Why.Frontier
{
    /// <summary>The hand on the tree, the pointer's or one finger: whether it goes down or up in this frame, and whether it has gone so far since that it drags and does not click.</summary>
    internal static class ChainShiftHand
    {
        static int frame = -1;
        static bool down, up, held, dragged, moves, touches;
        static Vector2 at, from;
        static float sinceUp = 10;

        internal static bool Down { get { Look(); return down; } }
        internal static bool Up { get { Look(); return up; } }
        internal static bool Held { get { Look(); return held; } }

        /// <summary>Since it went down last it has gone farther than a click may.</summary>
        internal static bool Dragged { get { Look(); return dragged; } }

        /// <summary>It moves, pressed or not.</summary>
        internal static bool Moves { get { Look(); return moves; } }

        /// <summary>It is a finger.</summary>
        internal static bool Touches { get { Look(); return touches; } }

        /// <summary>Where it is, pixels of the screen.</summary>
        internal static Vector2 At { get { Look(); return at; } }

        /// <summary>Seconds since it let go, or a key was pressed: what comes right after was asked for.</summary>
        internal static float SinceUp { get { Look(); return sinceUp; } }

        static void Look()
        {
            if (frame == Time.frameCount) return;
            frame = Time.frameCount;
            TouchControl finger = Touchscreen.current?.primaryTouch;
            touches = finger != null && (finger.press.isPressed || finger.press.wasReleasedThisFrame);
            down = touches ? finger.press.wasPressedThisFrame : PointerInput.PressedThisFrame;
            up = touches ? finger.press.wasReleasedThisFrame : PointerInput.ReleasedThisFrame;
            held = touches ? finger.press.isPressed : PointerInput.Pressed;
            Vector2 now = touches ? finger.position.ReadValue() : PointerInput.Position;
            moves = (now - at).sqrMagnitude > 1;
            at = now;
            bool key = Keyboard.current != null && Keyboard.current.anyKey.wasPressedThisFrame;
            sinceUp = up || key ? 0 : sinceUp + Time.unscaledDeltaTime;
            if (down) (from, dragged) = (at, false);
            else if ((held || up) && (at - from).magnitude > 6 * LabelSystem.UiScale) dragged = true;
        }
    }
}
