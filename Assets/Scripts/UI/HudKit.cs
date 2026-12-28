using System;
using System.Globalization;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Why.UI
{
    /// <summary>
    /// Shared measurements, neutral colors and small builders for the on-screen UI. Sizes are reference
    /// pixels of the 1920x1080 canvas (in portrait, of the 500x889 canvas, see UiFactory.PortraitReference).
    /// Hue stays reserved for the three levels of the graph.
    /// </summary>
    public static class HudKit
    {
        /// <summary>Distance of every corner block from the screen edge.</summary>
        public const float Margin = 24f;

        /// <summary>Distance of every block from the screen edge on a portrait screen (every pixel of width counts).</summary>
        public const float PortraitMargin = 16f;

        /// <summary>Space between neighboring blocks.</summary>
        public const float Gap = 10f;

        /// <summary>Inner padding of panels.</summary>
        public const float Pad = 12f;

        /// <summary>Sprite pixels-per-unit multiplier: 1.6 turns the factory's 14 px corners into ~9 px.</summary>
        public const float CornerScale = 1.6f;

        public const float SizeSmall = 13f;
        public const float SizeBody = 14f;
        public const float SizeTitle = 18f;

        /// <summary>Faintest neutral, for hints and separators.</summary>
        public static readonly Color TextFaint = new Color(0.40f, 0.41f, 0.45f);

        /// <summary>A thin rounded panel: a faint 1 px rim around a dark fill. Returns the panel's rect (the rim).</summary>
        public static RectTransform FramedPanel(Transform parent, string name, float fillAlpha = 0.86f,
            bool raycast = false)
        {
            Image rim = UiFactory.Panel(parent, name, UiFactory.PanelBorder, raycast);
            rim.pixelsPerUnitMultiplier = CornerScale;
            Color fill = UiFactory.PanelColor;
            fill.a = fillAlpha;
            Image body = UiFactory.Panel(rim.transform, "Fill", fill, false);
            body.pixelsPerUnitMultiplier = CornerScale;
            body.rectTransform.Fill(1, 1, 1, 1);
            return rim.rectTransform;
        }

        /// <summary>A text element that never wraps and never takes input.</summary>
        public static TextMeshProUGUI Line(Transform parent, string name, string text, float size, Color color,
            FontStyles style = FontStyles.Normal, TextAlignmentOptions align = TextAlignmentOptions.TopLeft)
        {
            TextMeshProUGUI t = UiFactory.Text(parent, name, text, size, color, align, style);
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.overflowMode = TextOverflowModes.Overflow;
            return t;
        }

        /// <summary>A button whose click never leaves it selected (so Space / arrows keep driving the graph).</summary>
        public static Button Button(Transform parent, string name, string label, float fontSize, Action onClick)
        {
            Button b = UiFactory.Button(parent, name, label, fontSize, () =>
            {
                ReleaseSelection();
                onClick?.Invoke();
            });
            b.navigation = new Navigation { mode = Navigation.Mode.None };
            ((Image)b.targetGraphic).pixelsPerUnitMultiplier = CornerScale;
            return b;
        }

        /// <summary>Preferred size of a text at most <paramref name="maxWidth"/> wide (wrapping if needed).</summary>
        public static Vector2 Measure(TMP_Text t, string text, float maxWidth = 4000f)
        {
            Vector2 size = t.GetPreferredValues(text, maxWidth, 0);
            return new Vector2(Mathf.Min(Mathf.Ceil(size.x) + 1, maxWidth), Mathf.Ceil(size.y));
        }

        /// <summary>Resize a text's rect to its preferred size (wrapped at maxWidth) and return that size.</summary>
        public static Vector2 FitText(TextMeshProUGUI t, float maxWidth = 4000f)
        {
            Vector2 size = Measure(t, t.text, maxWidth);
            t.rectTransform.sizeDelta = size;
            return size;
        }

        /// <summary>Anchor a rect to the top-left of its parent at (x, -y), sized.</summary>
        public static void PlaceTopLeft(RectTransform rt, float x, float y, Vector2 size)
        {
            rt.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), size);
        }

        /// <summary>Key shown for a preset key ("1".."9", "0", or a letter: "I"); null when the preset has no key.</summary>
        public static string KeyName(KeyCode key)
        {
            if (key >= KeyCode.Alpha0 && key <= KeyCode.Alpha9) return ((int)(key - KeyCode.Alpha0)).ToString(CultureInfo.InvariantCulture);
            if (key >= KeyCode.A && key <= KeyCode.Z) return ((char)('A' + (key - KeyCode.A))).ToString();
            return null;
        }

        /// <summary>"100,000", "1 million", "2.5 million", "1.2 billion".</summary>
        public static string FormatCount(double n)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            if (n >= 1e9) return (n / 1e9).ToString(n >= 1e10 ? "0" : "0.#", c) + " billion";
            if (n >= 1e6) return (n / 1e6).ToString(n >= 1e7 ? "0" : "0.#", c) + " million";
            if (n >= 1) return Math.Round(n).ToString("N0", c);
            return n.ToString("0.##", c);
        }

        /// <summary>Display name of a level (the tooltip's category line).</summary>
        public static string LevelName(GraphLevel level)
        {
            switch (level)
            {
                case GraphLevel.Matter: return "Matter";
                case GraphLevel.Life: return "Life";
                case GraphLevel.Humans: return "Humans";
                default: return null;
            }
        }

        static int takenFrame = -1;

        /// <summary>The key pressed in this frame opens a field: it is meant for that and drives nothing else.</summary>
        public static void TakeKeys() => takenFrame = Time.frameCount;

        /// <summary>True while a text input field has keyboard focus (keys must not drive the graph), and in the frame whose key opens one.</summary>
        public static bool TypingInField()
        {
            if (takenFrame == Time.frameCount) return true;
            EventSystem es = EventSystem.current;
            GameObject selected = es != null ? es.currentSelectedGameObject : null;
            if (selected == null) return false;
            TMP_InputField field = selected.GetComponent<TMP_InputField>();
            return field != null && field.isFocused;
        }

        /// <summary>
        /// Deselect whatever UI element was clicked: a selected button would be "submitted" again by Space or
        /// Enter, keys that belong to the graph and the director.
        /// </summary>
        public static void ReleaseSelection()
        {
            EventSystem es = EventSystem.current;
            if (es != null && es.currentSelectedGameObject != null) es.SetSelectedGameObject(null);
        }

        /// <summary>True while the pointer is over an input-taking UI element.</summary>
        public static bool PointerOverUi() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();

        /// <summary>
        /// Insets of the safe area (notches, rounded corners) from the bottom and top screen edges, in the canvas
        /// units of a canvas with this scale factor. Zero on desktop screens.
        /// </summary>
        public static void SafeInsets(float scaleFactor, out float bottom, out float top)
        {
            Rect safe = ScreenLayout.SafeArea;
            float k = 1f / Mathf.Max(scaleFactor, 1e-4f);
            bottom = Mathf.Max(0, safe.yMin) * k;
            top = Mathf.Max(0, ScreenLayout.Height - safe.yMax) * k;
        }
    }
}
