using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Why.Laws
{
    /// <summary>
    /// The row of cut plates under a law's picture, one for each value of the number that can be turned: the chosen one white, the
    /// others dark steel, a notch under the book's own. A click chooses one, a drag goes across them; the whole height of the
    /// row is hit, not only the plates.
    /// </summary>
    internal sealed class LawPlates : MaskableGraphic, IPointerDownHandler, IDragHandler, IPointerEnterHandler, IPointerExitHandler, IPointerMoveHandler
    {
        /// <summary>How far a plate's sides lean, and half the notch under one.</summary>
        const float Lean = 4f, Notch = 5f;

        static readonly Color Chosen = new Color(0.97f, 0.98f, 1f), Other = new Color(0.2f, 0.245f, 0.32f), Pointed = new Color(0.42f, 0.49f, 0.6f);

        int count, own, chosen, over = -1;
        float high, gap;
        Action<int> choose;

        public void Show(int plates, int start, float plate, float between, Action<int> turn)
        {
            (count, own, high, gap, choose) = (plates, start, plate, between, turn);
            chosen = start;
            SetVerticesDirty();
        }

        public void Choose(int which)
        {
            if (chosen == which) return;
            chosen = which;
            SetVerticesDirty();
        }

        public void OnPointerDown(PointerEventData e) => Take(e);

        public void OnDrag(PointerEventData e) => Take(e);

        public void OnPointerEnter(PointerEventData e) => Point(At(e, e.enterEventCamera));

        public void OnPointerMove(PointerEventData e) => Point(At(e, e.enterEventCamera));

        public void OnPointerExit(PointerEventData e) => Point(-1);

        void Take(PointerEventData e)
        {
            // (a finger counts as the left button)
            int at = e.button == PointerEventData.InputButton.Left ? At(e, e.pressEventCamera) : -1;
            if (at >= 0) choose?.Invoke(at);
        }

        void Point(int which)
        {
            if (over == which) return;
            over = which;
            SetVerticesDirty();
        }

        int At(PointerEventData e, Camera cam)
        {
            if (count <= 0 || !RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, e.position, cam, out Vector2 p)) return -1;
            Rect r = rectTransform.rect;
            return Mathf.Clamp((int)((p.x - r.xMin) / r.width * count), 0, count - 1);
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (count <= 0) return;
            Rect r = GetPixelAdjustedRect();
            // the row takes the pointer over all its height
            Quad(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin), Color.clear);
            float wide = (r.width - (count - 1) * gap) / count, low = r.center.y - high * 0.5f, up = low + high;
            for (int i = 0; i < count; i++)
            {
                float x = r.xMin + i * (wide + gap);
                // the ends of the row are straight, the cuts between lean
                float left = i == 0 ? 0 : Lean * 0.5f, right = i == count - 1 ? 0 : Lean * 0.5f;
                Color c = i == chosen ? Chosen : i == over ? Pointed : Other;
                Quad(vh, new Vector2(x - left, low), new Vector2(x + left, up), new Vector2(x + wide + right, up), new Vector2(x + wide - right, low), c);
                if (i != own) continue;
                float mid = x + wide * 0.5f, top = low - 3;
                Quad(vh, new Vector2(mid - Notch, top - Notch), new Vector2(mid, top), new Vector2(mid, top), new Vector2(mid + Notch, top - Notch), new Color(0.72f, 0.77f, 0.86f));
            }
        }

        void Quad(VertexHelper vh, Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color colour)
        {
            int i = vh.currentVertCount;
            Color32 k = colour * color;
            vh.AddVert(a, k, default);
            vh.AddVert(b, k, default);
            vh.AddVert(c, k, default);
            vh.AddVert(d, k, default);
            vh.AddTriangle(i, i + 1, i + 2);
            vh.AddTriangle(i, i + 2, i + 3);
        }
    }
}
