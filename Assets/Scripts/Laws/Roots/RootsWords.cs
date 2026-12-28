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

            /// <summary>For how long it has been asked for.</summary>
            public float For;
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

        /// <param name="after">So long its place is kept before its words come: what lay there has gone by then.</param>
        static void Show(Block b, bool on, float after = 0)
        {
            on &= b.Stands;
            b.For = on ? b.For + GraphTime.Delta : 0;
            float to = Mathf.MoveTowards(b.Group.alpha, on && b.For > after ? 1 : 0, GraphTime.Delta * 9);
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

        /// <summary>So far from its light the mark may stand at most.</summary>
        const float Near = 90f;

        void Begun(RootsLayer layer, Camera cam, float scale)
        {
            Law law = LawDesk.Shown;
            bool on = law != null && layer.Shines && (law.from == null || law.from.Value > 1e6) && !GraphRoot.Instance.TourActive;
            if (on)
            {
                Vector3 s = cam.WorldToScreenPoint(layer.ShineAt);
                Rect over = LawCard.Current != null ? LawCard.Current.OnScreen : default;
                on = s.z > 0 && s.x > 0 && s.x < cam.pixelWidth && s.y > 0 && s.y < cam.pixelHeight && !over.Contains(s);
                if (on)
                {
                    if (begunOf != law)
                    {
                        if (begunOf == null)
                        {
                            // a soft dark under the words, made when first asked for: at the edge of the screen they stand on the picture itself
                            RectTransform under = HudSoft.Under(begun.At, "Plate").rectTransform.Fill(-14, -4, -14, -4);
                            under.SetAsFirstSibling();
                        }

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

                    // on the inside of the ring, where the picture is empty: a year number under it makes way. Where the edge of the screen pushes
                    // it back over its point, on the other side
                    Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight) / scale, p = (Vector2)s / scale;
                    Vector2 way = (Vector2)cam.WorldToScreenPoint(layer.ShineAt + 0.01f * (cam.transform.position - layer.ShineAt).magnitude * layer.ShineIn) / scale - p;
                    way = way.sqrMagnitude > 1e-4f ? way.normalized : Vector2.down;
                    // free is what the key and the law's own card leave, on an upright screen the title too
                    float low = Director.PanelPlacement.LegendTop + 8, high = screen.y - 8, right = screen.x - 8;
                    if (over.width > 0 && ScreenLayout.IsPortrait) (low, high) = (Mathf.Max(low, over.yMax / scale + 4), screen.y - RootsLayer.TitleFoot);
                    else if (over.width > 0) right = Mathf.Min(right, over.xMin / scale - 8);
                    Vector2 half = 0.5f * begun.Size, at = p;
                    float off = 18 + Mathf.Abs(way.x) * half.x + Mathf.Abs(way.y) * half.y;
                    for (int side = 1; side >= -1; side -= 2)
                    {
                        at = p + side * off * way - half;
                        at.x = Mathf.Clamp(at.x, 8, right - begun.Size.x);
                        at.y = Mathf.Clamp(at.y, low, high - begun.Size.y);
                        if (!new Rect(at, begun.Size).Contains(p)) break;
                    }

                    // by its point, or not at all
                    on = high - low >= begun.Size.y && (Vector2.Max(at, Vector2.Min(p, at + begun.Size)) - p).sqrMagnitude < Near * Near;
                    Put(begun, at);
                }
            }

            if (!on) begun.Stands = false;
            Show(begun, on, 0.5f);
        }
    }
}
