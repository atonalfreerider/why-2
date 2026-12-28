using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Why
{
    /// <summary>
    /// Keeps a canvas's scaler on the reference for the current orientation (see
    /// <see cref="UiFactory.ApplyLayout"/>). Runs before the scaler itself, so a canvas never draws a frame
    /// at the other orientation's scale; added to every canvas by <see cref="UiFactory.CreateCanvas"/>.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class CanvasLayout : MonoBehaviour
    {
        CanvasScaler scaler;
        Canvas canvas;
        int appliedVersion = -1;

        /// <summary>The scale its letters were last cut for.</summary>
        float cutFor;

        void OnEnable() => Apply();

        void Update()
        {
            ScreenLayout.Refresh();
            if (appliedVersion != ScreenLayout.OrientationVersion) Apply();
        }

        /// <summary>
        /// Letters keep their edge when the window becomes another size. TextMesh Pro multiplies the sharpness of a text that stands by the change
        /// of scale, which is wrong for a canvas laid over the screen: every word that is not written anew stays too fat, or too ragged. So
        /// all of them are cut again, after the scaler has done its work and before the canvas is drawn.
        /// </summary>
        void LateUpdate()
        {
            if (canvas == null) canvas = GetComponent<Canvas>();
            float scale = canvas.scaleFactor;
            if (cutFor > 0 && Mathf.Abs(scale / cutFor - 1) < 0.1f) return;
            bool first = cutFor <= 0;
            cutFor = scale;
            if (first) return;
            foreach (TMP_Text t in GetComponentsInChildren<TMP_Text>(false)) t.SetAllDirty();
        }

        void Apply()
        {
            if (scaler == null) scaler = GetComponent<CanvasScaler>();
            ScreenLayout.Refresh();
            UiFactory.ApplyLayout(scaler);
            appliedVersion = ScreenLayout.OrientationVersion;
        }
    }
}
