using UnityEngine;
using UnityEngine.UI;

namespace Why.CauseGraph
{
    /// <summary>
    /// A small cut stone of six sides for the frame: the knob of the switch, the mark before a group's word. White and grey only: faces lit
    /// from the upper left, a rim where it turns. Hollow: dark faces, only the rim bright.
    /// </summary>
    internal sealed class CgScreenStone : MaskableGraphic
    {
        bool hollow;

        public bool Hollow
        {
            get => hollow;
            set
            {
                if (hollow == value) return;
                hollow = value;
                SetVerticesDirty();
            }
        }

        public static CgScreenStone Make(Transform parent, string name, bool hollow = false)
        {
            var stone = UiFactory.Rect(parent, name).gameObject.AddComponent<CgScreenStone>();
            stone.raycastTarget = false;
            stone.hollow = hollow;
            return stone;
        }

        /// <summary>The tones of the six faces, from the one up and to the right, clockwise from above.</summary>
        static readonly float[] lit = { 0.80f, 0.55f, 0.36f, 0.46f, 0.66f, 1f };

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            Vector2 mid = r.center;
            float reach = 0.5f * Mathf.Min(r.width, r.height), rim = Mathf.Max(1.1f, reach * 0.14f);
            for (int i = 0; i < 6; i++)
            {
                Vector2 a = Corner(i), b = Corner(i + 1);
                float t = hollow ? 0.07f + 0.04f * lit[i] : lit[i] * 0.78f;
                Tri(vh, mid, mid + a * (reach - rim), mid + b * (reach - rim), new Color(t, t * 1.01f, t * 1.05f, 1) * color);
                float edge = hollow ? 0.55f + 0.45f * lit[i] : Mathf.Min(1, lit[i] + 0.2f);
                Color e = new Color(edge, edge, edge, 1) * color;
                Quad(vh, mid + a * (reach - rim), mid + a * reach, mid + b * reach, mid + b * (reach - rim), e);
            }
        }

        // pointed top and bottom
        static Vector2 Corner(int i)
        {
            float turn = (90 - 60 * i) * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
        }

        static void Tri(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Color col)
        {
            int n = vh.currentVertCount;
            vh.AddVert(a, col, Vector2.zero);
            vh.AddVert(b, col, Vector2.zero);
            vh.AddVert(c, col, Vector2.zero);
            vh.AddTriangle(n, n + 1, n + 2);
        }

        static void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color col)
        {
            Tri(vh, a, b, c, col);
            Tri(vh, a, c, d, col);
        }
    }
}
