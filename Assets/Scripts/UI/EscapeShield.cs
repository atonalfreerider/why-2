using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Why.UI
{
    /// <summary>
    /// The Escape key while something lies open over the picture (a law, a sheet): it closes that and nothing behind it, so it is taken out
    /// of the keyboard's events on their way, as the search field does it.
    /// </summary>
    internal sealed class EscapeShield
    {
        bool on, pressed, held;

        /// <summary>True once for each press while the shield is up.</summary>
        public bool Pressed
        {
            get
            {
                bool p = pressed;
                pressed = false;
                return p;
            }
        }

        public void Stand(bool up)
        {
            if (up == on) return;
            // let go only when the key is: or whoever hears it next would take the press for theirs
            if (!up && held) return;
            on = up;
            pressed = false;
            if (up) InputSystem.onEvent += Overhear;
            else InputSystem.onEvent -= Overhear;
        }

        public void Drop()
        {
            held = false;
            Stand(false);
        }

        void Overhear(InputEventPtr e, InputDevice device)
        {
            if (!(device is Keyboard kb) || !e.IsA<StateEvent>() && !e.IsA<DeltaStateEvent>() || !kb.escapeKey.ReadValueFromEvent(e, out float v)) return;
            bool down = v > 0.5f;
            pressed |= down && !held;
            held = down;
            if (down) kb.escapeKey.WriteValueIntoEvent(0f, e);
        }
    }
}
