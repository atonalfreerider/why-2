using UnityEngine;
using UnityEngine.UI;
using Why.Humans.Lives;

namespace Why.Figures
{
    /// <summary>The small shape of points that stands for a role (<see cref="Roles"/>), on a panel as before the names on the graph.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RoleMark : MaskableGraphic
    {
        /// <summary>Radius of a point beside the radius of the shape.</summary>
        const float PointShare = 0.34f;

        static Texture2D dot;
        string role;

        public override Texture mainTexture => Dot();

        public static RoleMark Create(Transform parent)
        {
            RoleMark mark = UiFactory.Rect(parent, "Role").gameObject.AddComponent<RoleMark>();
            mark.raycastTarget = false;
            return mark;
        }

        public void Show(string of)
        {
            if (role == of) return;
            role = of;
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Vector2[] shape = Roles.Shape(role);
            if (shape == null) return;
            Rect rect = GetPixelAdjustedRect();
            float point = 0.5f * Mathf.Min(rect.width, rect.height) / (1 / PointShare + 1), radius = point / PointShare;
            for (int i = 0; i < shape.Length; i++)
            {
                float half = point * Roles.PointSize(role, i);
                Vector2 at = rect.center + shape[i] * radius;
                int first = vh.currentVertCount;
                for (int c = 0; c < 4; c++)
                {
                    Vector2 corner = new Vector2(c % 2, c / 2);
                    vh.AddVert(at + (corner * 2 - Vector2.one) * half, color, corner);
                }

                vh.AddTriangle(first, first + 2, first + 1);
                vh.AddTriangle(first + 1, first + 2, first + 3);
            }
        }

        /// <summary>A soft white disc, made once.</summary>
        static Texture2D Dot()
        {
            if (dot != null) return dot;
            const int size = 32;
            dot = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "RoleDot", wrapMode = TextureWrapMode.Clamp };
            Color32[] px = new Color32[size * size];
            for (int i = 0; i < px.Length; i++)
            {
                Vector2 at = new Vector2(i % size + 0.5f, i / size + 0.5f) * (2f / size) - Vector2.one;
                px[i] = new Color32(255, 255, 255, (byte)(255 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(1f, 0.55f, at.magnitude))));
            }

            dot.SetPixels32(px);
            dot.Apply(true, true);
            return dot;
        }
    }
}
