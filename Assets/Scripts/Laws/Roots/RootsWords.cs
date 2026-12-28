using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The words that come with the pointer: a small card by it that says what an equation is called and what it says, and, where a shown law's
    /// light shines, a word that it began there.
    /// </summary>
    internal sealed class RootsWords
    {
        sealed class Block
        {
            public RectTransform At;
            public CanvasGroup Group;
            public Vector2 Size, Place;
            public bool Stands;
        }

        const string Eight = "240 points in eight dimensions, each joined to its 56 nearest. Nobody knows whether nature is built on it. Here it stands for all rules.";

        readonly Canvas canvas;
        readonly Block card, begun;
        readonly TextMeshProUGUI name, says, grade, begunText;
        readonly RawImage formula;
        RootItem carded;
        bool cardedStar;
        Law begunOf;

        static readonly Color Quiet = new Color(0.72f, 0.74f, 0.78f);

        public RootsWords(Transform parent)
        {
            // (over the button "Why are you here?" and the list of laws, under the card of one)
            canvas = UiFactory.CreateCanvas("RootWords", 45, parent);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            card = Make("Card");
            UiFactory.Panel(card.At, "Plate", new Color(0.03f, 0.03f, 0.034f, 1), false).rectTransform.Fill();
            name = HudKit.Line(card.At, "Name", "", 19, GraphStyle.Text);
            says = HudKit.Line(card.At, "Says", "", 16, Quiet);
            says.textWrappingMode = TextWrappingModes.Normal;
            grade = HudKit.Line(card.At, "Grade", "", 15, Quiet);
            formula = LawUi.Formula(card.At, "Formula");
            begun = Make("Begun");
            begunText = HudKit.Line(begun.At, "Text", "", 18, GraphStyle.Text, FontStyles.Normal, TextAlignmentOptions.Top);
            LabelSystem.KeepClear(card.At);
            LabelSystem.KeepClear(begun.At);
            for (int i = 0; i < rooms.Length; i++)
            {
                rooms[i] = UiFactory.Rect(canvas.transform, "Room");
                rooms[i].Place(Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
                rooms[i].gameObject.SetActive(false);
                LabelSystem.KeepClear(rooms[i]);
            }

            card.At.gameObject.SetActive(false);
            begun.At.gameObject.SetActive(false);
        }

        Block Make(string called)
        {
            RectTransform rt = UiFactory.Rect(canvas.transform, called);
            rt.Place(Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Block b = new Block { At = rt, Group = rt.gameObject.AddComponent<CanvasGroup>() };
            b.Group.alpha = 0;
            return b;
        }

        static void Show(Block b, bool on)
        {
            on &= b.Stands;
            float to = Mathf.MoveTowards(b.Group.alpha, on ? 1 : 0, GraphTime.Delta * 9);
            if (b.At.gameObject.activeSelf != (on || to > 0)) b.At.gameObject.SetActive(on || to > 0);
            if (b.Group.alpha != to) b.Group.alpha = to;
        }

        static void Put(Block b, Vector2 at)
        {
            b.Stands = true;
            if ((b.Place - at).sqrMagnitude < 0.25f) return;
            b.Place = at;
            b.At.anchoredPosition = at;
        }

        /// <summary>The small E8 and the equations at either side of it: no name of the picture goes there.</summary>
        readonly RectTransform[] rooms = new RectTransform[3];

        readonly Rect[] taken = new Rect[3];

        /// <param name="place">What it takes of the screen, in pixels; nothing: no room is kept.</param>
        public void Keep(int k, Rect place)
        {
            bool on = place.width > 0;
            if (rooms[k].gameObject.activeSelf != on) rooms[k].gameObject.SetActive(on);
            if (!on || (taken[k].min - place.min).sqrMagnitude + (taken[k].max - place.max).sqrMagnitude < 0.5f) return;
            taken[k] = place;
            float scale = Mathf.Max(canvas.scaleFactor, 1e-3f);
            rooms[k].anchoredPosition = place.min / scale;
            rooms[k].sizeDelta = place.size / scale;
        }

        /// <summary>Nothing of the words stands or is going.</summary>
        public bool Still => !card.Stands && !begun.Stands && card.Group.alpha <= 0 && begun.Group.alpha <= 0;

        public void Tick(RootsLayer layer, CameraRig rig, bool here)
        {
            float scale = Mathf.Max(canvas.scaleFactor, 1e-3f);
            Card(layer, rig.Cam, scale, here);
            Begun(layer, rig.Cam, scale);
        }

        void Card(RootsLayer layer, Camera cam, float scale, bool here)
        {
            RootItem over = layer.Over;
            bool star = over == null && layer.OverStar, on = here && (over != null || star);
            if (on && (over != carded || star != cardedStar || !card.Stands))
            {
                (carded, cardedStar) = (over, star);
                Law law = over?.Law;
                float wide = ScreenLayout.IsPortrait ? 250 : 330;
                name.text = star ? "E8" : LawUi.Rich(law != null ? law.name : over.Form.name);
                says.text = star ? Eight : LawUi.Rich(law != null ? law.says : over.Form.says);
                // how surely it holds, in a word, where that is not sure
                grade.text = law != null && law.Grade != LawGrade.Law && law.Grade != LawGrade.Rule ? law.GradeWords : "";
                name.textWrappingMode = TextWrappingModes.NoWrap;
                Vector2 a = name.GetPreferredValues(name.text, 1000, 0);
                wide = Mathf.Max(wide, Mathf.Min(a.x, ScreenLayout.IsPortrait ? 440 : 520));
                Vector2 b = says.GetPreferredValues(says.text, wide, 0), c = grade.text.Length > 0 ? grade.GetPreferredValues(grade.text, wide, 0) : Vector2.zero, d = Vector2.zero;
                // a law a list points at, and whose equation has no room in the picture, shows it here
                bool bare = law != null && !over.Written && law.formula != null;
                formula.enabled = bare;
                if (bare)
                {
                    LawUi.Write(formula, law);
                    formula.color = GraphStyle.Text;
                    d = LawUi.Sized(law.formula, wide, 70, 24 / LawFormula.Letter);
                }

                float x = 14, y = -11;
                wide = Mathf.Max(a.x, Mathf.Max(Mathf.Min(b.x, wide), Mathf.Max(c.x, d.x)));
                Line(name.rectTransform, a, 4);
                Line(formula.rectTransform, d, bare ? 6 : 0);
                Line(says.rectTransform, new Vector2(wide, b.y), 3);
                Line(grade.rectTransform, c, 0);
                grade.gameObject.SetActive(c.y > 0);
                card.Size = new Vector2(wide + 2 * x, 11 - y - 3);
                card.At.sizeDelta = card.Size;

                void Line(RectTransform rt, Vector2 size, float under)
                {
                    rt.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), size);
                    y -= size.y + (size.y > 0 ? under : 0);
                }
            }

            if (on)
            {
                Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight) / scale, p = layer.CardAt(cam) / scale;
                // under the pointer to the right; where the screen ends, or the key and the line of time begin, to the other side
                float low = Mathf.Max(100, Director.PanelPlacement.LegendTop + 8);
                Vector2 at = p + new Vector2(18, -card.Size.y - 16);
                if (at.x + card.Size.x > screen.x - 8) at.x = p.x - 14 - card.Size.x;
                if (at.y < low) at.y = p.y + 20;
                at.x = Mathf.Clamp(at.x, 8, Mathf.Max(8, screen.x - card.Size.x - 8));
                at.y = Mathf.Clamp(at.y, low, Mathf.Max(low, screen.y - card.Size.y - 8));
                Put(card, at);
            }
            else card.Stands = false;

            Show(card, on);
        }

        void Begun(RootsLayer layer, Camera cam, float scale)
        {
            Law law = LawDesk.Shown;
            bool on = law != null && layer.Shines && (law.from == null || law.from.Value > 1e6) && !GraphRoot.Instance.TourActive;
            if (on)
            {
                Vector3 s = cam.WorldToScreenPoint(layer.ShineAt);
                on = s.z > 0 && s.x > 0 && s.x < cam.pixelWidth && s.y > 0 && s.y < cam.pixelHeight;
                if (on)
                {
                    if (begunOf != law)
                    {
                        begunOf = law;
                        // only what holds began to rule; a model and a guess speak of what began, and are not said to have ruled
                        string what = law.Grade == LawGrade.Model ? "a model of what began here"
                            : law.Grade == LawGrade.Conjecture ? "a guess about what began here" : "began to rule here";
                        begunText.text = law.name + "\n<size=85%><color=#B8BCC6>" + what + "</color></size>";
                        Vector2 size = HudKit.Measure(begunText, begunText.text);
                        // (with air round the words: the labels of the picture keep that far off)
                        begun.Size = size + new Vector2(20, 24);
                        begun.At.sizeDelta = begun.Size;
                        begunText.rectTransform.Fill();
                        begunText.alignment = TextAlignmentOptions.Center;
                    }

                    Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight) / scale, p = (Vector2)s / scale;
                    Vector2 at = p + new Vector2(-begun.Size.x * 0.5f, 14);
                    at.x = Mathf.Clamp(at.x, 8, screen.x - begun.Size.x - 8);
                    if (at.y + begun.Size.y > screen.y - 8) at.y = p.y - 26 - begun.Size.y;
                    Put(begun, at);
                }
            }

            if (!on) begun.Stands = false;
            Show(begun, on);
        }
    }
}
