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
        readonly TextMeshProUGUI cardName, begunText;
        readonly RawImage cardFormula;
        readonly TextMeshProUGUI[] figureName;
        readonly RawImage[] figureFormula;
        readonly List<Rect> taken = new List<Rect>(1024);
        readonly List<Vector2> points = new List<Vector2>(1024);
        readonly List<int> owners = new List<int>(1024);

        Vector3 lastEye, lastProbe;
        Quaternion lastLook;
        Vector2Int lastScreen;
        int lastNear = -2;
        float lastScale, settled, whole, close;
        bool laid, tallNow;
        RootPart carded;
        int cardedOther = -1;
        Law begunOf;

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

        static void Show(Word w, float alpha)
        {
            bool on = alpha > 0.01f && w.Stands;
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

        /// <summary>Nothing of the words stands or is going.</summary>
        public bool Still => whole <= 0 && close <= 0 && !card.Stands && !begun.Stands;

        public void Tick(RootsLayer layer, CameraRig rig, float dt)
        {
            Camera cam = rig.Cam;
            int look = layer.Looking;
            float scale = Mathf.Max(canvas.scaleFactor, 1e-3f);
            Vector2Int screen = new Vector2Int(cam.pixelWidth, cam.pixelHeight);
            // (a far corner of the fan tells whether the roots themselves are still on their way)
            Vector3 probe = layer.World(layer.Placed(new Vector3(-6, -5, 0)));
            bool moved = (cam.transform.position - lastEye).sqrMagnitude > 1e-6f || Quaternion.Angle(cam.transform.rotation, lastLook) > 0.05f ||
                         (probe - lastProbe).sqrMagnitude > 1e-4f || screen != lastScreen || look != lastNear || !Mathf.Approximately(scale, lastScale);
            if (moved)
            {
                lastProbe = probe;
                lastEye = cam.transform.position;
                lastLook = cam.transform.rotation;
                lastScreen = screen;
                lastNear = look;
                lastScale = scale;
                laid = false;
                settled = 0;
            }
            else settled += dt;

            float full = layer.Full;
            if (full > 0.01f && !laid && settled > 0.12f)
            {
                Lay(layer, cam, scale, look);
                laid = true;
            }

            // until they have their places for this picture, the words are away
            bool here = laid;
            whole = Mathf.MoveTowards(whole, look < 0 && here ? full : 0, dt * 3);
            close = Mathf.MoveTowards(close, look >= 0 && here ? full : 0, dt * 3);
            Show(bang, whole);
            Show(follow, whole);
            Show(could, whole);
            foreach (Word w in questions) Show(w, whole);
            for (int f = 0; f < figures.Length; f++) Show(figures[f], data.forms[f].question == look ? close : 0);

            Card(layer, cam, scale, full);
            Begun(layer, cam, scale);
        }

        // ------------------------------------------------------------------ where the words stand

        static Vector2 On(Camera cam, Vector3 world, float scale) => (Vector2)cam.WorldToScreenPoint(world) / scale;

        bool Free(Rect r, Vector2 screen)
        {
            if (r.xMin < 8 || r.xMax > screen.x - 8 || r.yMin < 8 || r.yMax > screen.y - 8) return false;
            foreach (Rect t in taken)
            {
                if (t.Overlaps(r)) return false;
            }

            return true;
        }

        /// <summary>The first free place among some: at each anchor on it, under it, over it, left and right of it.</summary>
        bool Find(Word w, Vector2 anchor, Vector2 screen, float away, int first)
        {
            Vector2 s = w.Size;
            for (int k = 0; k < 5; k++)
            {
                int way = (first + k) % 5;
                Vector2 at = way == 0 ? anchor - s * 0.5f
                    : way == 1 ? anchor + new Vector2(-s.x * 0.5f, -away - s.y)
                    : way == 2 ? anchor + new Vector2(-s.x * 0.5f, away)
                    : way == 3 ? anchor + new Vector2(-away - s.x, -s.y * 0.5f)
                    : anchor + new Vector2(away, -s.y * 0.5f);
                Rect r = new Rect(at - new Vector2(5, 3), s + new Vector2(10, 6));
                if (!Free(r, screen)) continue;
                taken.Add(r);
                Put(w, at);
                return true;
            }

            return false;
        }

        void Lay(RootsLayer layer, Camera cam, float scale, int look)
        {
            Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight) / scale;
            bool portrait = screen.y > screen.x;
            Shape(portrait);
            float unit = cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)) * layer.Scale / scale;
            taken.Clear();
            // the time bar and the view's title
            taken.Add(new Rect(0, 0, screen.x, portrait ? 130 : 88));
            taken.Add(portrait ? new Rect(0, screen.y - 150, screen.x, 150) : new Rect(0, screen.y - 110, 600, 110));
            // the buttons at the upper right
            if (!portrait) taken.Add(new Rect(screen.x - 250, screen.y - 66, 250, 66));

            // the limbs: no name stands on them
            for (int l = 0; look < 0 && l < layer.LimbCount; l++)
            {
                Vector3[] line = layer.Limb(l);
                for (int i = 0; i < line.Length - 1; i++)
                {
                    Vector2 a = On(cam, layer.World(layer.Placed(line[i])), scale), b = On(cam, layer.World(layer.Placed(line[i + 1])), scale);
                    float wide = layer.LimbThick(l, i / (float)(line.Length - 1)) * unit / Mathf.Max(0.1f, cam.WorldToScreenPoint(layer.World(layer.Placed(line[i]))).z);
                    int steps = 1 + (int)((b - a).magnitude / Mathf.Max(wide, 6));
                    for (int k = 0; k <= steps; k++) taken.Add(new Rect(Vector2.Lerp(a, b, k / (float)steps) - Vector2.one * wide, Vector2.one * wide * 2));
                }
            }

            for (int k = 0; look < 0 && k < 6; k++)
            {
                float h = 0.3f + 0.2f * k, r = 0.2f + h * 0.62f;
                Vector2 a = On(cam, layer.World(layer.Placed(new Vector3(-r, h, 0))), scale), b = On(cam, layer.World(layer.Placed(new Vector3(r, h, 0))), scale);
                taken.Add(new Rect(a.x, a.y - 12, b.x - a.x, 24));
            }

            for (int o = 0; look < 0 && o < data.others.Length; o++)
            {
                Vector3[] line = data.others[o].Points;
                for (int i = 0; i < line.Length; i += 2) taken.Add(new Rect(On(cam, layer.World(layer.Placed(line[i])), scale) - Vector2.one * 8, Vector2.one * 16));
            }

            // the figures themselves
            for (int f = 0; look < 0 && f < figures.Length; f++)
            {
                Rect box = layer.FigureBox(cam, f);
                taken.Add(new Rect(box.position / scale, box.size / scale));
            }

            if (look >= 0)
            {
                Near(layer, cam, scale, unit, look, screen);
                return;
            }

            foreach (Word w in questions) w.Stands = false;
            bang.Stands = follow.Stands = could.Stands = false;
            Vector2 middle = On(cam, layer.World(Vector3.zero), scale);
            Nearest(bang, middle, screen, 260);

            // what can follow: by the cone; the other universes: by the far ends of their lines
            Nearest(follow, On(cam, layer.World(layer.Placed(new Vector3(0.95f, 1.05f, 0))), scale), screen, 200);
            Vector3 end = Vector3.zero;
            foreach (RootsData.Other o in data.others)
            {
                if (o.Points.Length >= 4 && o.Points[o.Points.Length - 1].x > end.x) end = o.Points[o.Points.Length - 1];
            }

            if (end.x > 0) Nearest(could, On(cam, layer.World(layer.Placed(end)), scale), screen, 240);

            // each question in the free black nearest its own root (limbs and figures), and nearer to that than to any other's
            points.Clear();
            owners.Clear();
            for (int l = 0; l < layer.LimbCount; l++)
            {
                int q = layer.QuestionOf(l);
                if (q < 0) continue;
                Vector3[] line = layer.Limb(l);
                // (the upper ends of the main limbs run together: they say nothing about whose a place is)
                for (int i = line.Length / 3; i < line.Length; i++)
                {
                    points.Add(On(cam, layer.World(layer.Placed(line[i])), scale));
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

            for (int q = 0; q < questions.Length; q++)
            {
                Word w = questions[q];
                float best = float.MaxValue;
                Vector2 spot = default;
                Vector2 half = w.Size * 0.5f;
                for (float y = half.y + 10; y < screen.y - half.y - 10; y += 16)
                {
                    for (float x = half.x + 10; x < screen.x - half.x - 10; x += 16)
                    {
                        float own = Near(x, y, half, q, true, best * best);
                        if (own >= best * best) continue;
                        own = Mathf.Sqrt(own);
                        // a place as near to another's root says nothing: it costs
                        float cost = own + 3 * Mathf.Max(0, own + 18 - Mathf.Sqrt(Near(x, y, half, q, false, (own + 18) * (own + 18))));
                        Vector2 corner = new Vector2(x, y) - half;
                        if (cost >= best || !Free(new Rect(corner - new Vector2(10, 6), w.Size + new Vector2(20, 12)), screen)) continue;
                        best = cost;
                        spot = corner;
                    }
                }

                if (best < float.MaxValue)
                {
                    taken.Add(new Rect(spot - new Vector2(10, 6), w.Size + new Vector2(20, 12)));
                    Put(w, spot);
                }
            }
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

        /// <summary>The free place nearest a point, no further off than so much.</summary>
        void Nearest(Word w, Vector2 point, Vector2 screen, float most)
        {
            float best = most * most;
            Vector2 spot = default, half = w.Size * 0.5f;
            bool found = false;
            for (float y = point.y - most; y <= point.y + most; y += 8)
            {
                for (float x = point.x - most - half.x; x <= point.x + most + half.x; x += 8)
                {
                    float dx = Mathf.Max(Mathf.Abs(point.x - x) - half.x, 0), dy = Mathf.Max(Mathf.Abs(point.y - y) - half.y, 0);
                    float d = dx * dx + dy * dy;
                    Vector2 corner = new Vector2(x, y) - half;
                    if (d >= best || d < 144 || !Free(new Rect(corner - new Vector2(3, 1), w.Size + new Vector2(6, 2)), screen)) continue;
                    best = d;
                    spot = corner;
                    found = true;
                }
            }

            if (!found) return;
            taken.Add(new Rect(spot - new Vector2(5, 3), w.Size + new Vector2(10, 6)));
            Put(w, spot);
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
            if (two && text.Length > 13)
            {
                // the break nearest the middle
                int cut = -1;
                for (int i = text.IndexOf(' '); i >= 0; i = text.IndexOf(' ', i + 1))
                {
                    if (cut < 0 || Mathf.Abs(i - text.Length / 2) < Mathf.Abs(cut - text.Length / 2)) cut = i;
                }

                if (cut > 0) text = text.Substring(0, cut) + "\n" + text.Substring(cut + 1);
            }

            t.fontSize = size;
            t.text = text;
            w.Size = HudKit.Measure(t, text);
            w.At.sizeDelta = w.Size;
        }

        /// <summary>Under each figure of the near look its name and the formula of its kind, else beside it or over it: on no figure, no root
        /// of their own and no other word.</summary>
        void Near(RootsLayer layer, Camera cam, float scale, float unit, int look, Vector2 screen)
        {
            bool portrait = screen.y > screen.x;
            float letter = portrait ? 17 : 24;
            // every figure of this question is there before any word looks for its place
            for (int f = 0; f < figures.Length; f++)
            {
                if (data.forms[f].question != look) continue;
                Rect box = layer.FigureBox(cam, f, true);
                taken.Add(new Rect(box.position / scale, box.size / scale));
            }

            int solid = taken.Count;
            // the other figures and these roots too, while there is room beside them: they are dim
            for (int f = 0; f < figures.Length; f++)
            {
                if (data.forms[f].question == look) continue;
                Rect box = layer.FigureBox(cam, f);
                taken.Add(new Rect(box.position / scale, box.size / scale));
            }

            for (int l = 0; l < layer.LimbCount; l++)
            {
                if (layer.QuestionOf(l) != look) continue;
                Vector3[] line = layer.Limb(l);
                for (int i = 0; i < line.Length - 1; i++)
                {
                    Vector2 a = On(cam, layer.World(layer.Placed(line[i])), scale), b = On(cam, layer.World(layer.Placed(line[i + 1])), scale);
                    float wide = layer.LimbThick(l, i / (float)(line.Length - 1)) * unit / Mathf.Max(0.1f, cam.WorldToScreenPoint(layer.World(layer.Placed(line[i]))).z);
                    int steps = 1 + (int)((b - a).magnitude / Mathf.Max(wide, 8));
                    for (int k = 0; k <= steps; k++) taken.Add(new Rect(Vector2.Lerp(a, b, k / (float)steps) - Vector2.one * wide, Vector2.one * wide * 2));
                }
            }

            int limbs = taken.Count - solid;
            for (int f = 0; f < figures.Length; f++)
            {
                if (data.forms[f].question != look) continue;
                Word w = figures[f];
                figureName[f].fontSize = portrait ? 18 : 23;
                Vector2 name = HudKit.Measure(figureName[f], data.forms[f].name);
                Vector2 formula = Set(figureFormula[f], FormulaOf(f), letter, portrait ? screen.x - 40 : 480);
                Vector2 size = new Vector2(Mathf.Max(name.x, formula.x), name.y + 8 + formula.y);
                w.Size = size;
                w.At.sizeDelta = size;
                figureName[f].rectTransform.Place(new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, name);
                figureFormula[f].rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, formula);

                Rect box = layer.FigureBox(cam, f, true);
                box = new Rect(box.position / scale, box.size / scale);
                if (!Beside(w, box, screen))
                {
                    // no room clear of the roots: they are dim behind it
                    taken.RemoveRange(solid, limbs);
                    limbs = 0;
                    if (!Beside(w, box, screen))
                    {
                        Vector2 at = new Vector2(Mathf.Clamp(box.center.x - size.x * 0.5f, 10, screen.x - size.x - 10), Mathf.Clamp(box.yMin - size.y - 6, 8, screen.y - size.y - 8));
                        taken.Add(new Rect(at, size));
                        Put(w, at);
                    }
                }
            }
        }

        /// <summary>The free place by a figure that costs least: under it first, then beside it, then over it.</summary>
        bool Beside(Word w, Rect box, Vector2 screen)
        {
            Vector2 size = w.Size, spot = default;
            float best = float.MaxValue;
            for (int way = 0; way < 4; way++)
            {
                for (float off = 6; off < 130; off += 12)
                {
                    for (int k = -4; k <= 4; k++)
                    {
                        float along = k / 4f;
                        Vector2 at = way == 0 ? new Vector2(box.center.x - size.x * 0.5f + along * box.width * 0.6f, box.yMin - off - size.y)
                            : way == 1 ? new Vector2(box.xMin - off - size.x, box.center.y - size.y * 0.5f + along * box.height * 0.5f)
                            : way == 2 ? new Vector2(box.xMax + off, box.center.y - size.y * 0.5f + along * box.height * 0.5f)
                            : new Vector2(box.center.x - size.x * 0.5f + along * box.width * 0.6f, box.yMax + off);
                        float cost = off + Mathf.Abs(along) * 40 + (way == 0 ? 0 : way == 3 ? 90 : 45);
                        if (cost >= best || !Free(new Rect(at - new Vector2(10, 5), size + new Vector2(20, 10)), screen)) continue;
                        best = cost;
                        spot = at;
                    }
                }
            }

            if (best == float.MaxValue) return false;
            taken.Add(new Rect(spot - new Vector2(10, 5), size + new Vector2(20, 10)));
            Put(w, spot);
            return true;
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

        static float Common(Rect a, Rect b)
        {
            float x = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), y = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return x > 0 && y > 0 ? x * y : 0;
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
                Law law = over != null ? book.Of(over.Law) : book.Of("universe-models");
                if (law == null) return;
                string words = over != null ? law.name : data.others[Mathf.Clamp(other, 0, data.others.Length - 1)].name;
                LawFormula formula = over != null ? law.formula : book.Of("friedmann")?.formula;
                if (over == null) words = char.ToUpperInvariant(words[0]) + words.Substring(1);

                cardName.text = words;
                Vector2 name = HudKit.Measure(cardName, words);
                Vector2 sign = Set(cardFormula, formula, 24, 440);
                Vector2 size = new Vector2(Mathf.Max(name.x, sign.x) + 28, name.y + sign.y + (sign.y > 0 ? 32 : 22));
                card.Size = size;
                card.At.sizeDelta = size;
                cardName.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -10), name);
                cardFormula.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(14, 12), sign);
            }

            if (on)
            {
                Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight) / scale, p = layer.CardAt(cam) / scale;
                // beside the figure it speaks of, not over it, and on no word
                Rect figure = default;
                if (over != null && over.Figure >= 0)
                {
                    Rect box = layer.FigureBox(cam, over.Figure);
                    figure = new Rect(box.position / scale, box.size / scale);
                }

                Vector2 spot = default;
                float best = float.MaxValue;
                for (int way = 0; way < 20; way++)
                {
                    Vector2 at;
                    if (way < 16)
                    {
                        float off = 24 + 70 * (way / 4);
                        at = p + new Vector2(way % 2 == 0 ? off : -off - card.Size.x, way % 4 < 2 ? -card.Size.y - off * 0.6f : off * 0.6f);
                    }
                    else if (figure.width <= 0) break;
                    else
                    {
                        at = way == 16 ? new Vector2(figure.xMax + 8, p.y - card.Size.y * 0.5f)
                            : way == 17 ? new Vector2(figure.xMin - 8 - card.Size.x, p.y - card.Size.y * 0.5f)
                            : way == 18 ? new Vector2(p.x - card.Size.x * 0.5f, figure.yMax + 8)
                            : new Vector2(p.x - card.Size.x * 0.5f, figure.yMin - 8 - card.Size.y);
                    }

                    at.x = Mathf.Clamp(at.x, 8, Mathf.Max(8, screen.x - card.Size.x - 8));
                    at.y = Mathf.Clamp(at.y, 8, Mathf.Max(8, screen.y - card.Size.y - 8));
                    Rect r = new Rect(at, card.Size);
                    float cost = Covers(r) * 10 + Common(r, figure) + (r.center - p).magnitude;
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
                        begunText.text = law.name + "\n<size=85%><color=#B9C4DC>began to rule here</color></size>";
                        Vector2 size = HudKit.Measure(begunText, begunText.text);
                        begun.Size = size;
                        begun.At.sizeDelta = size;
                        begunText.rectTransform.Fill();
                    }

                    Vector2 screen = new Vector2(cam.pixelWidth, cam.pixelHeight) / scale, p = (Vector2)s / scale;
                    Vector2 at = p + new Vector2(-begun.Size.x * 0.5f, 26);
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
