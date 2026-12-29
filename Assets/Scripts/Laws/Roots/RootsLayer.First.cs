using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Causes;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The first equations on the white line: in "Cosmos", left of the Big Bang where it is dark, three laws from the first minutes hang on short white branches
    /// from the line that runs from E8 to the Big Bang, each its formula with its name under it, and each opens its card. They belong to the picture at rest and
    /// are gone where the E8 is gone. What finds no room on the screen is left out, the last of the list first.
    /// </summary>
    public sealed partial class RootsLayer
    {
        static readonly int[] NameBreaks = { 60, 21 };

        public static readonly string[] FirstLaws = { "residual-strong-force", "coulomb", "friedmann" };

        /// <summary>Canvas units: how high a letter of their formulas is, how high and broad one may be at most, the branch, the margin at the screen's edge and between two of them.</summary>
        const float FirstLetter = 15, FirstHigh = 44, FirstWide = 260, Branch_ = 22, FirstEdge = 24, FirstApart = 8;

        sealed class Hanging
        {
            public Law Law;
            public RectTransform Box, Twig;
            public RawImage Formula;
            public TextMeshProUGUI Name;
            public Image TwigLine;
            public bool Pointed;
        }

        readonly List<Hanging> hanging = new List<Hanging>();
        Canvas firstCanvas;
        CanvasGroup firstGroup;
        TextMeshProUGUI firstHead;
        float firstShown;
        (int camera, int screen, Vector2 canvas, Vector2 at) firstLaid;

        void BuildFirst()
        {
            firstCanvas = UiFactory.CreateCanvas("First laws", 39, transform);
            RectTransform all = UiFactory.Rect(firstCanvas.transform, "All").Fill();
            firstGroup = all.gameObject.AddComponent<CanvasGroup>();
            firstHead = HudKit.Line(all, "Head", "From the first minutes on", 14, GraphStyle.TextDim, FontStyles.Normal, TextAlignmentOptions.BottomRight);
            foreach (string id in FirstLaws)
            {
                Law law = book.Of(id);
                if (law == null || law.formula == null) continue;
                Hanging h = new Hanging { Law = law };
                Button b = LawUi.Bare(all, id, () => LawDesk.Show(h.Law));
                // no ground of its own: it stands on the dark
                b.transition = Selectable.Transition.None;
                ((Image)b.targetGraphic).color = new Color(1, 1, 1, 0);
                h.Box = (RectTransform)b.transform;
                h.Formula = LawUi.Formula(h.Box, "Formula");
                LawUi.Write(h.Formula, law);
                h.Name = HudKit.Line(h.Box, "Name", "", 14, Color.white, FontStyles.Normal, TextAlignmentOptions.TopRight);
                h.TwigLine = UiFactory.Panel(all, "Branch", Color.white, false);
                h.TwigLine.sprite = null;
                h.Twig = h.TwigLine.rectTransform;
                LawUi.Hover(b.gameObject, on =>
                {
                    h.Pointed = on;
                    if (on) LawDesk.Point(h.Law);
                    else LawDesk.Unpoint(h.Law);
                });
                LabelSystem.KeepClear(h.Box);
                hanging.Add(h);
            }
        }

        void TickFirst(CameraRig rig, bool away, float dt)
        {
            bool want = stand == Stand.Cosmos && !away && !leading && !rig.Flying && !crowded && alpha > 0.9f && round != null && strand != null;
            if (want && firstCanvas == null) BuildFirst();
            if (firstCanvas == null) return;
            firstShown = Mathf.MoveTowards(firstShown, want ? 1 : 0, dt * (want ? 1.4f : 6));
            bool visible = firstShown > 0.01f;
            if (firstCanvas.gameObject.activeSelf != visible) firstCanvas.gameObject.SetActive(visible);
            if (!visible) return;
            firstGroup.alpha = firstShown;
            firstGroup.blocksRaycasts = want;
            foreach (Hanging h in hanging)
            {
                bool lit = h.Pointed || LawDesk.Shown == h.Law;
                h.Formula.color = lit ? Color.white : new Color(0.9f, 0.91f, 0.94f);
                h.Name.color = lit ? Color.white : new Color(0.72f, 0.74f, 0.79f);
                h.TwigLine.color = new Color(1, 1, 1, lit ? 1 : 0.6f);
            }

            // (all that moves the line on the screen: the eye, the warp that carries the Big Bang, the screen, and where E8 stands)
            var now = (rig.Version + GraphWarp.Version * 7919, ScreenLayout.Version, UiFactory.CanvasSize, place.At);
            if (!want || now.Equals(firstLaid)) return;
            firstLaid = now;
            LayFirst(rig.Cam);
        }

        /// <summary>Under the Big Bang's height, one under the other, each as near the line as its own breadth lets it.</summary>
        void LayFirst(Camera cam)
        {
            float k = 1 / UiFactory.CanvasScale;
            List<Vector2> line = new List<Vector2>(strand.Length);
            foreach (Vector2 p in strand) line.Add(k * (Vector2)cam.WorldToScreenPoint(World(round, p)));
            // (the line ends in the Big Bang; over it stand the names of the first moments)
            float top = line[line.Count - 1].y + 14;
            firstHead.enabled = false;
            bool full = false;
            float headRight = 0, head = top;
            top -= 22;
            foreach (Hanging h in hanging)
            {
                Vector2 formula = LawUi.Sized(h.Law.formula, FirstWide, FirstHigh, FirstLetter / LawFormula.Letter);
                // its name on one line where the line leaves that room, else on two
                float wide = 0, high = 0, foot = 0, right = 0;
                Vector2 words = default;
                foreach (int letters in NameBreaks)
                {
                    h.Name.text = CausesLayer.Wrap(h.Law.name, letters);
                    words = HudKit.Measure(h.Name, h.Name.text);
                    wide = Mathf.Max(formula.x, words.x) + 4;
                    high = formula.y + words.y + 2;
                    foot = top - high;
                    right = At(line, top - 0.5f * formula.y);
                    for (float y = foot; y <= top; y += 6) right = Mathf.Min(right, At(line, y));
                    right -= Branch_;
                    if (right - wide >= FirstEdge) break;
                }

                full |= right - wide < FirstEdge || foot < line[0].y;
                h.Box.gameObject.SetActive(!full);
                h.Twig.gameObject.SetActive(!full);
                if (full) continue;
                h.Box.Place(Vector2.zero, Vector2.zero, new Vector2(right - wide, foot), new Vector2(wide, high));
                h.Formula.rectTransform.Place(Vector2.one, Vector2.one, new Vector2(-2, -2), formula);
                h.Name.rectTransform.Place(Vector2.one, Vector2.one, new Vector2(-2, -2 - formula.y), words);
                float mid = top - 2 - 0.5f * formula.y, to = At(line, mid);
                h.Twig.Place(Vector2.zero, new Vector2(0, 0.5f), new Vector2(right + 2, mid), new Vector2(to - right - 2, 1.5f));
                // (its heading a little further out: beside it glow the crystals of the Big Bang)
                if (!firstHead.enabled) (firstHead.enabled, headRight) = (true, right - 14);
                top = foot - FirstApart;
            }

            if (firstHead.enabled) firstHead.rectTransform.Place(Vector2.zero, new Vector2(1, 0), new Vector2(headRight, head - 20), new Vector2(220, 18));
        }

        /// <summary>Where the line runs across at a height.</summary>
        static float At(List<Vector2> line, float y)
        {
            for (int i = 1; i < line.Count; i++)
            {
                if (line[i].y >= y) return Mathf.Lerp(line[i - 1].x, line[i].x, Mathf.InverseLerp(line[i - 1].y, line[i].y, y));
            }

            return line[line.Count - 1].x;
        }
    }
}
