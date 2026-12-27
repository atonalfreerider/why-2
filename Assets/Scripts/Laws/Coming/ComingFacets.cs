using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// Flat facets drawn on a card (Docs/handoff/forms.md): each face one tone, lit from the upper left, light on the edge where the form turns.
    /// Places are measured from the sheet's left top, across and down. Whoever draws clears it first; nothing is built in a frame in which
    /// nothing is drawn anew.
    /// </summary>
    internal sealed class ComingFacets : MaskableGraphic
    {
        struct Corner
        {
            public Vector2 At;
            public Color32 Color;
        }

        // three in a row are a triangle
        readonly List<Corner> corners = new List<Corner>(256);

        /// <summary>How far an edge fades into what is behind it (canvas units): a tilted plank without it has steps.</summary>
        const float Soft = 0.8f;

        public static ComingFacets New(Transform parent, string name)
        {
            RectTransform r = UiFactory.Rect(parent, name);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1);
            r.anchoredPosition = r.sizeDelta = Vector2.zero;
            ComingFacets f = r.gameObject.AddComponent<ComingFacets>();
            f.raycastTarget = false;
            return f;
        }

        public void Clear()
        {
            corners.Clear();
            SetVerticesDirty();
        }

        void Add(Vector2 at, Color color) => corners.Add(new Corner { At = at, Color = color });

        void Triangle(Vector2 a, Vector2 b, Vector2 c, Color color)
        {
            Add(a, color);
            Add(b, color);
            Add(c, color);
            SetVerticesDirty();
        }

        /// <summary>A face of four corners, going round, with soft edges.</summary>
        public void Face(Vector2 a, Vector2 b, Vector2 c, Vector2 d, Color color)
        {
            Triangle(a, b, c, color);
            Triangle(a, c, d, color);
            Vector2 middle = 0.25f * (a + b + c + d);
            Color gone = color;
            gone.a = 0;
            Rim(a, b);
            Rim(b, c);
            Rim(c, d);
            Rim(d, a);

            void Rim(Vector2 from, Vector2 to)
            {
                Vector2 along = to - from, out_ = new Vector2(along.y, -along.x).normalized * Soft;
                if (Vector2.Dot(out_, 0.5f * (from + to) - middle) < 0) out_ = -out_;
                Add(from, color);
                Add(to, color);
                Add(to + out_, gone);
                Add(from, color);
                Add(to + out_, gone);
                Add(from + out_, gone);
            }
        }

        /// <summary>A tier's colour in so much light; <paramref name="bright"/> lifts it toward white, for a face the lamp stands over.</summary>
        static Color Tone(Color tier, float light, float bright = 0)
        {
            Color c = Color.Lerp(tier * Mathf.Min(light, 1), Color.white, bright + Mathf.Max(0, light - 1) * 0.5f);
            c.a = 1;
            return c;
        }

        /// <summary>
        /// A plank seen from a little above and the right: its front <paramref name="w"/> by <paramref name="h"/> round <paramref name="middle"/>,
        /// turned by <paramref name="tilt"/> degrees, so deep, in so much light. <paramref name="lit"/>: the edge where it turns to the lamp shines.
        /// </summary>
        public void Plank(Vector2 middle, float w, float h, float depth, float tilt, Color tier, float light, bool lit = false)
        {
            float cos = Mathf.Cos(tilt * Mathf.Deg2Rad), sin = Mathf.Sin(tilt * Mathf.Deg2Rad);
            Vector2 At(float x, float y) => middle + new Vector2(cos * x - sin * y, sin * x + cos * y);
            Vector2 tl = At(-0.5f * w, -0.5f * h), tr = At(0.5f * w, -0.5f * h), br = At(0.5f * w, 0.5f * h), bl = At(-0.5f * w, 0.5f * h);
            Vector2 d = new Vector2(depth, -0.8f * depth), split = 0.5f * (tl + tr) + 0.18f * (tr - tl);
            if (depth > 0)
            {
                Face(tl, tl + d, tr + d, tr, Tone(tier, light, 0.14f * light));
                Face(tr, tr + d, br + d, br, Tone(tier, 0.40f * light));
            }

            // the front is cut in two facets of tones a little apart
            Face(tl, split, bl, bl, Tone(tier, 0.82f * light));
            Face(split, tr, br, bl, Tone(tier, 0.68f * light));
            if (lit) Face(tl, tr, tr + 1.6f * (br - tr).normalized, tl + 1.6f * (bl - tl).normalized, Tone(tier, light, 0.55f));
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Color own = color;
            for (int i = 0; i < corners.Count; i++)
            {
                Corner c = corners[i];
                vh.AddVert(new Vector3(c.At.x, -c.At.y), (Color32)((Color)c.Color * own), Vector4.zero);
                if (i % 3 == 2) vh.AddTriangle(i - 2, i - 1, i);
            }
        }
    }
}
