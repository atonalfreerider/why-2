using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>What everything that shows a law shares: its whites and greys, its formula as a picture, and when nothing may show by itself.</summary>
    internal static class LawUi
    {
        /// <summary>The rules are white and grey: a law's dot is the whiter, the better it is proven.</summary>
        public static Color White(LawGrade grade)
        {
            float v = grade == LawGrade.Law ? 0.98f : grade == LawGrade.Rule ? 0.74f : grade == LawGrade.Model ? 0.52f : grade == LawGrade.Conjecture ? 0.36f : 0.27f;
            return new Color(v, v, v);
        }

        /// <summary>The same ramp where it colours letters: the darkest of them can still be read.</summary>
        public static Color Ink(LawGrade grade)
        {
            float v = grade == LawGrade.Law ? 0.98f : grade == LawGrade.Rule ? 0.84f : grade == LawGrade.Model ? 0.71f : grade == LawGrade.Conjecture ? 0.6f : 0.47f;
            return new Color(v, v, v);
        }

        /// <summary>
        /// The book's raised and lowered figures, larger than the font's own: at the size of small text its superscript was too small
        /// for the minus of an exponent to show at all.
        /// </summary>
        public static string Rich(string s) => s == null || s.IndexOf('<') < 0 ? s : s.Replace("<sup>", "<voffset=0.38em><size=74%>")
            .Replace("<sub>", "<voffset=-0.16em><size=74%>").Replace("</sup>", "</size></voffset>").Replace("</sub>", "</size></voffset>");

        /// <summary>The same words without their raising, for where tags are not read.</summary>
        public static string Plain(string s) => s == null || s.IndexOf('<') < 0 ? s : s.Replace("<sup>", "").Replace("<sub>", "").Replace("</sup>", "").Replace("</sub>", "");

        /// <summary>Steel: frames, axes and what is a state.</summary>
        public static readonly Color Steel = new Color(0.46f, 0.54f, 0.66f);

        /// <summary>A tour, a walk or a film runs: then nothing of the laws shows by itself.</summary>
        public static bool Quiet => GraphRoot.Instance == null || !GraphRoot.Instance.IsLoaded || GraphRoot.Instance.TourActive || GraphReveal.On || FrontierWalk.Running;

        /// <summary>How large a formula is drawn: as large as asked (canvas units to a pixel of its picture), within a width and a height.</summary>
        public static Vector2 Sized(LawFormula f, float width, float height, float scale)
        {
            float s = Mathf.Min(scale, width / Mathf.Max(f.w, 1), height / Mathf.Max(f.h, 1));
            return new Vector2(f.w * s, f.h * s);
        }

        /// <summary>A place for a formula: white by itself, its picture and rectangle are set by <see cref="Write"/>.</summary>
        public static RawImage Formula(Transform parent, string name)
        {
            RawImage image = UiFactory.Rect(parent, name).gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            return image;
        }

        public static void Write(RawImage image, Law law)
        {
            Texture2D picture = LawDesk.Picture(law.formula);
            image.enabled = picture != null;
            if (picture == null) return;
            image.texture = picture;
            image.uvRect = law.formula.Place;
        }

        /// <summary>A button without a box: its words are all there is, and they get a light ground under the pointer.</summary>
        public static Button Bare(Transform parent, string name, System.Action click)
        {
            Button b = HudKit.Button(parent, name, "", 15, click);
            ((Image)b.targetGraphic).color = new Color(1, 1, 1, 0.004f);
            return b;
        }

        /// <summary>A word the pointer turns into a hand over (the cursor is the frontier's to draw; here it only brightens).</summary>
        public static void Hover(GameObject thing, System.Action<bool> changed) => thing.AddComponent<HoverRelay>().Changed = changed;
    }
}
