using TMPro;
using UnityEngine;

namespace Why
{
    /// <summary>
    /// A body in its own space (unit radius) that a view sets down on the graph: at a point of data space, some pixels beside it, of
    /// a size in pixels from the view's own camera, so that a view's composition is its own choice while the place stays measured.
    /// It lights up where it belongs and goes out there; closer up it is simply larger.
    /// </summary>
    public sealed class Standing
    {
        const float FadeSpeed = 1.6f;

        static readonly int AtId = Shader.PropertyToID("_At"), RawId = Shader.PropertyToID("_Raw");

        public readonly MeshRenderer Renderer;
        public readonly Material Material;

        /// <summary>The point it belongs to (u, y, rho), its radius and its shift beside that point in world units.</summary>
        public Vector3 Data { get; private set; }
        public float Radius { get; private set; }
        public Vector3 Shift { get; private set; }

        /// <summary>How it stands to the eye.</summary>
        public Quaternion Turn { get; private set; } = Quaternion.identity;

        public float Alpha { get; private set; }
        public bool Here { get; private set; }

        Vector3 nextData, nextShift;
        float nextRadius, above;
        Quaternion look = Quaternion.identity;

        public Standing(MeshRenderer renderer, Material material)
        {
            Renderer = renderer;
            Material = material;
            material.SetFloat(RawId, 1);
            renderer.enabled = false;
        }

        /// <summary>Sets it down for a view: <paramref name="px"/> its radius and <paramref name="shift"/> its place beside the point
        /// (pixels at 1080p), seen from <paramref name="above"/> degrees over its plane.</summary>
        public void Stand(ViewPreset preset, in WarpState warp, Vector3 data, float px, Vector2 shift, float above)
        {
            CameraPose pose = preset.Pose();
            look = Look(pose);
            this.above = above;
            Vector3 ahead = look * Vector3.forward, at = GraphWarp.ToWorld(data.x, data.y, data.z, warp);
            float depth = pose.Distance + Vector3.Dot(at - pose.Target, ahead);
            float unit = depth * 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
            nextData = data;
            nextRadius = px * Narrow * unit;
            nextShift = (look * Vector3.right * shift.x + look * Vector3.up * shift.y) * unit;
            Here = true;
        }

        public void Leave() => Here = false;

        /// <summary>Fades it and sets it in its place; true while it can be seen.</summary>
        public bool Tick(CameraRig rig)
        {
            if (Here && (Alpha <= 0 || (nextData - Data).sqrMagnitude < 1e-12f))
            {
                Data = nextData;
                Radius = nextRadius;
                Shift = nextShift;
            }

            // it goes out in one place and lights up in the next instead of sliding across the graph
            bool leaves = !Here || (nextData - Data).sqrMagnitude >= 1e-12f;
            Alpha = Mathf.MoveTowards(Alpha, leaves ? 0 : 1, GraphTime.Delta * FadeSpeed);
            bool shown = Alpha > 0;
            if (Renderer.enabled != shown) Renderer.enabled = shown;
            if (!shown) return false;
            Turn = Facing(Place - Eye(rig, look), look * Vector3.up, above, 0);
            Renderer.transform.localScale = Vector3.one * Radius;
            Material.SetVector(AtId, new Vector4(Data.x, Data.y, Data.z, 0));
            GraphMaterials.SetAlpha(Material, Alpha);
            return true;
        }

        public Vector3 Place => GraphWarp.ToWorld(Data.x, Data.y, Data.z) + Shift;

        /// <summary>Where it is going to stand, and how large (world units): what keeps off it need not wait until it is there.</summary>
        public Vector3 Goal => GraphWarp.ToWorld(nextData.x, nextData.y, nextData.z) + nextShift;
        public float GoalRadius => nextRadius;

        /// <summary>A narrow screen has less room beside each.</summary>
        public static float Narrow => Mathf.Clamp(ScreenLayout.Aspect / 1.6f, 0.62f, 1);

        /// <summary>The way a pose looks.</summary>
        public static Quaternion Look(in CameraPose pose) => Quaternion.Euler(pose.Pitch, pose.Yaw, 0);

        /// <summary>Where the eye would be if it still looked the way the view set it: it goes with a pan, a zoom and the tour's stops, and
        /// stays when the user walks round, so that a body is a body.</summary>
        public static Vector3 Eye(CameraRig rig, Quaternion look) => rig.Pose.Target - look * Vector3.forward * rig.Pose.Distance;

        /// <summary>Turns a body so that an eye looking along <paramref name="sight"/>, its head up along <paramref name="eyeUp"/>, sees
        /// its plane from <paramref name="above"/> degrees over it, leaning <paramref name="roll"/> degrees to the side: the same
        /// shape wherever in the frame it stands.</summary>
        public static Quaternion Facing(Vector3 sight, Vector3 eyeUp, float above, float roll)
        {
            Vector3 f = sight.normalized, r = Vector3.Cross(eyeUp, f).normalized, up = Vector3.Cross(f, r);
            float e = above * Mathf.Deg2Rad;
            Vector3 pole = up * Mathf.Cos(e) - f * Mathf.Sin(e);
            return Quaternion.AngleAxis(roll, f) * Quaternion.LookRotation(Vector3.Cross(r, pole), pole);
        }

        /// <summary>The body's radius and its shift from its point, in the pixels labels are placed in.</summary>
        public float OnScreen(CameraRig rig, out Vector2 shift)
        {
            float px = rig.PixelsPerUnit(Place) / LabelSystem.UiScale;
            Transform eye = rig.Cam.transform;
            shift = new Vector2(Vector3.Dot(Shift, eye.right), Vector3.Dot(Shift, eye.up)) * px;
            return Radius * px;
        }

        /// <summary>Puts a name on a side of its body (0 under it, 1 right, 2 left, 3 over); true once it has moved more than the eye
        /// forgives (<paramref name="slack"/> pixels; none beside a body that travels).</summary>
        public static bool Beside(LabelSpec name, int side, Vector2 offset, float slack = 1.5f)
        {
            TextAlignmentOptions align = side == 1 ? TextAlignmentOptions.Left : side == 2 ? TextAlignmentOptions.Right : TextAlignmentOptions.Center;
            if (name.Align == align && (name.PixelOffset - offset).sqrMagnitude <= slack * slack) return false;
            if (name.Align != align) name.TextVersion++; // a label on screen is set again only when its text is new
            name.Align = align;
            name.PixelOffset = offset;
            return true;
        }
    }
}
