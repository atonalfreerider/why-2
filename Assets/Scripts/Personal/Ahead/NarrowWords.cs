using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// The words of "Narrow places": the name of each place within reach outside, before its blades, with the word of how long it stays narrow;
    /// one small "held by others" behind; on a thick root whom it leads to; by the pointer what it is over; and the card. Names are placed where
    /// they cover neither one another nor a blade, for the throats at their narrowest and widest, so that they stand still while the years go by.
    /// </summary>
    sealed class NarrowWords
    {
        /// <summary>The blue of a light plate, also what lights the shards of the mind.</summary>
        public static readonly Color Pale = new Color(0.42f, 0.70f, 1f);

        sealed class Name
        {
            public RectTransform Rect;
            public TextMeshProUGUI Text, Word;
            public CanvasGroup Group;
            public Rect At;
            public bool On;
            /// <summary>The hairline to the thing named, where the name has no room beside it: to a gate, or to a root.</summary>
            public RectTransform Lead;
        }

        static float NameSize => 17 + LifeBits.Extra;
        static float WordSize => 14 + LifeBits.Extra;

        readonly NarrowShape shape;
        readonly AheadBook.Place[] places;
        readonly Vector3 neck;
        readonly Canvas canvas;
        readonly CanvasGroup seen;
        readonly RectTransform page;
        readonly Name[] names, who;
        readonly TextMeshProUGUI held;
        /// <summary>Upright the names stand in a list under the ring: a number at each gate and before its name ties the two, and the list lies on dark.</summary>
        readonly TextMeshProUGUI[] gates;
        readonly Image[] discs;
        readonly Image ground;
        readonly Name tip;
        readonly Image tipShade;
        readonly NarrowCard card;

        // on the screen, canvas units: where the things of each place are, for the pointer, and what no name may cover
        readonly Vector2[,] jet, root, vane;
        readonly Vector2[] throat;
        readonly List<Vector2> walls = new List<Vector2>(9000);
        readonly List<Rect> wallBoxes = new List<Rect>(64), taken = new List<Rect>(24);
        Rect headBox;

        int version = -1, told = -1, tipFor = -1, frameLaid = -1;
        Vector2 size;
        float still;
        readonly Vector2[] offset = new Vector2[32];
        bool shown;
        float toldAt = -1;

        public NarrowWords(Transform parent, NarrowShape shape, AheadBook.Place[] places, int start, Action<int> pick, Vector3 neck)
        {
            this.shape = shape;
            this.places = places;
            this.neck = neck;
            canvas = UiFactory.CreateCanvas("NarrowWords", 44, parent);
            seen = canvas.gameObject.AddComponent<CanvasGroup>();
            page = UiFactory.Rect(canvas.transform, "Page").Fill();
            int n = shape.Count;
            names = new Name[n];
            who = new Name[n];
            jet = new Vector2[n, 12];
            root = new Vector2[n, 12];
            vane = new Vector2[n, 2];
            throat = new Vector2[n];
            gates = new TextMeshProUGUI[n];
            discs = new Image[n];
            ground = FrontierUi.Patch(page);
            ground.gameObject.SetActive(false);
            for (int i = 0; i < n; i++)
            {
                if (!shape.Reach[i]) continue;
                names[i] = Make("Name " + i, NameSize, FrontierUi.Bright);
                names[i].Text.text = places[i].name;
                names[i].Word.text = places[i].word;
                Lead(names[i]);
                discs[i] = FrontierUi.Patch(page);
                gates[i] = FrontierUi.Bare(HudKit.Line(page, "Gate " + i, "", NameSize, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Center));
                discs[i].gameObject.SetActive(false);
                gates[i].gameObject.SetActive(false);
                if (places[i].tie < 0.6f || string.IsNullOrEmpty(places[i].who)) continue;
                who[i] = Make("Who " + i, WordSize, Color.Lerp(Pale, Color.white, 0.35f));
                who[i].Text.text = places[i].who;
                who[i].Word.text = "";
                Lead(who[i]);
            }

            held = FrontierUi.Bare(HudKit.Line(page, "Held", "held by others", WordSize, Color.Lerp(FrontierUi.Quiet, new Color(0.45f, 0.58f, 0.8f), 0.5f),
                FontStyles.Normal, TextAlignmentOptions.Center));
            tip = Make("Pointer", 16 + LifeBits.Extra, FrontierUi.Bright);
            tipShade = FrontierUi.Patch(tip.Rect);
            tipShade.transform.SetAsFirstSibling();
            tip.Rect.gameObject.SetActive(false);
            card = new NarrowCard((RectTransform)canvas.transform, () => pick(-1), () => version = -1);
            Shown = false;
        }

        static void Lead(Name n)
        {
            n.Lead = UiFactory.Rect(n.Rect, "Lead");
            Image line = n.Lead.gameObject.AddComponent<Image>();
            line.color = new Color(Pale.r, Pale.g, Pale.b, 0.6f);
            line.raycastTarget = false;
        }

        Name Make(string id, float size_, Color color)
        {
            Name n = new Name { Rect = UiFactory.Rect(page, id) };
            n.Group = n.Rect.gameObject.AddComponent<CanvasGroup>();
            n.Group.blocksRaycasts = false;
            n.Text = FrontierUi.Bare(HudKit.Line(n.Rect, "Text", "", size_, color));
            n.Word = FrontierUi.Bare(HudKit.Line(n.Rect, "Word", "", WordSize, FrontierUi.Quiet));
            return n;
        }

        public bool Shown
        {
            set
            {
                shown = value;
                // the words show with their first places, never a frame before
                canvas.enabled = false;
                version = -1;
                seen.alpha = 0;
                if (!value) card.Drop();
            }
        }

        /// <summary>Their picture is taken away.</summary>
        public void Drop() => UnityEngine.Object.Destroy(canvas.gameObject);

        /// <summary>How much of the words is seen, 0 to 1.</summary>
        public float Seen => seen.alpha;

        /// <summary>They have their places for the camera as it rests.</summary>
        public bool Settled => still >= 0.12f;

        public void See(float dt, bool on)
        {
            float to = Mathf.MoveTowards(seen.alpha, on ? 1 : 0, dt * (on ? 4 : 8));
            if (to != seen.alpha) seen.alpha = to;
        }

        /// <summary>Its picture was left: words and card fade where they stand.</summary>
        public void Linger(float dt)
        {
            card.Tick(dt, size);
            See(dt, false);
        }

        public void Show(int place)
        {
            if (place < 0) card.Close();
            else card.Open(places[place], shape.Reach[place]);
            version = -1;
        }

        public void Unfold(bool on) => card.Unfold(on);

        /// <summary>The place whose name, throat, jet, root or blades lie under this point of the screen, or -1.</summary>
        public int Under(Camera cam, Vector2 screen)
        {
            if (!shown) return -1;
            float scale = Mathf.Max(canvas.scaleFactor, 1e-4f);
            Vector2 p = screen / scale;
            for (int i = 0; i < shape.Count; i++)
            {
                if (names[i] != null && names[i].On && names[i].At.Contains(p)) return i;
                if (who[i] != null && who[i].On && who[i].At.Contains(p)) return i;
            }

            int best = -1;
            float most = 30;
            for (int i = 0; i < shape.Count; i++)
            {
                // the throat and the blades take a broad finger, the thin things a fine one
                float d = (p - throat[i]).magnitude - 16;
                d = Mathf.Min(d, (p - vane[i, 0]).magnitude - 8);
                d = Mathf.Min(d, (p - vane[i, 1]).magnitude - 8);
                // not where all streams and roots come together at the head
                for (int k = 1; k < 8; k++) d = Mathf.Min(d, Segment(p, jet[i, k - 1], jet[i, k]) + 12);
                for (int k = 3; shape.Reach[i] && k < 12; k++) d = Mathf.Min(d, Segment(p, root[i, k - 1], root[i, k]) + 12);

                if (d >= most) continue;
                most = d;
                best = i;
            }

            // nothing fine near by: the face of a blade, four boxes of twelve triangles to a place
            for (int b = 0; best < 0 && b < wallBoxes.Count; b++)
            {
                if (!wallBoxes[b].Contains(p)) continue;
                for (int k = b * 36; k < b * 36 + 36; k += 3)
                {
                    if (Meets(new Rect(p.x, p.y, 0, 0), walls[k], walls[k + 1], walls[k + 2])) best = b / 4;
                }
            }

            return best;
        }

        static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(ab.sqrMagnitude, 1e-4f));
            return (p - a - ab * t).magnitude;
        }

        public void Tick(float dt, CameraRig rig, float at, float[] open, int picked, int hovered)
        {
            if (!shown) return;
            float scale = Mathf.Max(canvas.scaleFactor, 1e-4f);
            Vector2 now = new Vector2(Screen.width, Screen.height) / scale;
            card.Tick(dt, now);
            if (frameLaid != LifeFrame.Laid)
            {
                frameLaid = LifeFrame.Laid;
                version = -1;
            }

            // while the camera moves every word goes along with its thing; when it rests each finds its place anew
            if (rig.Version != version || now != size)
            {
                bool anew = version < 0 || now != size;
                version = rig.Version;
                size = now;
                still = anew ? 1 : 0;
                if (anew) Lay(rig.Cam, scale);
                else Follow(rig.Cam, scale);
                canvas.enabled = true;
                toldAt = -1;
            }
            else if (still < 0.12f)
            {
                still += dt;
                if (still >= 0.12f) Lay(rig.Cam, scale);
            }

            if (at != toldAt || picked != told)
            {
                toldAt = at;
                told = picked;
                Hang(rig.Cam, scale, open);
            }

            for (int i = 0; i < shape.Count; i++)
            {
                Fade(names[i], dt, picked < 0 || picked == i ? 1 : 0.33f);
                Fade(who[i], dt, picked < 0 ? 0.92f : picked == i ? 1 : 0.25f);
                if (who[i] != null)
                {
                    Color w = hovered == i || picked == i ? Color.white : Color.Lerp(Pale, Color.white, 0.35f);
                    if (who[i].Text.color != w) who[i].Text.color = w;
                }

                if (names[i] == null) continue;
                Color c = hovered == i || picked == i ? Color.white : new Color(0.93f, 0.94f, 0.97f);
                if (names[i].Text.color != c) names[i].Text.color = c;
            }

            float quiet = picked < 0 ? 1 : 0.33f;
            if (held.alpha != quiet) held.alpha = Mathf.MoveTowards(held.alpha, quiet, dt * 3);
            Point(picked, hovered, scale);
        }

        static void Fade(Name n, float dt, float to)
        {
            if (n == null || n.Group.alpha == to) return;
            n.Group.alpha = Mathf.MoveTowards(n.Group.alpha, to, dt * 3);
        }

        /// <summary>By the pointer: whom a root leads to and how, or the name of a place that others hold.</summary>
        void Point(int picked, int hovered, float scale)
        {
            int of = hovered >= 0 && hovered != picked ? hovered : -1;
            if (of != tipFor)
            {
                tipFor = of;
                tip.Rect.gameObject.SetActive(of >= 0);
                if (of >= 0)
                {
                    AheadBook.Place p = places[of];
                    // where the name of those a root leads to already stands, only how one is tied to them is added
                    bool stands = who[of] != null && who[of].On && !string.IsNullOrEmpty(p.how);
                    tip.Text.text = stands ? p.how : shape.Reach[of] ? (string.IsNullOrEmpty(p.who) ? p.name : p.who) : p.name;
                    tip.Word.text = stands ? "" : shape.Reach[of] ? p.how : p.how + "\n" + p.word;
                    Measure(tip, 0);
                    tipShade.rectTransform.Fill(-18, -12, -18, -12);
                }
            }

            if (of < 0) return;
            Vector2 at = PointerInput.Position / scale + new Vector2(18, -18 - tip.At.height);
            at.x = Mathf.Clamp(at.x, 12, size.x - tip.At.width - 12);
            // never over a name that stands: below it then
            for (int k = 0; k < 2; k++)
            {
                for (int i = 0; i < shape.Count; i++)
                {
                    Covered(names[i], ref at);
                    Covered(who[i], ref at);
                }
            }

            if (at.y < 12) at.y = PointerInput.Position.y / scale + 18;
            // nor over the head: beside it, on the pointer's side
            if (headBox.Overlaps(new Rect(at.x, at.y, tip.At.width, tip.At.height)))
                at.x = PointerInput.Position.x / scale < headBox.center.x ? headBox.xMin - tip.At.width - 24 : headBox.xMax + 24;
            Put(tip, at);
        }

        void Covered(Name n, ref Vector2 at)
        {
            if (n != null && n.On && n.At.Overlaps(new Rect(at.x, at.y, tip.At.width, tip.At.height))) at.y = n.At.yMin - tip.At.height - 6;
        }

        /// <summary>Sizes the two lines of a word; a name too long for its room goes on two.</summary>
        static void Measure(Name n, float room)
        {
            string text = n.Text.text.Replace('\n', ' ');
            if (room > 0 && n.Text.GetPreferredValues(text).x > room)
            {
                // break at the space nearest the middle
                int best = -1;
                for (int i = text.IndexOf(' '); i >= 0; i = text.IndexOf(' ', i + 1))
                {
                    if (best < 0 || Mathf.Abs(i - text.Length / 2) < Mathf.Abs(best - text.Length / 2)) best = i;
                }

                if (best > 0) text = text.Substring(0, best) + "\n" + text.Substring(best + 1);
                // a very long one on as many lines as it needs
                if (n.Text.GetPreferredValues(text).x > room) text = Filled(n.Text, text.Replace('\n', ' '), room);
            }

            if (n.Text.text != text) n.Text.text = text;
            Vector2 a = n.Text.GetPreferredValues(n.Text.text), b = n.Word.text.Length > 0 ? n.Word.GetPreferredValues(n.Word.text) : Vector2.zero;
            n.At = new Rect(0, 0, Mathf.Ceil(Mathf.Max(a.x, b.x)) + 2, Mathf.Ceil(a.y + b.y));
            HudKit.PlaceTopLeft(n.Text.rectTransform, 0, 0, new Vector2(n.At.width, a.y));
            HudKit.PlaceTopLeft(n.Word.rectTransform, 0, a.y - 1, new Vector2(n.At.width, b.y));
        }

        static string Filled(TextMeshProUGUI measure, string text, float room)
        {
            string done = "", line = "";
            foreach (string one in text.Split(' '))
            {
                string longer = line.Length == 0 ? one : line + " " + one;
                if (line.Length > 0 && measure.GetPreferredValues(longer).x > room)
                {
                    done += line + "\n";
                    line = one;
                }
                else line = longer;
            }

            return done + line;
        }

        static void Align(Name n, float share)
        {
            TextAlignmentOptions a = share < 0.25f ? TextAlignmentOptions.TopLeft : share > 0.75f ? TextAlignmentOptions.TopRight : TextAlignmentOptions.Top;
            n.Text.alignment = n.Word.alignment = a;
        }

        static void Put(Name n, Vector2 at)
        {
            n.At.position = at;
            n.Rect.Place(Vector2.zero, Vector2.zero, at, n.At.size);
        }

        Vector2 Project(Camera cam, float scale, Vector3 w)
        {
            Vector3 p = cam.WorldToScreenPoint(w);
            return new Vector2(p.x, p.y) / scale;
        }

        /// <summary>What the pointer can find moves with the throats.</summary>
        void Hang(Camera cam, float scale, float[] open)
        {
            for (int i = 0; i < shape.Count; i++)
            {
                throat[i] = Project(cam, scale, shape.ThroatAt(i));
                vane[i, 0] = Project(cam, scale, shape.Blade(i, -1, 0.5f, 0.8f, -1, open[i]));
                vane[i, 1] = Project(cam, scale, shape.Blade(i, 1, 0.5f, 0.8f, -1, open[i]));
            }
        }

        /// <summary>The point of the picture a word belongs to: the mouth of its throat, or the middle of its root.</summary>
        Vector2 Anchor(Camera cam, float scale, int i, bool of) =>
            Project(cam, scale, of ? shape.Root(i, 0.5f, neck, NarrowMesh.Thick(places[i].tie)) : NarrowShape.Polar(NarrowShape.Outer + 1.5f, shape.At[i], LifeDesk.Ground));

        void Follow(Camera cam, float scale)
        {
            for (int i = 0; i < shape.Count; i++)
            {
                if (names[i] != null && names[i].On) Put(names[i], Anchor(cam, scale, i, false) + offset[i]);
                if (gates[i] != null && gates[i].gameObject.activeSelf) Mark(cam, scale, i, true);
                if (who[i] != null && who[i].On) Put(who[i], Anchor(cam, scale, i, true) + offset[16 + i]);
            }

            // the dark under the list comes back with the names' new places
            ground.gameObject.SetActive(false);
            headBox = HeadBox(cam, scale);
            if (held.gameObject.activeSelf)
            {
                // while the camera moves it goes along; where it has no place it keeps the last until the camera rests
                Vector2? at = HeldAt(cam, scale, held.rectTransform.sizeDelta);
                if (at.HasValue) held.rectTransform.anchoredPosition = at.Value;
            }
        }

        /// <summary>The middle, the top and the bottom of the blades that others hold.</summary>
        Vector4 Behind(Camera cam, float scale)
        {
            float top = float.NegativeInfinity, bottom = float.PositiveInfinity, x = 0;
            int count = 0;
            for (int i = 0; i < shape.Count; i++)
            {
                if (shape.Reach[i]) continue;
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < 5; k++)
                    {
                        Vector2 p = Project(cam, scale, shape.Blade(i, side, k / 4f, 1, -1, 0.12f));
                        top = Mathf.Max(top, p.y);
                        bottom = Mathf.Min(bottom, Project(cam, scale, shape.Blade(i, side, k / 4f, 0, -1, 0.12f)).y);
                        x += p.x;
                        count++;
                    }
                }
            }

            return count == 0 ? new Vector4(float.NaN, 0, 0) : new Vector4(x / count, top, bottom);
        }

        Rect HeadBox(Camera cam, float scale)
        {
            Vector2 h0 = Vector2.positiveInfinity, h1 = Vector2.negativeInfinity;
            for (int i = 0; i < HeadPoints.Length; i++)
            {
                Vector2 p = Project(cam, scale, HeadPoints[i]);
                h0 = Vector2.Min(h0, p);
                h1 = Vector2.Max(h1, p);
            }

            return Rect.MinMaxRect(h0.x, h0.y, h1.x, h1.y);
        }

        static readonly Vector3[] HeadPoints = { new Vector3(-4.6f, 0, 0), new Vector3(4.8f, 0, 0), new Vector3(0, 3.6f, 0), new Vector3(0, -9.5f, 0), new Vector3(0, -4, -4), new Vector3(4, -7, 0) };

        /// <summary>
        /// "held by others" stands over the blades it speaks of, beside the head where that is in the way; looked at from behind, their tops come
        /// before the head, and it goes under them. Null where it could only stand by something else: it is left to the pointer then.
        /// </summary>
        Vector2? HeldAt(Camera cam, float scale, Vector2 of)
        {
            Vector4 b = Behind(cam, scale);
            // come so close that their tops are off the screen
            if (float.IsNaN(b.x) || b.y > size.y) return null;
            Vector2 at = new Vector2(b.x - of.x / 2, Mathf.Min(b.y + 8, size.y - of.y - 8));
            if (new Rect(at, of).Overlaps(headBox))
            {
                if (cam.transform.forward.z < 0) at.y = Mathf.Max(b.z - of.y - 8, 8);
                else at.x = b.x < headBox.center.x ? headBox.xMin - of.x - 14 : headBox.xMax + 14;
            }

            return new Rect(at, of).Overlaps(headBox) ? (Vector2?)null : at;
        }

        /// <summary>Places every word anew.</summary>
        void Lay(Camera cam, float scale)
        {
            bool tall = size.y > size.x;
            float thick;
            walls.Clear();
            wallBoxes.Clear();
            for (int i = 0; i < shape.Count; i++)
            {
                for (int k = 0; k < 12; k++)
                {
                    jet[i, k] = Project(cam, scale, shape.Jet(i, k / 11f));
                    if (!shape.Reach[i]) continue;
                    thick = NarrowMesh.Thick(places[i].tie);
                    root[i, k] = Project(cam, scale, shape.Root(i, k / 11f, neck, thick));
                }

                // the faces of the blades, at the narrowest and the widest this place stands in any year
                float shut = 1, wide = 0.12f;
                foreach (float o in places[i].open)
                {
                    shut = Mathf.Min(shut, o);
                    wide = Mathf.Max(wide, o);
                }

                for (int side = -1; side <= 1; side += 2)
                {
                    for (int o = 0; o < 2; o++)
                    {
                        float open = o == 0 ? shut : wide;
                        Vector2 min = Vector2.positiveInfinity, max = Vector2.negativeInfinity;
                        for (int a = 0; a < 6; a++)
                        {
                            float t0 = a / 6f, t1 = (a + 1) / 6f;
                            Vector2 p00 = Project(cam, scale, shape.Blade(i, side, t0, 0, -1, open)), p10 = Project(cam, scale, shape.Blade(i, side, t1, 0, -1, open));
                            Vector2 p01 = Project(cam, scale, shape.Blade(i, side, t0, 1, -1, open)), p11 = Project(cam, scale, shape.Blade(i, side, t1, 1, -1, open));
                            walls.Add(p00);
                            walls.Add(p10);
                            walls.Add(p11);
                            walls.Add(p00);
                            walls.Add(p11);
                            walls.Add(p01);
                            min = Vector2.Min(min, Vector2.Min(p00, Vector2.Min(p10, Vector2.Min(p01, p11))));
                            max = Vector2.Max(max, Vector2.Max(p00, Vector2.Max(p10, Vector2.Max(p01, p11))));
                        }

                        wallBoxes.Add(Rect.MinMaxRect(min.x, min.y, max.x, max.y));
                    }
                }
            }

            headBox = HeadBox(cam, scale);
            taken.Clear();
            taken.Add(headBox);
            // the frame's heading, line of time and words, and the card
            taken.AddRange(LifeFrame.Taken);
            if (card.Shows) taken.Add(card.Covers(size));

            LayHeld(cam, scale);
            ground.gameObject.SetActive(false);
            for (int i = 0; i < shape.Count; i++)
            {
                if (gates[i] != null) Mark(cam, scale, i, false);
            }

            if (tall) LayUnder(cam, scale);
            else
            // the outermost first: they have the fewest places to go
            for (int pass = 0; pass < shape.Count; pass++)
            {
                int i = -1;
                float most = -1;
                for (int k = 0; k < shape.Count; k++)
                {
                    if (names[k] == null) continue;
                    float side = Mathf.Abs(Mathf.DeltaAngle(0, shape.At[k] * Mathf.Rad2Deg)) + k * 0.001f;
                    bool done = false;
                    for (int d = 0; d < pass; d++) done |= order[d] == k;
                    if (done || side <= most) continue;
                    most = side;
                    i = k;
                }

                if (i < 0) break;
                order[pass] = i;
                LayName(cam, scale, i);
            }

            for (int i = 0; i < shape.Count; i++)
            {
                if (who[i] != null) LayWho(cam, scale, i);
            }

            // once every word has its place: a hairline from a gate to its name, where the two stand apart
            for (int i = 0; i < shape.Count; i++)
            {
                if (names[i] != null && names[i].On) Tie(cam, scale, i);
            }

            for (int i = 0; i < shape.Count; i++)
            {
                if (names[i] != null) offset[i] = names[i].At.position - Anchor(cam, scale, i, false);
                if (who[i] != null) offset[16 + i] = who[i].At.position - Anchor(cam, scale, i, true);
            }
        }

        readonly int[] order = new int[16];

        /// <summary>
        /// An upright screen has no room beside the ring: the names stand under it in two columns, each side's in its own, the outermost on top,
        /// so that every name keeps the side of its throat. While the card is open it tells the name, and they rest.
        /// </summary>
        void LayUnder(Camera cam, float scale)
        {
            float low = float.PositiveInfinity, floor = 6;
            foreach (Rect b in wallBoxes) low = Mathf.Min(low, b.yMin);
            // never under the line of time (the frame's foot reaches from one side to the other)
            foreach (Rect b in LifeFrame.Taken)
            {
                if (b.yMin <= 0 && b.xMin <= 0) floor = Mathf.Max(floor, b.yMax + 4);
            }

            int left = 0, right = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                float side = pass == 0 ? -1 : 1;
                // the outermost of the side first, then inward
                float below = 4;
                while (true)
                {
                    int i = -1;
                    float most = 0;
                    for (int k = 0; k < shape.Count; k++)
                    {
                        if (names[k] == null) continue;
                        float out_ = Mathf.DeltaAngle(0, shape.At[k] * Mathf.Rad2Deg) * side;
                        if (out_ < 0 || side < 0 && out_ == 0) continue;
                        float key = out_ + 1;
                        bool done = false;
                        for (int d = 0; d < left + right; d++) done |= order[d] == k;
                        if (done || key <= most) continue;
                        most = key;
                        i = k;
                    }

                    if (i < 0) break;
                    order[left + right] = i;
                    if (side < 0) left++;
                    else right++;
                    Name n = names[i];
                    int number = left + right;
                    n.Text.text = number + " " + places[i].name;
                    Measure(n, size.x / 2 - 16);
                    Vector2 at = new Vector2(size.x * (side < 0 ? 0.27f : 0.73f) - n.At.width / 2, low - below - n.At.height);
                    // each column keeps to its own half; a name for which there is no room is told by its card
                    at.x = side < 0 ? Mathf.Clamp(at.x, 12, size.x / 2 - 4 - n.At.width) : Mathf.Clamp(at.x, size.x / 2 + 4, size.x - n.At.width - 12);
                    Align(n, 0.5f);
                    if (!card.Shows && at.y >= floor) below += n.At.height + (shape.Count > 10 ? 8 : 16);
                    if (card.Shows || at.y < floor)
                    {
                        n.On = false;
                        n.Rect.gameObject.SetActive(false);
                    }
                    else
                    {
                        Keep(n, at);
                        gates[i].text = number.ToString(System.Globalization.CultureInfo.InvariantCulture);
                        Mark(cam, scale, i, true);
                        Vector2 spot = Gate(cam, scale, i);
                        taken.Add(new Rect(spot.x - NameSize, spot.y - NameSize, 2 * NameSize, 2 * NameSize));
                    }
                }
            }

            Rect all = default;
            for (int i = 0; i < shape.Count; i++)
            {
                if (names[i] == null || !names[i].On) continue;
                all = all.width > 0 ? Rect.MinMaxRect(Mathf.Min(all.xMin, names[i].At.xMin), Mathf.Min(all.yMin, names[i].At.yMin), Mathf.Max(all.xMax, names[i].At.xMax),
                    Mathf.Max(all.yMax, names[i].At.yMax)) : names[i].At;
            }

            if (all.width <= 0) return;
            // the arrows run on under the list: dark behind it, soft at its edges
            ground.rectTransform.Place(Vector2.zero, Vector2.zero, all.position - new Vector2(30, 24), all.size + new Vector2(60, 48));
            ground.gameObject.SetActive(true);
        }

        /// <summary>The number of a place just outside its gate, on a spot of dark; or gone.</summary>
        void Mark(Camera cam, float scale, int i, bool on)
        {
            gates[i].gameObject.SetActive(on);
            discs[i].gameObject.SetActive(on);
            if (!on) return;
            Vector2 at = Gate(cam, scale, i), of = new Vector2(NameSize + 2, NameSize + 6);
            gates[i].rectTransform.Place(Vector2.zero, Vector2.zero, at - of * 0.5f, of);
            discs[i].rectTransform.Place(Vector2.zero, Vector2.zero, at - of * 0.5f - new Vector2(8, 6), of + new Vector2(16, 12));
        }

        void LayName(Camera cam, float scale, int i)
        {
            Name n = names[i];
            n.Text.text = places[i].name;
            Measure(n, 250 + 12 * LifeBits.Extra);
            float a = shape.At[i], side = Mathf.Sin(a) < -0.02f ? -1 : Mathf.Sin(a) > 0.02f ? 1 : 0;
            Vector2 foot = Project(cam, scale, NarrowShape.Polar(NarrowShape.Outer + 1.5f, a, LifeDesk.Ground));
            float w = n.At.width, h = n.At.height;
            // the free place nearest to just below the mouth of its throat and a little to the outside; one that no jet crosses, if there is one
            Vector2 ideal = new Vector2(foot.x + side * w * 0.3f, foot.y - 10 - h / 2);
            Vector2 best = Vector2.zero;
            float least = float.PositiveInfinity;
            for (float dx = -300; dx <= 300; dx += 15)
            {
                for (float dy = -200; dy <= 200; dy += 10)
                {
                    Vector2 middle = ideal + new Vector2(dx, dy);
                    // farther to the outside costs less than farther in, where it would be read for its neighbour
                    float cost = Mathf.Abs(dx) * (side != 0 && dx * side < 0 ? 1.8f : 1) + Mathf.Abs(dy) * 1.2f;
                    if (cost >= least) continue;
                    Rect r = new Rect(middle.x - w / 2, middle.y - h / 2, w, h);
                    if (!Free(r)) continue;
                    if (Crossed(r, root) || Crossed(r, jet)) cost += 260;
                    if (cost >= least) continue;
                    least = cost;
                    best = r.position;
                }
            }

            if (float.IsPositiveInfinity(least))
            {
                // no room at all: the pointer tells it
                n.On = false;
                n.Rect.gameObject.SetActive(false);
                return;
            }

            float off = best.x + w / 2 - foot.x;
            Align(n, off > w * 0.25f ? 0 : off < -w * 0.25f ? 1 : 0.5f);
            Keep(n, best);
        }

        /// <summary>Half way in from the mouth to where it is narrowest: there the two walls of this gate stand on either side.</summary>
        Vector2 Gate(Camera cam, float scale, int i) =>
            Vector2.Lerp(Project(cam, scale, NarrowShape.Polar(NarrowShape.Outer, shape.At[i], LifeDesk.Ground)), Project(cam, scale, shape.ThroatAt(i)), 0.5f);

        /// <summary>
        /// A name with room between it and its gate is tied to it, unless the line would run through another word. Upright the names stand in
        /// columns under the ring, where such lines would cross one another: there a name keeps only the side of its gate.
        /// </summary>
        void Tie(Camera cam, float scale, int i)
        {
            Name n = names[i];
            Vector2 gate = Gate(cam, scale, i);
            Vector2 from = new Vector2(Mathf.Clamp(gate.x, n.At.xMin, n.At.xMax), Mathf.Clamp(gate.y, n.At.yMin, n.At.yMax));
            float apart = (gate - from).magnitude;
            bool tie = size.y <= size.x && apart > 30;
            for (float s = 6; tie && s < apart; s += 6)
            {
                Vector2 p = Vector2.Lerp(from, gate, s / apart);
                foreach (Rect t in taken) tie &= t == n.At || !t.Contains(p);
            }

            n.Lead.gameObject.SetActive(tie);
            if (tie) LifeBits.Line(n.Lead, Vector2.Lerp(from, gate, 5 / apart) - n.At.position, gate - n.At.position, 1.5f);
        }

        void Keep(Name n, Vector2 at)
        {
            n.On = true;
            n.Rect.gameObject.SetActive(true);
            Put(n, at);
            taken.Add(n.At);
        }

        void LayHeld(Camera cam, float scale)
        {
            Vector2 size_ = held.GetPreferredValues("held by others");
            Vector2? at = HeldAt(cam, scale, size_);
            // nor over the heading and its sentences, and upright an open card takes the picture's room
            bool covered = card.Shows && size.y > size.x;
            if (at.HasValue)
            {
                Rect there = new Rect(at.Value, size_);
                foreach (Rect t in LifeFrame.Taken) covered |= t.Overlaps(there);
            }

            held.gameObject.SetActive(at.HasValue && !covered);
            if (!at.HasValue || covered) return;
            held.rectTransform.Place(Vector2.zero, Vector2.zero, at.Value, size_);
            taken.Add(new Rect(at.Value, size_));
        }

        void LayWho(Camera cam, float scale, int i)
        {
            Name n = who[i];
            Measure(n, 120 + 10 * LifeBits.Extra);
            float thick = NarrowMesh.Thick(places[i].tie), w = n.At.width, h = n.At.height;
            // beside its own root, on the outer side of it, far nearer to it than to any other and never on a stream: two must not be read for one
            int first = Mathf.Sin(shape.At[i]) < 0 ? -1 : 1;
            float least = float.PositiveInfinity;
            Vector2 best = Vector2.zero;
            int turn = first;
            // where a small screen has no such place, a stream may pass under it and another root may be less far off
            for (int pass = 0; pass < 2 && float.IsPositiveInfinity(least); pass++)
            {
                for (float u = 0.28f; u <= 0.86f; u += 0.04f)
                {
                    Vector2 on = Project(cam, scale, shape.Root(i, u, neck, thick));
                    for (int k = 0; k < 10; k++)
                    {
                        int to = k < 5 ? first : -first;
                        float off = 9 + k % 5 * 12;
                        Rect r = new Rect(to < 0 ? on.x - off - w : on.x + off, on.y - h / 2, w, h);
                        float cost = off + Mathf.Abs(u - 0.52f) * 60 + (to == first ? 0 : 200);
                        if (cost >= least) continue;
                        // nor close by another such name, where the two would be read as one
                        for (int j = 0; j < i; j++)
                        {
                            if (who[j] != null && who[j].On && Rect.MinMaxRect(who[j].At.xMin - 44, who[j].At.yMin - 26, who[j].At.xMax + 44, who[j].At.yMax + 26).Overlaps(r))
                            {
                                cost += 120;
                                break;
                            }
                        }

                        if (cost >= least || !Free(r) || Crossed(r, root) || !Nearest(r.center, i, pass == 0 ? 30 : 10)) continue;
                        // the plates of a stream are far broader than the line it runs on
                        if (Crossed(r, jet, 14))
                        {
                            if (pass == 0 || card.Shows) continue;
                            cost += 45;
                        }

                        if (cost >= least) continue;
                        least = cost;
                        best = r.position;
                        turn = to;
                    }
                }
            }

            if (!float.IsPositiveInfinity(least))
            {
                Align(n, turn < 0 ? 1 : 0);
                Keep(n, best);
                n.Lead.gameObject.SetActive(false);
                return;
            }

            if (!card.Shows && Aside(cam, scale, i, n)) return;
            n.On = false;
            n.Rect.gameObject.SetActive(false);
        }

        /// <summary>
        /// A small screen has no room beside the roots: the name stands in the nearest free place, one no stream runs under if there is one,
        /// and a hairline leads from it to the middle of its root, past every other root and word.
        /// </summary>
        bool Aside(Camera cam, float scale, int i, Name n)
        {
            Vector2 on = Anchor(cam, scale, i, true), half = n.At.size * 0.5f, best = Vector2.zero, end = Vector2.zero;
            float least = float.PositiveInfinity;
            for (int pass = 0; pass < 2 && float.IsPositiveInfinity(least); pass++)
            for (float dx = -260; dx <= 260; dx += 10)
            {
                for (float dy = -260; dy <= 180; dy += 10)
                {
                    Vector2 middle = on + new Vector2(dx, dy);
                    Vector2 to = new Vector2(Mathf.Clamp(on.x, middle.x - half.x - 3, middle.x + half.x + 3),
                        Mathf.Clamp(on.y, middle.y - half.y - 1, middle.y + half.y + 1));
                    float far = (to - on).magnitude;
                    // nor so near that no line would be seen
                    if (far >= least || far < 14) continue;
                    Rect r = new Rect(middle - half, n.At.size);
                    if (!Free(r) || Crossed(r, root) || pass == 0 && Crossed(r, jet, 14) || !Leads(on, to, i)) continue;
                    least = far;
                    best = r.position;
                    end = to;
                }
            }

            if (float.IsPositiveInfinity(least)) return false;
            Align(n, best.x + half.x < on.x - half.x ? 1 : best.x + half.x > on.x + half.x ? 0 : 0.5f);
            Keep(n, best);
            n.Lead.gameObject.SetActive(true);
            LifeBits.Line(n.Lead, on - best, end - best, 1.5f);
            return true;
        }

        /// <summary>Whether a hairline runs from a root to a name without crossing another root, the head or a word.</summary>
        bool Leads(Vector2 from, Vector2 to, int place)
        {
            int steps = Mathf.CeilToInt((to - from).magnitude / 6);
            for (int s = 1; s <= steps; s++)
            {
                Vector2 p = Vector2.Lerp(from, to, s / (float)steps);
                // near its own root's middle others may run close by
                if ((p - from).magnitude < 12) continue;
                for (int i = 0; i < shape.Count; i++)
                {
                    if (i != place && shape.Reach[i] && From(p, i) < 7) return false;
                }

                foreach (Rect t in taken)
                {
                    if (t.Contains(p)) return false;
                }
            }

            return true;
        }

        /// <summary>Whether no other root lies closer to a point than the one of this place.</summary>
        bool Nearest(Vector2 p, int place, float margin)
        {
            float own = From(p, place);
            for (int i = 0; i < shape.Count; i++)
            {
                if (i != place && shape.Reach[i] && From(p, i) < own + margin) return false;
            }

            return true;
        }

        float From(Vector2 p, int place)
        {
            float d = float.PositiveInfinity;
            for (int k = 1; k < 12; k++) d = Mathf.Min(d, Segment(p, root[place, k - 1], root[place, k]));
            return d;
        }

        /// <summary>Whether a root, or a jet, runs through a rectangle: a word on a bright thing is hard to read.</summary>
        bool Crossed(Rect r, Vector2[,] ways, float aside = 5)
        {
            Rect wide = new Rect(r.x - aside, r.y - 3, r.width + 2 * aside, r.height + 6);
            for (int i = 0; i < shape.Count; i++)
            {
                if (!shape.Reach[i]) continue;
                for (int k = 1; k < 12; k++)
                {
                    for (int s = 0; s < 6; s++)
                    {
                        if (wide.Contains(Vector2.Lerp(ways[i, k - 1], ways[i, k], s / 5f))) return true;
                    }
                }
            }

            return false;
        }

        bool Free(Rect r)
        {
            // 24 px of the screen from its sides (a phone's unit is a little over two of them)
            float edge = size.y > size.x ? 12 : 24;
            if (r.xMin < edge || r.xMax > size.x - edge || r.yMin < 6 || r.yMax > size.y - 6) return false;
            Rect wide = new Rect(r.x - 6, r.y - 4, r.width + 12, r.height + 8);
            foreach (Rect t in taken)
            {
                if (t.Overlaps(wide)) return false;
            }

            for (int b = 0; b < wallBoxes.Count; b++)
            {
                if (!wallBoxes[b].Overlaps(wide)) continue;
                for (int k = b * 36; k < b * 36 + 36; k += 3)
                {
                    if (Meets(wide, walls[k], walls[k + 1], walls[k + 2])) return false;
                }
            }

            return true;
        }

        /// <summary>Whether a rectangle and a triangle overlap: no line of either parts them.</summary>
        static bool Meets(Rect r, Vector2 a, Vector2 b, Vector2 c)
        {
            // two at a time: with three numbers Mathf makes a list of them, and this is asked thousands of times
            if (Mathf.Max(a.x, Mathf.Max(b.x, c.x)) < r.xMin || Mathf.Min(a.x, Mathf.Min(b.x, c.x)) > r.xMax ||
                Mathf.Max(a.y, Mathf.Max(b.y, c.y)) < r.yMin || Mathf.Min(a.y, Mathf.Min(b.y, c.y)) > r.yMax) return false;
            return !Parts(a, b, c, r) && !Parts(b, c, a, r) && !Parts(c, a, b, r);
        }

        static bool Parts(Vector2 from, Vector2 to, Vector2 inside, Rect r)
        {
            Vector2 n = new Vector2(from.y - to.y, to.x - from.x);
            if (Vector2.Dot(n, inside - from) < 0) n = -n;
            Vector2 near = new Vector2(n.x > 0 ? r.xMax : r.xMin, n.y > 0 ? r.yMax : r.yMin);
            return Vector2.Dot(n, near - from) < 0;
        }
    }
}
