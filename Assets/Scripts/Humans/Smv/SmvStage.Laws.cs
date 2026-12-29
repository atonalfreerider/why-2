using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Laws;
using Why.UI;

namespace Why.Humans.Smv
{
    /// <summary>
    /// Two laws on "Women and men" at rest: who is sought at what age, small beside the sentence about the typical man, and who ends up with whom, between
    /// the two pictures with a thin grey line up to the men's and down to the women's. Each opens its card. Only on a wide screen.
    /// </summary>
    public sealed partial class SmvStage
    {
        /// <summary>The year over which the law between the pictures stands: right of the famous names between them.</summary>
        const double BetweenYear = 2004;

        /// <summary>As high over their base line as the lines of the women mostly reach: the line down ends there.</summary>
        const float WomenReach = 0.83f;

        sealed class Hung
        {
            public Law Law;
            public RectTransform Box;
            public Image Plate, Up, Down;
            public RawImage Formula;
            public TextMeshProUGUI Name;
            public Vector2 Size, FormulaSize, NameSize;
            public bool Pointed;
        }

        Canvas lawCanvas;
        CanvasGroup lawGroup;
        Hung byAge, matching;
        float lawShown;

        Hung Hang(RectTransform all, string id, float wide, bool lines)
        {
            Law law = LawDesk.Book?.Of(id);
            if (law == null || law.formula == null) return null;
            Hung h = new Hung { Law = law };
            if (lines)
            {
                h.Up = UiFactory.Panel(all, "Up", Color.white, false);
                h.Down = UiFactory.Panel(all, "Down", Color.white, false);
                h.Up.sprite = h.Down.sprite = null;
            }

            Button b = LawUi.Bare(all, id, () => LawDesk.Show(h.Law));
            b.transition = Selectable.Transition.None;
            h.Box = (RectTransform)b.transform;
            h.Plate = (Image)b.targetGraphic;
            h.Plate.color = Plate;
            h.Formula = LawUi.Formula(h.Box, "Formula");
            LawUi.Write(h.Formula, law);
            h.Name = HudKit.Line(h.Box, "Name", law.name, 14, Color.white, FontStyles.Normal, TextAlignmentOptions.Top);
            h.FormulaSize = LawUi.Sized(law.formula, wide, 26, 1);
            h.NameSize = HudKit.Measure(h.Name, law.name);
            h.Size = new Vector2(Mathf.Max(h.FormulaSize.x, h.NameSize.x) + 10, h.FormulaSize.y + h.NameSize.y + 6);
            h.Formula.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -3), h.FormulaSize);
            h.Name.rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -3 - h.FormulaSize.y), h.NameSize);
            LawUi.Hover(b.gameObject, on =>
            {
                h.Pointed = on;
                if (on) LawDesk.Point(h.Law);
                else LawDesk.Unpoint(h.Law);
            });
            LabelSystem.KeepClear(h.Box);
            return h;
        }

        void TickLaws(CameraRig rig, float dt)
        {
            bool want = labelled == 1 && !labelledTall && alpha > 0.95f && fold < 0.01f && !rig.Flying && !GraphRoot.Instance.TourActive;
            if (want && lawCanvas == null)
            {
                lawCanvas = UiFactory.CreateCanvas("Laws of women and men", 39, transform);
                RectTransform all = UiFactory.Rect(lawCanvas.transform, "All").Fill();
                lawGroup = all.gameObject.AddComponent<CanvasGroup>();
                byAge = Hang(all, "value-by-age", 130, false);
                matching = Hang(all, "matching-market", 300, true);
            }

            if (lawCanvas == null) return;
            lawShown = Mathf.MoveTowards(lawShown, want ? 1 : 0, dt * (want ? 1.4f : 6));
            bool visible = lawShown > 0.01f;
            if (lawCanvas.gameObject.activeSelf != visible) lawCanvas.gameObject.SetActive(visible);
            if (!visible) return;
            lawGroup.alpha = lawShown;
            lawGroup.blocksRaycasts = want;
            Light(byAge);
            Light(matching);
            if (!want) return;
            Camera cam = rig.Cam;
            float k = 1 / UiFactory.CanvasScale;
            Vector2 At(Vector3 data) => k * (Vector2)cam.WorldToScreenPoint(GraphWarp.ToWorld(data));
            if (matching != null)
            {
                Vector2 men = At(On(false, BetweenYear, 0)), women = At(On(true, BetweenYear, WomenReach));
                Vector2 middle = 0.5f * (men + women), half = 0.5f * matching.Size;
                bool room = men.y - women.y > matching.Size.y + 12;
                matching.Box.gameObject.SetActive(room);
                matching.Up.enabled = matching.Down.enabled = room;
                if (room)
                {
                    matching.Box.Place(Vector2.zero, Vector2.zero, middle - half, matching.Size);
                    matching.Up.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0), new Vector2(middle.x, middle.y + half.y), new Vector2(1.5f, men.y - middle.y - half.y));
                    matching.Down.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 1), new Vector2(middle.x, middle.y - half.y), new Vector2(1.5f, middle.y - half.y - women.y));
                }
            }

            if (byAge == null || typical.Count == 0) return;
            // (a law's card opens where it stands: there it goes, or its upper half would look out over the card)
            bool free = LawDesk.Shown == null;
            if (byAge.Box.gameObject.activeSelf != free) byAge.Box.gameObject.SetActive(free);
            if (!free) return;
            LabelSpec man = typical[typical.Count - 1];
            Vector2 start = At(man.Data) + man.PixelOffset;
            float end = start.x + HudKit.Measure(byAge.Name, man.Text).x * man.SizePx / byAge.Name.fontSize + 14;
            float width = UiFactory.CanvasSize.x;
            // right of the sentence, else over it
            Vector2 at = end + byAge.Size.x < width - 24
                ? new Vector2(end, start.y - 0.5f * byAge.Size.y)
                : new Vector2(Mathf.Min(start.x, width - 24 - byAge.Size.x), start.y + 14);
            byAge.Box.Place(Vector2.zero, Vector2.zero, at, byAge.Size);
        }

        static void Light(Hung h)
        {
            if (h == null) return;
            bool lit = h.Pointed || LawDesk.Shown == h.Law;
            h.Formula.color = lit ? Color.white : new Color(0.9f, 0.91f, 0.94f);
            h.Name.color = lit ? Color.white : new Color(0.72f, 0.74f, 0.79f);
            if (h.Up != null) h.Up.color = h.Down.color = lit ? Color.white : new Color(0.5f, 0.52f, 0.57f);
        }
    }
}
