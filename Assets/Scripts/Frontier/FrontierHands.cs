using System;
using System.Collections;
using System.Globalization;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Why.Frontier
{
    /// <summary>
    /// Hands for the shot list (<see cref="FrontierShots"/>): a pointer and a keyboard that go through the input system, so a
    /// press meets the same panels, labels and lands as a viewer's. Places are shares of the screen, across and down.
    /// Only a smoke test uses it.
    /// </summary>
    static class FrontierHands
    {
        static Vector2 last;

        /// <summary>A window on a headless display never has the focus: its devices must be heard all the same.</summary>
        public static void Wake()
        {
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            foreach (InputDevice d in InputSystem.devices)
            {
                if (!d.enabled) InputSystem.EnableDevice(d);
            }
        }

        static float N(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        static Vector2 At(string x, string y) => new Vector2(N(x) * Screen.width, (1 - N(y)) * Screen.height);

        static void Point(Vector2 at, bool down, float scroll = 0)
        {
            Mouse m = Mouse.current ?? InputSystem.AddDevice<Mouse>("Shot mouse");
            m.MakeCurrent();
            MouseState s = new MouseState { position = at, delta = at - last, scroll = new Vector2(0, scroll) };
            last = at;
            InputSystem.QueueStateEvent(m, down ? s.WithButton(MouseButton.Left) : s);
        }

        /// <summary>Two frames: one to hear the event, one to act on it.</summary>
        static IEnumerator Beat()
        {
            yield return null;
            yield return null;
        }

        /// <summary>
        /// <c>mouse=x,y</c> rests there; <c>press=x,y</c> clicks; <c>press=x,y,x2,y2</c> drags (a fifth value holds on);
        /// <c>twice=x,y</c> clicks twice; <c>scroll=x,y,notches</c> turns the wheel (positive comes closer);
        /// <c>key=Tab,Digit2</c> taps keys one after another; <c>type=New_York</c> types into the field that has the focus.
        /// </summary>
        public static IEnumerator Do(string what, string v)
        {
            Wake();
            string[] p = v.Split(',');
            switch (what)
            {
                case "mouse":
                    Point(At(p[0], p[1]), false);
                    yield return Beat();
                    break;
                case "press":
                case "twice":
                    for (int i = 0; i < (what == "twice" ? 2 : 1); i++) yield return Press(p);
                    break;
                case "scroll":
                    Point(At(p[0], p[1]), false);
                    yield return Beat();
                    int notches = Mathf.RoundToInt(Mathf.Abs(N(p[2])));
                    for (int i = 0; i < notches; i++)
                    {
                        Point(At(p[0], p[1]), false, Mathf.Sign(N(p[2])));
                        yield return null;
                        Point(At(p[0], p[1]), false);
                        yield return null;
                    }

                    break;
                case "key":
                    foreach (string one in p) yield return Tap((Key)Enum.Parse(typeof(Key), one, true));
                    break;
                case "type":
                    GameObject on = EventSystem.current != null ? EventSystem.current.currentSelectedGameObject : null;
                    TMPro.TMP_InputField field = on != null ? on.GetComponent<TMPro.TMP_InputField>() : null;
                    if (field == null) Debug.LogError("[Why] frontier shots: nothing takes the typing of '" + v + "'");
                    else field.text = v.Replace('_', ' ');
                    yield return Beat();
                    break;
            }
        }

        static IEnumerator Press(string[] p)
        {
            Vector2 at = At(p[0], p[1]);
            Point(at, false);
            yield return Beat();
            Point(at, true);
            yield return Beat();
            if (p.Length >= 4)
            {
                Vector2 from = at, to = At(p[2], p[3]);
                for (int i = 1; i <= 16; i++)
                {
                    at = Vector2.Lerp(from, to, i / 16f);
                    Point(at, true);
                    yield return null;
                }

                if (p.Length > 4) yield break;
            }

            Point(at, false);
            yield return Beat();
        }

        static IEnumerator Tap(Key key)
        {
            Keyboard kb = Keyboard.current ?? InputSystem.AddDevice<Keyboard>("Shot keys");
            InputSystem.QueueStateEvent(kb, new KeyboardState(key));
            if (key == Key.Slash) InputSystem.QueueTextEvent(kb, '/');
            yield return Beat();
            InputSystem.QueueStateEvent(kb, new KeyboardState());
            yield return Beat();
        }
    }
}
