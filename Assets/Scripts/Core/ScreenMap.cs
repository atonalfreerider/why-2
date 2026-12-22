using UnityEngine;

namespace Why
{
    /// <summary>
    /// Camera.WorldToScreenPoint of one camera at one moment, for many points: the matrices are read once and each point is plain
    /// arithmetic, where the engine's own call crosses into native code and works them out anew every time. In a headset the
    /// engine keeps answering (its views are the eyes' own).
    /// </summary>
    public readonly struct ScreenMap
    {
        readonly Camera engine;
        readonly Matrix4x4 clip;
        readonly Vector3 eye, ahead;
        readonly Rect pixels;

        public ScreenMap(Camera cam)
        {
            engine = Xr.XrSession.Active ? cam : null;
            clip = cam.projectionMatrix * cam.worldToCameraMatrix;
            Transform t = cam.transform;
            eye = t.position;
            ahead = t.forward;
            pixels = cam.pixelRect;
        }

        /// <summary>Screen pixels (origin bottom left), and in z how far the point is ahead of the camera (world units, negative behind it).</summary>
        public Vector3 Point(Vector3 p)
        {
            if (engine != null) return engine.WorldToScreenPoint(p);
            float x = clip.m00 * p.x + clip.m01 * p.y + clip.m02 * p.z + clip.m03;
            float y = clip.m10 * p.x + clip.m11 * p.y + clip.m12 * p.z + clip.m13;
            float w = clip.m30 * p.x + clip.m31 * p.y + clip.m32 * p.z + clip.m33;
            float half = Mathf.Abs(w) > 1e-7f ? 0.5f / w : 0;
            return new Vector3(pixels.x + pixels.width * (0.5f + x * half), pixels.y + pixels.height * (0.5f + y * half),
                ahead.x * (p.x - eye.x) + ahead.y * (p.y - eye.y) + ahead.z * (p.z - eye.z));
        }
    }
}
