using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The words of the roots, placed by their own hand so that none touches another: in "The rules" eight names at most (the Big Bang, the five
    /// questions, what can follow, the universes that could have been); in a near look each figure's name and the formula of its kind under it;
    /// a small card by the pointer, and where a shown law's light shines, a word that it began there.
    /// </summary>
    internal sealed class RootsWords
    {
        sealed class Word
        {
            public RectTransform At;
            public CanvasGroup Group;
            public Vector2 Size, Place;
            public bool Stands;
        }

        const int Questions = 5;

        readonly RootsData data;
        readonly LawBook book;
        readonly Canvas canvas;
        readonly Word bang, follow, could, card, begun;
        readonly Word[] questions, figures;
        readonly TextMeshProUGUI cardName, cardGrade, begunText;
        readonly RawImage cardFormula;
        readonly TextMeshProUGUI[] figureName;
        readonly RawImage[] figureFormula;
        readonly RootsRoom room = new RootsRoom();
        float[] hard;
        Vector2[] alone;
        int[] order;
        readonly List<Vector2> points = new List<Vector2>(1024);
        readonly List<int> owners = new List<int>(1024);

        Vector3 lastEye, lastProbe;
        Quaternion lastLook;
        Vector2Int lastScreen;
        int lastNear = -2;
        float lastScale, lastFree, settled, whole, close;
        bool laid, tallNow;
        int step;
        RootPart carded;
        int cardedOther = -1;
        Law begunOf;

        int hotShown = -1;

        static readonly Color Name = GraphStyle.Text, Quiet = new Color(0.66f, 0.70f, 0.78f), Sign = new Color(0.74f, 0.80f, 0.92f);

        public RootsWords(Transform parent, RootsData data, LawBook book)
        {
            this.data = data;
            this.book = book;
            canvas = UiFactory.CreateCanvas("RootWords", 30, parent);
            canvas.GetComponent<GraphicRaycaster>().enabled = false;
            Transform to = canvas.transform;

            bang = Line(to, "Bang", "Big Bang", 20, Name);
            follow = Line(to, "Follow", "What can follow", 17, Quiet);
            could = Line(to, "Could", "Universes that could have been", 17, Quiet);
            questions = new Word[data.questions.Length];
            (hard, alone, order) = (new float[questions.Length], new Vector2[questions.Length], new int[questions.Length]);
            for (int q = 0; q < questions.Length; q++) questions[q] = Line(to, "Question", data.questions[q].text, 22, Name);

            figures = new Word[data.forms.Length];
            figureName = new TextMeshProUGUI[data.forms.Length];
            figureFormula = new RawImage[data.forms.Length];
            for (int f = 0; f < figures.Length; f++)
            {
                figures[f] = Block(to, "Figure");
                figureName[f] = HudKit.Line(figures[f].At, "Name", data.forms[f].name, 23, Name, FontStyles.Normal, TextAlignmentOptions.Top);
                figureFormula[f] = Picture(figures[f].At);
            }

            card = Block(to, "Card");
            Image plate = UiFactory.Panel(card.At, "Plate", new Color(0.02f, 0.024f, 0.034f, 1f), false);
            plate.rectTransform.Fill();
            cardName = HudKit.Line(card.At, "Name", "", 19, Name);
            cardGrade = HudKit.Line(card.At, "Grade", "", 16, Quiet);
            cardFormula = Picture(card.At);

            begun = Block(to, "Begun");
            begunText = HudKit.Line(begun.At, "Text", "", 18, Name, FontStyles.Normal, TextAlignmentOptions.Top);

            LabelSystem.KeepClear(card.At);
            LabelSystem.KeepClear(begun.At);

            // nothing stands until it is put somewhere
            foreach (Transform child in to) child.gameObject.SetActive(false);
        }

        static Word Block(Transform parent, string name)
        {
            RectTransform rt = UiFactory.Rect(parent, name);
            rt.Place(Vector2.zero, Vector2.zero, Vector2.zero, Vector2.zero);
            Word w = new Word { At = rt, Group = rt.gameObject.AddComponent<CanvasGroup>() };
            w.Group.alpha = 0;
            return w;
        }

        static Word Line(Transform parent, string name, string text, float size, Color color)
        {
            Word w = Block(parent, name);
            TextMeshProUGUI t = HudKit.Line(w.At, "Text", text, size, color, FontStyles.Normal, TextAlignmentOptions.Center);
            t.rectTransform.Fill();
            w.Size = HudKit.Measure(t, text);
            w.At.sizeDelta = w.Size;
            return w;
        }

        static RawImage Picture(Transform parent)
        {
            RectTransform rt = UiFactory.Rect(parent, "Formula");
            RawImage img = rt.gameObject.AddComponent<RawImage>();
            img.raycastTarget = false;
            img.color = Sign;
            return img;
        }

        /// <summary>The formula into its picture, its letters so high, never wider than so much; returns its size.</summary>
        static Vector2 Set(RawImage img, LawFormula formula, float letter, float most)
        {
            Texture2D t = LawDesk.Picture(formula);
            img.enabled = t != null;
            if (t == null) return Vector2.zero;
            img.texture = t;
            img.uvRect = formula.Place;
            float k = Mathf.Min(letter / LawFormula.Letter, most / formula.w);
            Vector2 size = new Vector2(formula.w * k, formula.h * k);
            img.rectTransform.sizeDelta = size;
            return size;
        }

        LawFormula FormulaOf(int f)
        {
            foreach (LawForm form in book.forms)
            {
                if (form.id == data.forms[f].id) return form.formula;
            }

            return null;
        }

        /// <summary>The question whose name stands at a place of the screen, or -1.</summary>
        public int QuestionAt(Vector2 screen)
        {
            Vector2 p = screen / Mathf.Max(canvas.scaleFactor, 1e-3f);
            for (int q = 0; q < questions.Length; q++)
            {
                Word w = questions[q];
                if (w.Stands && whole > 0.5f && new Rect(w.Place - new Vector2(8, 6), w.Size + new Vector2(16, 12)).Contains(p)) return q;
            }

            return -1;
        }

        float under;

        /// <summary>The picture has been moved by hand. Upright a word then stands no farther than this from what it speaks of.</summary>
        bool byHand;

        const float ByItsLimb = 130;

        void Show(Word w, float alpha)
        {
            bool on = alpha > 0.01f && w.Stands && w.Place.y >= under;
            if (w.At.gameObject.activeSelf != on) w.At.gameObject.SetActive(on);
            if (on && w.Group.alpha != alpha) w.Group.alpha = alpha;
        }

        static void Put(Word w, Vector2 at)
        {
            w.Stands = true;
            if ((w.Place - at).sqrMagnitude < 0.25f) return;
            w.Place = at;
            w.At.anchoredPosition = at;
        }

        /// <summary>Canvas units to a pixel.</summary>
        public float Scale => Mathf.Max(canvas.scaleFactor, 1e-3f);

        /// <summary>The view changes: the words of the picture that was are gone at once.</summary>
        public void Hush()
        {
            whole = close = 0;
            laid = false;
            settled = 0;
            Show(bang, 0);
            Show(follow, 0);
            Show(could, 0);
            foreach (Word w in questions) Show(w, 0);
            foreach (Word w in figures) Show(w, 0);
        }

        /// <summary>A figure's name with the formula of its kind under it, for a near look on a screen of this shape and no wider than so much;
        /// returns its size. On a tall screen the two begin at one edge: they stand beside their figure.</summary>
        public Vector2 Block(int f, bool portrait, float most)
        {
            figureName[f].fontSize = portrait ? 20 : 23;
            // (a name wider than its room takes two lines, so that it never runs into the next one; with room again it is one line)
            Vector2 name = Say(figureName[f], data.forms[f].name);
            if (name.x > most) name = Say(figureName[f], Broken(data.forms[f].name));
            Vector2 formula = Set(figureFormula[f], FormulaOf(f), portrait ? 21 : 24, Mathf.Min(most, 500));
            Vector2 size = new Vector2(Mathf.Max(name.x, formula.x), name.y + 8 + formula.y);
            figures[f].Size = size;
            figures[f].At.sizeDelta = size;
            float edge = portrait ? 0 : 0.5f;
            figureName[f].alignment = portrait ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.Top;
            figureName[f].rectTransform.Place(new Vector2(edge, 1), new Vector2(edge, 1), Vector2.zero, name);
            figureFormula[f].rectTransform.Place(new Vector2(edge, 0), new Vector2(edge, 0), Vector2.zero, formula);
            return size;
        }

        /// <summary>Nothing of the words stands or is going.</summary>
        public bool Still => whole <= 0 && close <= 0 && !card.Stands && !begun.Stands;

        public void Tick(RootsLayer layer, CameraRig rig, float dt)
        {
            Camera cam = rig.Cam;
            int look = layer.Looking;
            float scale = Mathf.Max(canvas.scaleFactor, 1e-3f);
            Vector2Int screen = new Vector2Int(cam.pixelWidth, cam.pixelHeight);
            byHand = !rig.Flying && !RootsLayer.Same(rig.Pose, rig.Home);
            // (a far corner of the fan tells whether the roots themselves are still on their way)
            Vector3 probe = layer.World(layer.Placed(new Vector3(-6, -5, 0)));
            // (the names of a near look keep left of a law's card: when it comes or goes they are placed anew, also in a view moved by hand)
            float free = look >= 0 ? layer.FreeRight() : 0;
            bool moved = layer.Spreading || (cam.transform.position - lastEye).sqrMagnitude > 1e-6f || Quaternion.Angle(cam.transform.rotation, lastLook) > 0.05f ||
                         (probe - lastProbe).sqrMagnitude > 1e-4f || screen != lastScreen || look != lastNear || !Mathf.Approximately(scale, lastScale) || Mathf.Abs(free - lastFree) > 1;
            if (moved)
            {
                lastProbe = probe;
                lastEye = cam.transform.position;
                lastLook = cam.transform.rotation;
                lastScreen = screen;
                lastNear = look;
                lastScale = scale;
                lastFree = free;
                laid = false;
                step = 0;
                settled = 0;
            }
            else settled += dt;

            float full = layer.Full;
            // (a place for one question with every frame: none of them is held up)
            if (full > 0.01f && !laid && settled > 0.12f) laid = Lay(layer, cam, scale, look, step++);

            // until they have their places for this picture, the words are away
            bool here = laid;
            whole = Mathf.MoveTowards(whole, look < 0 && here ? full : 0, dt * 3);
            close = Mathf.MoveTowards(close, look >= 0 && here ? full : 0, dt * 3);
            // upright a law's card comes up from below: a word that would be cut by its edge is away
            under = ScreenLayout.IsPortrait && LawCard.Current != null && LawCard.Current.Open ? LawCard.Current.OnScreen.yMax / scale : 0;
            Show(bang, whole);
            Show(follow, whole);
            Show(could, whole);
            foreach (Word w in questions) Show(w, whole);
            if (layer.Hot != hotShown)
            {
                // the question whose root is under the pointer stands out with it
                hotShown = layer.Hot;
                for (int q = 0; q < questions.Length; q++)
                {
                    TextMeshProUGUI t = questions[q].At.GetComponentInChildren<TextMeshProUGUI>(true);
                    t.color = hotShown < 0 || hotShown == q || hotShown >= questions.Length ? (hotShown == q ? Color.white : Name) : Quiet;
                    t.fontStyle = hotShown == q ? FontStyles.Underline : FontStyles.Normal;
                }
            }

            for (int f = 0; f < figures.Length; f++) Show(figures[f], data.forms[f].question == look ? close : 0);

            Card(layer, cam, scale, full);
            Begun(layer, cam, scale);
        }

        // ------------------------------------------------------------------ where the words stand

        static Vector2 On(Camera cam, Vector3 world, float scale) => (Vector2)cam.WorldToScreenPoint(world) / scale;

        /// <summary>Gives the words their places. The whole fan takes several steps, one with every frame: first what is taken and the three words at the
        /// Big Bang, then the questions. True with the last of them.</summary>
        bool Lay(RootsLayer layer, Camera cam, float scale, int look, int step)
        {
            Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight) / scale;
            bool portrait = ScreenLayout.IsPortrait;
            if (step == 0) Shape(portrait);
            if (look >= 0)
            {
                Near(layer, cam, scale, look, screen);
                return true;
            }

            if (step > 0) return Ask(layer, cam, scale, step - 1, screen);

            float unit = cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * layer.Scale / scale;
            room.Clear(screen);
            // the time bar with the key over it at the left, and the view's title
            room.Take(new Rect(0, 0, screen.x, portrait ? 188 : 88));
            if (!portrait) room.Take(new Rect(0, 0, 400, 138));
            room.Take(portrait ? new Rect(0, screen.y - 150, screen.x, 150) : new Rect(0, screen.y - 110, 600, 110));
            // the buttons at the upper right
            if (!portrait) room.Take(new Rect(screen.x - 250, screen.y - 66, 250, 66));
            // the card of the tour's stop: the fan stands beside it, on a tall screen above it (RootsLayer.BesideTheTour), and no name stands
            // under it
            if (Director.DirectorMode.Current != null && Director.DirectorMode.Current.TryGetCardRect(out Rect told)) room.Take(told);

            // the limbs: no name stands on them
            for (int l = 0; l < layer.LimbCount; l++)
            {
                for (int i = 0; i < layer.Points(l) - 1; i++)
                {
                    Vector3 from = layer.World(layer.LimbPoint(l, i));
                    Vector2 a = On(cam, from, scale), b = On(cam, layer.World(layer.LimbPoint(l, i + 1)), scale);
                    float wide = layer.LimbThick(l, i / (float)(layer.Points(l) - 1)) * unit / Mathf.Max(0.1f, cam.WorldToScreenPoint(from).z);
                    int steps = 1 + (int)((b - a).magnitude / Mathf.Max(wide, 6));
                    for (int k = 0; k <= steps; k++) room.Take(new Rect(Vector2.Lerp(a, b, k / (float)steps) - Vector2.one * wide, Vector2.one * wide * 2));
                }
            }

            // our own line: the lit path out of the Big Bang
            for (int i = 0; i <= 40; i++) room.Take(new Rect(On(cam, layer.OurLine(i / 40f), scale) - new Vector2(16, 12), new Vector2(32, 24)));

            for (int k = 0; k < 6; k++)
            {
                float h = 0.5f + 0.2f * k, r = 0.2f + h * 0.62f;
                Vector2 a = On(cam, layer.World(layer.Placed(new Vector3(-r, h, 0))), scale), b = On(cam, layer.World(layer.Placed(new Vector3(r, h, 0))), scale);
                room.Take(new Rect(a.x, a.y - 12, b.x - a.x, 24));
            }

            for (int o = 0; o < data.others.Length; o++)
            {
                Vector3[] line = data.others[o].Points;
                for (int i = 0; i < line.Length; i += 2) room.Take(new Rect(On(cam, layer.World(layer.Placed(line[i])), scale) - Vector2.one * 8, Vector2.one * 16));
            }

            // the figures themselves
            for (int f = 0; f < figures.Length; f++)
            {
                Rect box = layer.FigureBox(cam, f);
                room.Take(new Rect(box.position / scale, box.size / scale));
            }

            foreach (Word w in questions) w.Stands = false;
            bang.Stands = follow.Stands = could.Stands = false;
            Vector2 middle = On(cam, layer.World(Vector3.zero), scale);
            // (the stone itself is taken: its name stands beside it and is not lost under it)
            float stone = RootsBuild.Stone * unit / Mathf.Max(0.1f, cam.WorldToScreenPoint(layer.World(Vector3.zero)).z);
            room.Take(new Rect(middle - new Vector2(stone * 0.8f, stone * 1.15f), new Vector2(stone * 1.6f, stone * 2.3f)));
            // and the end of the red line that comes out of it on the left
            room.Take(new Rect(middle.x - 2.6f * stone, middle.y - 5, 2.6f * stone, 10));
            // (a word speaks of a point: moved nearer by hand, where the point has left the picture the word is away)
            var picture = new Rect(Vector2.zero, screen);
            if (picture.Contains(middle)) Seek(bang, middle, 12, Mathf.Min(260, Farthest(screen)), screen);

            // what can follow: by the cone; the other universes: by the far ends of their lines
            Vector2 ahead = On(cam, layer.World(layer.Placed(new Vector3(0.95f, 1.05f, 0))), scale);
            if (picture.Contains(ahead)) Seek(follow, ahead, 12, Mathf.Min(200, Farthest(screen)), screen);
            Vector3 end = Vector3.zero;
            foreach (RootsData.Other o in data.others)
            {
                if (o.Points.Length >= 4 && o.Points[o.Points.Length - 1].x > end.x) end = o.Points[o.Points.Length - 1];
            }

            Vector2 far = end.x > 0 ? On(cam, layer.World(layer.Placed(end)), scale) : new Vector2(-1, -1);
            if (picture.Contains(far)) Seek(could, far, 12, Mathf.Min(320, Farthest(screen)), screen);

            // whose root lies where: for the questions, which get their places next
            points.Clear();
            owners.Clear();
            for (int l = 0; l < layer.LimbCount; l++)
            {
                int q = layer.QuestionOf(l);
                if (q < 0) continue;
                // (the upper ends of the main limbs run together: they say nothing about whose a place is)
                for (int i = layer.Points(l) / 3; i < layer.Points(l); i++)
                {
                    points.Add(On(cam, layer.World(layer.LimbPoint(l, i)), scale));
                    owners.Add(q);
                }
            }

            for (int f = 0; f < figures.Length; f++)
            {
                Vector3 world = layer.World(layer.FigureAt(f));
                float r = layer.FigureHalf(f) * unit / Mathf.Max(0.1f, cam.WorldToScreenPoint(world).z);
                Vector2 c = On(cam, world, scale);
                for (int k = 0; k < 8; k++)
                {
                    points.Add(c + new Vector2(Mathf.Cos(k * Mathf.PI / 4), Mathf.Sin(k * Mathf.PI / 4)) * r);
                    owners.Add(data.forms[f].question);
                }
            }

            return questions.Length == 0;
        }

        /// <summary>
        /// A question stands beside its own main limb where that divides; farther from it only where there is no room, and never nearer another's root than
        /// its own. First each looks for itself; where two of them want the same room, the one that finds it hardest goes first and the others give way.
        /// </summary>
        bool Ask(RootsLayer layer, Camera cam, float scale, int step, Vector2 screen)
        {
            int all = questions.Length, q = step < all ? step : order[step - all];
            if (step >= all)
            {
                if (hard[q] < float.MaxValue && Look(questions[q], Fork(layer, cam, scale, q), 0, Farthest(screen), q, screen, out Vector2 spot) < float.MaxValue) Set(questions[q], spot, Aside);
                return step == 2 * all - 1;
            }

            // a root that has left the picture has no name in it
            bool seen = false;
            for (int i = 0; i < points.Count && !seen; i++) seen = owners[i] == q && new Rect(Vector2.zero, screen).Contains(points[i]);
            hard[q] = seen ? Look(questions[q], Fork(layer, cam, scale, q), 0, Farthest(screen), q, screen, out alone[q]) : float.MaxValue;
            if (step < all - 1) return false;
            bool clash = false;
            for (int a = 0; a < all; a++)
            {
                order[a] = a;
                for (int o = 0; o < a; o++) clash |= hard[a] < float.MaxValue && hard[o] < float.MaxValue && Wide(a).Overlaps(Wide(o));
            }

            if (clash)
            {
                System.Array.Sort(order, (a, o) => hard[o].CompareTo(hard[a]));
                return false;
            }

            for (int a = 0; a < all; a++)
            {
                if (hard[a] < float.MaxValue) Set(questions[a], alone[a], Aside);
            }

            return true;
        }

        float Farthest(Vector2 screen) => byHand && ScreenLayout.IsPortrait ? ByItsLimb : screen.magnitude;

        /// <summary>The air a question keeps on each side.</summary>
        static readonly Vector2 Aside = new Vector2(8, 4);

        Rect Wide(int q) => new Rect(alone[q] - Aside, questions[q].Size + 2 * Aside);

        static Vector2 Fork(RootsLayer layer, Camera cam, float scale, int q) => On(cam, layer.World(layer.Fork(q)), scale);

        /// <summary>Puts a word on the free place nearest a point of the screen, no nearer and no farther from it than so much.</summary>
        void Seek(Word w, Vector2 point, float least, float most, Vector2 screen)
        {
            if (Look(w, point, least, most, -1, screen, out Vector2 spot) < float.MaxValue) Set(w, spot, new Vector2(5, 3));
        }

        void Set(Word w, Vector2 spot, Vector2 air)
        {
            room.Take(new Rect(spot - air, w.Size + 2 * air));
            Put(w, spot);
        }

        /// <summary>
        /// The best free place by a point of the screen, and what it costs: the nearest one, or for a question (<paramref name="q"/>) one that also stands
        /// by its own root and not by another's. What lies near is tried first, and the search ends where nothing farther off could be better.
        /// </summary>
        float Look(Word w, Vector2 point, float least, float most, int q, Vector2 screen, out Vector2 spot)
        {
            const float Grid = 8;
            Vector2 half = w.Size * 0.5f, low = half + Vector2.one * 10, pad = q >= 0 ? Aside : new Vector2(3, 1);
            float best = float.MaxValue;
            spot = default;
            for (float from = least, to = 96; from < most && from < best; from = to, to *= 2)
            {
                float far = Mathf.Min(to, most);
                Vector2 a = (point - half - Vector2.one * far - low) / Grid, b = (point + half + Vector2.one * far - low) / Grid;
                int right = Mathf.FloorToInt(Mathf.Min(b.x, (screen.x - 2 * low.x) / Grid)), up = Mathf.FloorToInt(Mathf.Min(b.y, (screen.y - 2 * low.y) / Grid));
                for (int j = Mathf.Max(0, Mathf.CeilToInt(a.y)); j <= up; j++)
                {
                    for (int i = Mathf.Max(0, Mathf.CeilToInt(a.x)); i <= right; i++)
                    {
                        float x = low.x + i * Grid, y = low.y + j * Grid;
                        float dx = Mathf.Max(Mathf.Abs(point.x - x) - half.x, 0), dy = Mathf.Max(Mathf.Abs(point.y - y) - half.y, 0);
                        float cost = Mathf.Sqrt(dx * dx + dy * dy);
                        if (cost < from || cost >= far || cost >= best) continue;
                        Vector2 corner = new Vector2(x, y) - half;
                        if (!room.Free(new Rect(corner - pad, w.Size + 2 * pad))) continue;
                        if (q >= 0)
                        {
                            float own = Mathf.Sqrt(Near(x, y, half, q, true, 250000));
                            cost += 0.5f * own;
                            if (cost >= best) continue;
                            // a place as near to another's root says nothing: it costs
                            cost += 3 * Mathf.Max(0, own + 16 - Mathf.Sqrt(Near(x, y, half, q, false, (own + 16) * (own + 16))));
                            if (cost >= best) continue;
                        }

                        best = cost;
                        spot = corner;
                    }
                }
            }

            return best;
        }

        /// <summary>The square of how far a word's box stands from the nearest of one question's places (or of all the others'),
        /// at most so much.</summary>
        float Near(float x, float y, Vector2 half, int q, bool own, float most)
        {
            for (int i = 0; i < points.Count; i++)
            {
                if (owners[i] == q != own) continue;
                float dx = Mathf.Abs(points[i].x - x) - half.x, dy = Mathf.Abs(points[i].y - y) - half.y;
                dx = dx > 0 ? dx : 0;
                dy = dy > 0 ? dy : 0;
                float d = dx * dx + dy * dy;
                if (d < most) most = d;
            }

            return most;
        }

        /// <summary>On a tall screen the longer names take two lines and are a little smaller.</summary>
        void Shape(bool tall)
        {
            if (tallNow == tall) return;
            tallNow = tall;
            for (int q = 0; q < questions.Length; q++) Shape(questions[q], data.questions[q].text, tall ? 17 : 22, tall);
            Shape(could, "Universes that could have been", tall ? 14 : 17, tall);
            Shape(follow, "What can follow", tall ? 14 : 17, false);
            Shape(bang, "Big Bang", tall ? 16 : 20, false);
        }

        static void Shape(Word w, string text, float size, bool two)
        {
            TextMeshProUGUI t = w.At.GetComponentInChildren<TextMeshProUGUI>(true);
            t.fontSize = size;
            w.Size = Say(t, two && text.Length > 13 ? Broken(text) : text);
            w.At.sizeDelta = w.Size;
        }

        static Vector2 Say(TextMeshProUGUI t, string text)
        {
            t.text = text;
            return HudKit.Measure(t, text);
        }

        /// <summary>The words on two lines, broken at the space nearest the middle.</summary>
        static string Broken(string text)
        {
            int cut = -1;
            for (int i = text.IndexOf(' '); i >= 0; i = text.IndexOf(' ', i + 1))
            {
                if (cut < 0 || Mathf.Abs(i - text.Length / 2) < Mathf.Abs(cut - text.Length / 2)) cut = i;
            }

            return cut > 0 ? text.Substring(0, cut) + "\n" + text.Substring(cut + 1) : text;
        }

        /// <summary>Under each figure of the near look its name and the formula of its kind: the figures have been set so far apart that each
        /// block has its own room (RootsLayer.NearPose).</summary>
        void Near(RootsLayer layer, Camera cam, float scale, int look, Vector2 screen)
        {
            bool portrait = ScreenLayout.IsPortrait;
            float cell = screen.x / (portrait ? 1 : 4), free = layer.FreeRight();
            for (int f = 0; f < figures.Length; f++)
            {
                Word w = figures[f];
                if (data.forms[f].question != look) continue;
                if (w.Size.x > screen.x - 20) Block(f, portrait, cell - 20);
                Vector2 under = On(cam, layer.World(layer.WordsAt(f)), scale);
                Vector2 at = new Vector2(Mathf.Clamp(under.x - w.Size.x * 0.5f, 8, Mathf.Max(8, free - w.Size.x - 8)), under.y - w.Size.y);
                // zoomed in by hand a figure may leave the picture, or its words come to lie on the bar of time or the key at the lower left:
                // then they are away, not held at an edge where nobody can read them
                // (the same room as the whole fan leaves them; a near look is laid out above it, so only a hand brings a name down there)
                float low = portrait ? 188 : at.x < 400 ? 138 : 88;
                if (under.x < 0 || under.x > screen.x || under.y > screen.y || at.y < low) w.Stands = false;
                else Put(w, at);
            }
        }

        // ------------------------------------------------------------------ the pointer's card, and where a law began

        /// <summary>How much of the words that stand a block would cover.</summary>
        float Covers(Rect r)
        {
            float sum = 0;
            foreach (Word w in figures) sum += Over(r, w);
            foreach (Word w in questions) sum += Over(r, w);
            return sum + Over(r, bang) + Over(r, follow) + Over(r, could);
        }

        static float Over(Rect r, Word w)
        {
            if (!w.Stands || !w.At.gameObject.activeSelf) return 0;
            float x = Mathf.Min(r.xMax, w.Place.x + w.Size.x) - Mathf.Max(r.xMin, w.Place.x), y = Mathf.Min(r.yMax, w.Place.y + w.Size.y) - Mathf.Max(r.yMin, w.Place.y);
            return x > 0 && y > 0 ? x * y : 0;
        }

        void Card(RootsLayer layer, Camera cam, float scale, float full)
        {
            RootPart over = layer.Over;
            int other = layer.OverOther;
            bool on = full > 0.5f && (over != null || other >= 0);
            if (on && (over != carded || other != cardedOther || !card.Stands))
            {
                carded = over;
                cardedOther = other;
                bool ours = over == null && other == layer.Ours;
                Law law = over != null ? book.Of(over.Law) : book.Of(ours ? "friedmann" : "universe-models");
                if (law == null) return;
                string words = over != null ? law.name : ours ? "Our own universe" : data.others[Mathf.Clamp(other, 0, data.others.Length - 1)].name;
                LawFormula formula = over != null ? law.formula : book.Of("friedmann")?.formula;
                if (over == null) words = char.ToUpperInvariant(words[0]) + words.Substring(1);
                // how surely it holds, in a word, where that is not sure
                string grade = over != null && law.Grade != LawGrade.Law && law.Grade != LawGrade.Rule ? law.GradeWords : "";

                cardName.text = words;
                cardGrade.text = grade;
                Vector2 name = HudKit.Measure(cardName, words);
                Vector2 kind = grade.Length > 0 ? HudKit.Measure(cardGrade, grade) : Vector2.zero;
                Vector2 sign = Set(cardFormula, formula, 24, 440);
                Vector2 size = new Vector2(Mathf.Max(name.x, Mathf.Max(kind.x, sign.x)) + 28, name.y + kind.y + sign.y + (sign.y > 0 ? 32 : 22));
                card.Size = size;
                card.At.sizeDelta = size;
                cardName.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -10), name);
                cardGrade.gameObject.SetActive(grade.Length > 0);
                cardGrade.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -10 - name.y), kind);
                cardFormula.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(14, 12), sign);
            }

            if (on)
            {
                Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight) / scale, p = layer.CardAt(cam) / scale;
                Vector2 spot = default;
                float best = float.MaxValue;
                // right beside the piece it speaks of; farther only where that would lie on a word
                for (int way = 0; way < 24; way++)
                {
                    float off = 20 + 46 * (way / 8);
                    int side = way % 8;
                    Vector2 at = side < 4
                        ? p + new Vector2(side % 2 == 0 ? off : -off - card.Size.x, side < 2 ? -card.Size.y - off * 0.3f : off * 0.3f)
                        : side < 6 ? p + new Vector2(side == 4 ? off : -off - card.Size.x, -card.Size.y * 0.5f)
                        : p + new Vector2(-card.Size.x * 0.5f, side == 6 ? off : -off - card.Size.y);
                    at.x = Mathf.Clamp(at.x, 8, Mathf.Max(8, screen.x - card.Size.x - 8));
                    at.y = Mathf.Clamp(at.y, 8, Mathf.Max(8, screen.y - card.Size.y - 8));
                    Rect r = new Rect(at, card.Size);
                    float cost = Covers(r) * 10 + (r.center - p).magnitude + (r.Contains(p) ? 5000 : 0);
                    if (over == null)
                    {
                        // a universe: the card lies neither on the Big Bang nor on any of the five lines
                        if (r.Overlaps(new Rect(On(cam, layer.World(Vector3.zero), scale) - new Vector2(80, 90), new Vector2(160, 240)))) cost += 3000;
                        foreach (RootsData.Other o in data.others)
                        {
                            for (int i = 0; i < o.Points.Length; i += 2)
                            {
                                if (r.Contains(On(cam, layer.World(layer.Placed(o.Points[i])), scale))) cost += 400;
                            }
                        }
                    }

                    if (cost >= best) continue;
                    best = cost;
                    spot = at;
                }

                Put(card, spot);
            }
            else card.Stands = false;

            Show(card, on ? 1 : 0);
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
                        begunText.text = law.name + "\n<size=85%><color=#B9C4DC>" + what + "</color></size>";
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
            Show(begun, on ? 1 : 0);
        }
    }
}
