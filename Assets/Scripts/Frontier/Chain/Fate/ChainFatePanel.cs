using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>What stands on the screen while one looks ahead: the row of the years at the foot, and of one thing what is known of it.</summary>
    public sealed class ChainFatePanel : GraphModule
    {
        /// <summary>Under the frontier's own interface, as the reasons are; and under all that one can click.</summary>
        const int SortingOrder = 41, UnderAll = 2;

        public override int Order => 78;

        Canvas canvas;
        RectTransform canvasRect;
        ChainFateRow row;
        ChainFateLines lines;
        ChainFateOffers offers;
        ChainFateNobody nobody;
        ChainFateGlass glass;
        UiFade rowFade;
        int layoutVersion = -1;
        Vector2 laidOut;
        bool loaded;

        public override void Init(GraphRoot root)
        {
            glass = ChainFateGlass.Under(UiFactory.CreateCanvas("The hand on what may come", UnderAll, transform));
            canvas = UiFactory.CreateCanvas("What may come", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            row = new ChainFateRow(canvasRect);
            rowFade = new UiFade(row.Rect.gameObject, 0, 4, true);
            nobody = new ChainFateNobody(canvasRect);
            lines = new ChainFateLines(canvasRect);
            offers = new ChainFateOffers(canvasRect);
        }

        public override void OnLoaded(GraphRoot root) => loaded = true;

        void LateUpdate()
        {
            if (!loaded) return;
            ChainFateStage.Steady();
            glass.Tick(ChainScene.Now == Scene.Fate && ChainFateStage.First != null);
            float dt = GraphTime.Delta;
            nobody.Tick(dt);
            rowFade.Show(ChainFate.Asked && !nobody.Shown);
            rowFade.Tick(dt);
            if (rowFade.Alpha <= 0 && !nobody.Shown)
            {
                lines.Hide();
                offers.Hide();
                return;
            }

            Vector2 size = layoutVersion != ScreenLayout.Version ? UiFactory.CanvasSize : canvasRect.rect.size;
            if (layoutVersion != ScreenLayout.Version || size != laidOut)
            {
                laidOut = size;
                layoutVersion = ScreenLayout.Version;
                HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out _);
                row.Layout(size, ScreenLayout.IsPortrait, bottom);
                nobody.Layout(size, ScreenLayout.IsPortrait, bottom);
            }

            row.Tick(dt);
            offers.Tick(dt, laidOut, ScreenLayout.IsPortrait);
            lines.Tick(dt, laidOut, canvas.scaleFactor, ScreenLayout.IsPortrait, offers.End, glass);
        }
    }

    /// <summary>
    /// The whole screen under all that one can click, while one thing stands before the tree: a hand that pulls on it turns the crowns, the wheel or
    /// two fingers bring them nearer, a click on a crown plays one of its futures, and one beside them leads back to the whole tree.
    /// </summary>
    internal sealed class ChainFateGlass : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IScrollHandler, IPointerEnterHandler, IPointerExitHandler
    {
        /// <summary>A click may wobble so many points; and a notch of the wheel goes so far.</summary>
        const float Wobble = 6, PerNotch = 0.16f;

        readonly List<(int id, Vector2 at)> fingers = new List<(int, Vector2)>(2);
        Vector2 began;
        bool pulls, over, pointed;

        /// <summary>The thing over one of whose crowns the pointer is; null: none, or something of the interface lies over it.</summary>
        public ChainFateStage.Thing At { get; private set; }

        public static ChainFateGlass Under(Canvas canvas)
        {
            RectTransform rect = UiFactory.Rect(canvas.transform, "Glass").Fill();
            Image hit = rect.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = true;
            ChainFateGlass glass = rect.gameObject.AddComponent<ChainFateGlass>();
            rect.gameObject.SetActive(false);
            return glass;
        }

        public void Tick(bool on)
        {
            // in a headset the hands move the world itself
            on &= !PointerInput.IsXr;
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
            if (!on) return;
            Mouse mouse = Mouse.current;
            At = over && !pulls && fingers.Count == 0 && mouse != null ? ChainFateStage.At(mouse.position.ReadValue()) : null;
            Point(At != null);
        }

        void Point(bool on)
        {
            if (pointed == on) return;
            pointed = on;
            FrontierUi.Pointed += on ? 1 : -1;
        }

        int Finger(int id) => fingers.FindIndex(f => f.id == id);

        public void OnPointerEnter(PointerEventData e) => over = true;

        public void OnPointerExit(PointerEventData e) => over = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (fingers.Count == 2 || Finger(e.pointerId) >= 0) return;
            if (fingers.Count == 0) (pulls, began) = (false, e.position);
            fingers.Add((e.pointerId, e.position));
        }

        public void OnDrag(PointerEventData e)
        {
            int k = Finger(e.pointerId);
            if (k < 0) return;
            Vector2 was = fingers[k].at;
            if (fingers.Count == 2)
            {
                Vector2 other = fingers[1 - k].at;
                float before = (was - other).magnitude, now = (e.position - other).magnitude;
                if (before > 1 && now > 1) ChainFateStage.Zoom(before / now, 0.5f * (e.position + other));
                pulls = true;
            }
            else if (pulls) ChainFateStage.Pull((e.position.x - was.x) / LabelSystem.UiScale);
            else pulls = (e.position - began).magnitude > Wobble * LabelSystem.UiScale;

            fingers[k] = (e.pointerId, e.position);
        }

        public void OnPointerUp(PointerEventData e)
        {
            int k = Finger(e.pointerId);
            if (k < 0) return;
            fingers.RemoveAt(k);
            if (fingers.Count > 0) return;
            if (pulls) ChainFateStage.LetGo();
            else ChainFateStage.Click(e.position);
            pulls = false;
        }

        public void OnScroll(PointerEventData e)
        {
            float notches = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : 0;
            if (Mathf.Abs(notches) > 20) notches /= 120;
            if (notches != 0) ChainFateStage.Zoom(Mathf.Exp(-PerNotch * Mathf.Clamp(notches, -4, 4)), e.position);
        }

        void OnDisable()
        {
            fingers.Clear();
            pulls = over = false;
            At = null;
            Point(false);
            ChainFateStage.LetGo();
        }
    }

    /// <summary>Something is picked of which nobody has counted what may become of it: in the place of the years it says so.</summary>
    internal sealed class ChainFateNobody
    {
        readonly TextMeshProUGUI text;
        readonly UiFade fade;
        object said;

        public ChainFateNobody(RectTransform parent)
        {
            text = FrontierUi.Bare(HudKit.Line(parent, "Nobody has counted it", "", 17, FrontierUi.Plain, FontStyles.Normal, TextAlignmentOptions.Center));
            text.textWrappingMode = TextWrappingModes.Normal;
            fade = new UiFade(text.gameObject, 0, 4, false);
        }

        public bool Shown => fade.Shown;

        public void Layout(Vector2 size, bool portrait, float safeBottom) =>
            text.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, portrait ? safeBottom + 4 : 10), new Vector2(portrait ? size.x - 2 * HudKit.PortraitMargin : 640, portrait ? 44 : 30));

        public void Tick(float dt)
        {
            object now = ChainFate.Asked && ChainScene.Now == Scene.None ? ChainFate.Uncounted(ChainState.Picked) ? ChainState.Picked : ChainFateOthers.Ready && ChainState.Picked == null && ChainState.Land >= 0 && ChainFateOthers.Land(ChainState.Land) == null ? FrontierState.Picked : null : null;
            if (now != null && !ReferenceEquals(now, said))
            {
                said = now;
                text.text = $"Nobody has counted what becomes of {(now is ChainNet.Node n ? ChainWords.Call(n) : ChainWords.Country(ChainState.Land))}.";
            }

            fade.Show(now != null);
            fade.Tick(dt);
        }
    }

    /// <summary>A question one may ask of the picked thing, in a frame: the one that is being answered is lit.</summary>
    internal sealed class ChainFateButton
    {
        readonly RectTransform rect;
        readonly TextMeshProUGUI text;
        readonly Image rim, fill;
        bool over;
        float lit;

        public ChainFateButton(Transform parent, string name, Action click)
        {
            rect = HudKit.FramedPanel(parent, name, 0.92f, true);
            rim = rect.GetComponent<Image>();
            fill = rect.Find("Fill").GetComponent<Image>();
            text = HudKit.Line(rect, "Label", "", 16, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Center);
            text.rectTransform.Fill();
            Button button = rect.gameObject.AddComponent<Button>();
            button.transition = Selectable.Transition.None;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                HudKit.ReleaseSelection();
                click();
            });
            FrontierUi.Clickable(button.gameObject, on => over = on);
        }

        /// <summary>Writes it and gives back how broad and high it is.</summary>
        public Vector2 Say(string says, bool portrait, float size = 16)
        {
            text.fontSize = size;
            if (text.text != says) text.text = says;
            return new Vector2(HudKit.Measure(text, says).x + (portrait ? 26 : 34), 36);
        }

        public void Show(bool show)
        {
            if (rect.gameObject.activeSelf != show) rect.gameObject.SetActive(show);
        }

        public void PlaceTopLeft(float x, float y, Vector2 size) => HudKit.PlaceTopLeft(rect, x, y, size);

        public void PlaceFoot(float x, float y, Vector2 size) => rect.Place(Vector2.zero, Vector2.zero, new Vector2(x, y), size);

        public void Tick(float dt, bool answered)
        {
            lit = Mathf.MoveTowards(lit, over ? 1 : answered ? 0.7f : 0, 8 * dt);
            fill.color = Color.Lerp(new Color(0.075f, 0.085f, 0.125f, 0.94f), new Color(0.17f, 0.19f, 0.27f, 0.97f), lit);
            rim.color = Color.Lerp(new Color(1, 1, 1, 0.22f), new Color(1, 1, 1, 0.55f), lit);
            text.color = answered || over ? FrontierUi.Bright : FrontierUi.Plain;
        }
    }

    /// <summary>
    /// A few things one word away: while something stands on the stage what may come beside it, else what one may look at alone. So the futures
    /// of a firm, of a land and of a person lie side by side.
    /// </summary>
    internal sealed class ChainFateOffers
    {
        const int Most = 4;

        readonly RectTransform content;
        readonly TextMeshProUGUI lead;
        readonly FrontierWord[] words = new FrontierWord[Most];
        readonly ChainNet.Node[] of = new ChainNet.Node[Most];
        readonly UiFade fade;
        bool saidUpright, staged;
        int count;

        /// <summary>How far to the right they reach, on a wide screen.</summary>
        public float End { get; private set; }

        /// <summary>So near at the tree its crowns lie where these words are.</summary>
        const float FromAfar = 0.88f;

        public ChainFateOffers(RectTransform parent)
        {
            content = UiFactory.Rect(parent, "One word away").Fill();
            lead = HudKit.Line(content, "Lead", " ", 16, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Left);
            for (int i = 0; i < Most; i++)
            {
                int own = i;
                words[i] = new FrontierWord(content, "Offer", " ", 17, FrontierUi.Plain, () => ChainFateStage.Ask(of[own]));
            }

            fade = new UiFade(content.gameObject, 0, 3, true);
        }

        public void Hide()
        {
            if (fade.Alpha > 0) fade.Snap(0);
        }

        public void Tick(float dt, Vector2 size, bool portrait)
        {
            bool stage = ChainScene.Now == Scene.Fate && ChainFateStage.First != null;
            List<ChainNet.Node> now = ChainFateStage.Offered();
            bool on = now.Count > 0 && (stage ? ChainFateStage.Shown > 0.75f : FrontierState.Lens == Frontier.Lens.Future && ChainScene.Now == Scene.None && ChainState.Main == null && ChainState.Land < 0 && ChainFateStage.Shown <= 0 && ChainRoot.Distance > FromAfar * ChainRoot.Far);
            fade.Show(on);
            fade.Tick(dt);
            if (fade.Alpha <= 0) return;
            if (on && (staged != stage || saidUpright != portrait || !Same(now))) Lay(now, stage, size, portrait);
            for (int i = 0; i < count; i++) words[i].Tick(dt);
        }

        bool Same(List<ChainNet.Node> now)
        {
            if (now.Count != count) return false;
            for (int i = 0; i < count; i++)
            {
                if (now[i] != of[i]) return false;
            }

            return true;
        }

        void Lay(List<ChainNet.Node> now, bool stage, Vector2 size, bool portrait)
        {
            (staged, saidUpright, count) = (stage, portrait, now.Count);
            const float gap = 16;
            lead.text = stage ? "Beside it:" : "Look at one:";
            Vector2 box = HudKit.Measure(lead, lead.text);
            float all = box.x;
            for (int i = 0; i < Most; i++)
            {
                words[i].Show(i < count);
                of[i] = i < count ? now[i] : null;
                if (i >= count) continue;
                words[i].Text.text = ChainFateWords.Name(of[i]);
                words[i].Reach = portrait ? 8 : 4;
                all += gap + words[i].Fit();
            }

            // at the left, under what is said there; on a screen held upright over what lies at its foot
            float x = portrait ? 0.5f * (size.x - all) : HudKit.Margin, y = portrait ? size.y - (stage ? 253 : 216) : stage ? 266 : 212;
            HudKit.PlaceTopLeft(lead.rectTransform, x, y - 0.5f * box.y, box);
            x += box.x;
            for (int i = 0; i < count; i++)
            {
                x += gap;
                words[i].Place(x, y);
                x += words[i].Fit();
            }

            End = x;
        }
    }

    /// <summary>What stands by the crowns on the stage: whose they are, what is counted of them, and the ways on from here.</summary>
    internal sealed class ChainFateLines
    {
        /// <summary>A line that changes what it says: the old words go before the new ones come.</summary>
        sealed class Said
        {
            public readonly TextMeshProUGUI Text;
            string wants = "";
            float there = 1;

            /// <summary>How much of it there may be, where it stands now.</summary>
            public float Clear = 1;

            public Said(TextMeshProUGUI text) => Text = text;

            /// <param name="softly">It speaks of something else than before.</param>
            public void Say(string text, bool softly)
            {
                wants = text;
                if (softly && Text.text.Length > 0) return;
                Text.text = text;
            }

            /// <summary>Its two rows as one, where that is not broader than so much.</summary>
            public void Join(float most)
            {
                if (wants != Text.text || Text.text.IndexOf('\n') < 0) return;
                string one = Text.text.Replace('\n', ' ');
                if (HudKit.Measure(Text, one).x <= most) Text.text = wants = one;
            }

            /// <summary>True when the words have changed and must be measured.</summary>
            public bool Tick(float dt)
            {
                bool changed = wants != Text.text;
                there = Mathf.MoveTowards(there, changed ? 0 : 1, dt / 0.16f);
                if (changed &= there <= 0) Text.text = wants;
                float alpha = there * Clear;
                if (Text.alpha != alpha) Text.alpha = alpha;
                return changed;
            }
        }

        /// <summary>The words of one thing.</summary>
        sealed class Block
        {
            public readonly FrontierWord Name;
            public readonly Said Moat, Today, Then, High, Gone, Wears;
            readonly Said[] all;

            /// <summary>What its lines speak of: the field, or a single future, or its end.</summary>
            public int Of;

            public Block(Transform parent, Action click)
            {
                Name = new FrontierWord(parent, "Name", "", 34, FrontierUi.Bright, click);
                Said Line(string name, float size, Color color) => new Said(FrontierUi.Bare(HudKit.Line(parent, name, "", size, color, FontStyles.Normal, TextAlignmentOptions.Center)));
                Moat = Line("Moat", 20, FrontierUi.Plain);
                Today = Line("Today", 18, FrontierUi.Quiet);
                Then = Line("Then", 18, FrontierUi.Plain);
                High = Line("One in ten", 19, FrontierUi.Bright);
                Gone = Line("Gone", 19, FrontierUi.Bright);
                Wears = Line("Wears", 17, FrontierUi.Plain);
                // where two stand side by side a long one of these breaks, and does not run off the screen
                Moat.Text.textWrappingMode = Wears.Text.textWrappingMode = TextWrappingModes.Normal;
                all = new[] { Moat, Today, Then, High, Gone, Wears };
            }

            public void Show(bool show)
            {
                Name.Show(show);
                foreach (Said s in all)
                {
                    if (s.Text.gameObject.activeSelf != show) s.Text.gameObject.SetActive(show);
                }
            }

            public bool Tick(float dt)
            {
                bool changed = false;
                foreach (Said s in all) changed |= s.Tick(dt);
                Name.Tick(dt);
                return changed;
            }
        }

        readonly RectTransform content;
        readonly Block first, second;
        readonly Said source;
        readonly TextMeshProUGUI here, rule, hint;
        readonly ChainFateButton may, stop;
        readonly FrontierWord all;
        readonly UiFade fade, hintFade;
        ChainFateStage.Thing laidFirst, laidSecond;
        int said = -1, seen = -1;
        float laidYears = -1, laidScale, laidEnd, buttons;
        bool saidUpright, held;

        public ChainFateLines(RectTransform parent)
        {
            content = UiFactory.Rect(parent, "What may become of it").Fill();
            first = new Block(content, () => Only(ChainFateStage.First));
            second = new Block(content, () => Only(ChainFateStage.Second));
            source = new Said(FrontierUi.Bare(HudKit.Line(content, "Source", "", 15, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Center)));
            source.Text.textWrappingMode = TextWrappingModes.Normal;
            // what one sees, over the line that says what one leaf is (FrontierReadout)
            rule = FrontierUi.Bare(HudKit.Line(content, "Rule", ChainFateWords.Rule, FrontierUi.Small + 1, FrontierUi.Plain, FontStyles.Normal, TextAlignmentOptions.Left));
            hint = FrontierUi.Bare(HudKit.Line(content, "Hint", "Click to see one single future.", 15, FrontierUi.Plain, FontStyles.Normal, TextAlignmentOptions.Left));
            hintFade = new UiFade(hint.gameObject, 0, 5, false);
            // whoever stands here without being picked has no line that leads back, as all others have it under the sentence
            all = new FrontierWord(content, "All", "All", 15, FrontierUi.Quiet, () => ChainScene.Leave()) { Reach = 9 };
            here = FrontierUi.Bare(HudKit.Line(content, "Here", "", 15, FrontierUi.Bright, FontStyles.Normal, TextAlignmentOptions.Left));
            // the one that is being answered runs through the years once more
            may = new ChainFateButton(content, "May", () => ChainFate.Start(ChainFate.Last, 0.5f));
            stop = new ChainFateButton(content, "Stop", () =>
            {
                ChainFateStage.Thing t = Last;
                if (t == null || t.Person) return;
                if (t.Other != null) ChainState.Stop(t.Other.Zone, FrontierRoot.Land.Zones[t.Other.Zone].name);
                else ChainState.Stop(t.Node);
            });
            fade = new UiFade(content.gameObject, 0, 3, true);
        }

        /// <summary>What came last: of it one asks what if it stops.</summary>
        static ChainFateStage.Thing Last => ChainFateStage.Second ?? ChainFateStage.First;

        static string Stops(ChainFateStage.Thing t, bool two)
        {
            if (!two) return t.Other == null ? ChainWords.Ask(t.Node) : "What if it stops?";
            return $"What if {(t.Other == null ? ChainWords.Call(t.Node) : ChainFateWords.Name(t))} {(t.Other == null && ChainWords.Many(t.Node) ? "stop" : "stops")}?";
        }

        /// <summary>One of two is clicked: it alone.</summary>
        static void Only(ChainFateStage.Thing t)
        {
            if (t != null && ChainFateStage.Second != null) ChainFateStage.Alone(t.Node);
        }

        public void Hide()
        {
            if (fade.Alpha > 0) fade.Snap(0);
        }

        // ---- where a place of the stage lies on the canvas, from its lower left corner

        Vector2 size;
        float unit, floor;

        Vector2 On(Vector3 local)
        {
            Vector3 p = GraphRoot.Instance.Rig.Cam.WorldToScreenPoint(ChainFateStage.Root.TransformPoint(local));
            return new Vector2(p.x, p.y) * unit;
        }

        /// <summary>
        /// A line with its middle at x and its top at y, never past the edges of the screen; gives back where it ends. It goes where what it stands by is
        /// out of the picture, and before it lies over what stands at the foot of the screen.
        /// </summary>
        float Put(Said s, float x, float y, float most = 0)
        {
            TextMeshProUGUI t = s.Text;
            if (t.text.Length == 0) return y;
            Vector2 box = most > 0 ? FrontierUi.Balanced(t, most) : HudKit.Measure(t, t.text);
            float half = 0.5f * box.x + 12;
            // on a screen held upright a line is there whole or not at all: half faded it cannot be read
            float low = (y - box.y - floor) / 16 + 1;
            s.Clear = (held ? low >= 0.75f ? 1 : 0 : Mathf.Clamp01(low)) * Mathf.Clamp01(x / 60 + 1) * Mathf.Clamp01((size.x - x) / 60 + 1);
            t.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 1), new Vector2(2 * half > size.x ? 0.5f * size.x : Mathf.Clamp(x, half, size.x - half), y), box);
            return y - box.y;
        }

        /// <param name="offers">How far the words at the left reach that offer something beside it.</param>
        public void Tick(float dt, Vector2 canvas, float scale, bool portrait, float offers, ChainFateGlass glass)
        {
            ChainFateStage.Thing a = ChainFateStage.First, b = ChainFateStage.Second;
            bool on = ChainScene.Now == Scene.Fate && a != null && a.Ready && ChainFateStage.Shown > 0.75f;
            fade.Show(on);
            fade.Tick(dt);
            if (fade.Alpha <= 0 || a == null || a.Made == null) return;
            bool two = b?.Made != null, news = said != ChainFateWords.Version || saidUpright != portrait || laidFirst != a || laidSecond != b;
            if (news)
            {
                bool other = laidFirst != a || laidSecond != b || saidUpright != portrait;
                (said, saidUpright, laidFirst, laidSecond) = (ChainFateWords.Version, portrait, a, b);
                Fill(first, ChainFateWords.First, a, two, portrait, other);
                if (two) Fill(second, ChainFateWords.Second, b, true, portrait, other);
                second.Show(two);
                source.Text.fontSize = portrait ? 14 : 15;
                source.Say(portrait ? (two ? "" : ChainFateWords.Rule + "\n") + ChainFateWords.Brief : ChainFateWords.Source, !other);
                rule.gameObject.SetActive(!portrait && !two);
                Buttons(two, portrait);
            }

            bool moved = first.Tick(dt);
            if (two) moved |= second.Tick(dt);
            moved |= source.Tick(dt);
            // all is laid out anew only where something has moved
            CameraRig rig = GraphRoot.Instance.Rig;
            if (news || moved || seen != rig.Version || size != canvas || laidScale != scale || laidYears != ChainFate.Years || laidEnd != offers)
            {
                (seen, size, laidScale, unit, laidYears, laidEnd) = (rig.Version, canvas, scale, 1 / scale, ChainFate.Years, offers);
                Lay(two, portrait, offers);
            }

            may.Tick(dt, true);
            stop.Tick(dt, false);
            if (all.Rect.gameObject.activeSelf) all.Tick(dt);
            hintFade.Show(glass.At != null && ChainFateStage.Play.Of == null && !ChainFateStage.Turning);
            hintFade.Tick(dt);
            if (hintFade.Alpha <= 0 || glass.At == null) return;
            Vector2 at = PointerInput.Position * unit, box = HudKit.Measure(hint, hint.text);
            hint.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(Mathf.Round(Mathf.Min(at.x + 20, size.x - box.x - 12)), Mathf.Round(at.y - 26)), box);
        }

        static void Fill(Block b, ChainFateWords.Of w, ChainFateStage.Thing t, bool two, bool portrait, bool other)
        {
            ChainFatePlay play = ChainFateStage.Play;
            int of = !play.Speaks || play.Of != t ? 0 : play.Gone ? 2 : 1;
            // a single future speaks in the place of the field; from year to year its words only change their number
            bool softly = !other && of != b.Of;
            b.Of = of;
            b.Name.Text.text = w.Name;
            b.Name.Text.fontSize = portrait ? 28 : 34;
            b.Moat.Text.fontSize = portrait ? 17 : 20;
            b.Today.Text.fontSize = b.Then.Text.fontSize = portrait ? 16 : 18;
            b.High.Text.fontSize = b.Gone.Text.fontSize = portrait ? 17 : 19;
            b.Wears.Text.fontSize = portrait || two ? 16 : 17;
            b.Moat.Say(w.Moat, false);
            b.Today.Say(w.Today, false);
            b.Then.Say(w.Then, softly);
            b.Gone.Say(w.Gone, softly);
            b.Wears.Say(w.Wears, false);
            b.High.Say(w.High.Replace('|', two || portrait || of > 0 ? '\n' : ' '), softly);
        }

        /// <summary>The ways on: at the left under the sentence, on a screen held upright over what lies at its foot.</summary>
        void Buttons(bool two, bool portrait)
        {
            ChainFateStage.Thing last = Last;
            stop.Show(!last.Person);
            string asks = two ? "What may become of them?" : last.Person ? "What may become of a nurse?" : "What may become of it?";
            Vector2 a = may.Say(asks, portrait), b = last.Person ? Vector2.zero : stop.Say(Stops(last, two), portrait);
            // upright, two long questions are set smaller, so that neither runs off the screen
            float room = UiFactory.CanvasSize.x - 2 * HudKit.PortraitMargin - 8;
            if (portrait && a.x + b.x > room && !last.Person)
            {
                float size = 16 * (room - 2 * 26) / (a.x + b.x - 2 * 26);
                (a, b) = (may.Say(asks, portrait, size), stop.Say(Stops(last, two), portrait, size));
            }

            if (portrait)
            {
                float x = 0.5f * (UiFactory.CanvasSize.x - a.x - (last.Person ? 0 : b.x + 8));
                may.PlaceFoot(x, 200, a);
                stop.PlaceFoot(x + a.x + 8, 200, b);
            }
            else
            {
                may.PlaceTopLeft(HudKit.Margin, Asks, a);
                stop.PlaceTopLeft(HudKit.Margin + a.x + 10, Asks, b);
            }

            buttons = HudKit.Margin + a.x + (last.Person ? 0 : 10 + b.x);
        }

        /// <summary>Upright, how low the line that says where it was counted may reach, over what is offered at the foot.</summary>
        const float SourceFloor = 265;

        /// <summary>How far under the top the two buttons begin, on a wide screen.</summary>
        const float Asks = 206;

        void Lay(bool two, bool portrait, float offers)
        {
            // over the names of the ways to see; on a screen held upright over the buttons
            floor = portrait ? 276 : 122;
            held = portrait;
            float low = Lay(first, ChainFateStage.First, two, portrait, Mathf.Max(buttons, offers), out Vector2 wears);
            Vector2 other = default;
            if (two) low = Mathf.Min(low, Lay(second, ChainFateStage.Second, true, portrait, 0, out other));
            float middle = two || portrait ? 0.5f * size.x : 0.5f * (On(ChainFateStage.First.Today.At).x + On(ChainFateStage.First.Then.At).x);
            float most = portrait ? size.x - 2 * HudKit.PortraitMargin : 760, wide = two ? portrait ? 0.46f * size.x : 430 : most;
            // upright there is not always room for what wears the moat and for where it was counted: then only the latter stands, right under the odds
            bool both = !portrait || Choose(two, (wears.y, other.y), wide, most, low);
            // of a person it is said here that nobody counted it for nurses alone: that stays
            float end = Wears(first, ChainFateStage.First, wears, wide, both);
            if (two) end = Mathf.Min(end, Wears(second, ChainFateStage.Second, other, wide, both));
            // on a small screen held upright the rule and the source have just room between the odds and what is offered
            if (portrait) floor = SourceFloor;
            Put(source, middle, Mathf.Min(low, end) - (!portrait ? 10 : both ? 8 : 4), most);
            if (!portrait) rule.rectTransform.Place(Vector2.zero, Vector2.zero, new Vector2(HudKit.Margin, (size.x < 1640 ? 142 : HudKit.Margin) + 47), HudKit.Measure(rule, rule.text));

            // the way back: in the place it has for whatever is picked
            bool nobody = ChainState.Picked == null && ChainState.Land < 0 && FrontierWalk.RowAt != Vector2.zero;
            all.Show(nobody);
            if (here.gameObject.activeSelf != nobody) here.gameObject.SetActive(nobody);
            if (!nobody) return;
            here.text = "\u203A   " + ChainFateWords.First.Name;
            float line = FrontierWalk.RowAt.y + (portrait ? 0 : 4), x = all.Place(FrontierWalk.RowAt.x, line);
            Vector2 box = HudKit.Measure(here, here.text);
            HudKit.PlaceTopLeft(here.rectTransform, x + 9, line - 0.5f * box.y, box);
        }

        /// <summary>How far out the field goes, in breadths of today's crown: there one in ten still has its last leaf.</summary>
        static float Wide(ChainFateStage.Thing t) => Mathf.Sqrt(Mathf.Max(1.1f, ChainFate.Times(t.Fate, 92, ChainFate.Years)));

        /// <summary>Where the words over the field of a thing begin.</summary>
        float Over(ChainFateStage.Thing t) => On(t.Then.At + new Vector3(0, t.Made.Tall * Wide(t), 0)).y;

        /// <summary>Where the middle of its name is: over the words of its field; alone on a screen held upright over today's crown, since there is no room between.</summary>
        float Top(ChainFateStage.Thing t, bool two, bool portrait)
        {
            float crown = On(t.Then.At + new Vector3(0, t.Made.Tall * 1.1f, 0)).y;
            if (portrait && !two) return crown + 66;
            return Mathf.Max(Over(t) + (two ? 48 : 26), crown + 40) + (portrait ? 54 : 74);
        }

        static float High(Said s, float most) => s.Text.text.Length == 0 ? 0 : FrontierUi.Balanced(s.Text, most).y;

        /// <summary>
        /// Upright, what the line under the odds says: all of it, with what wears the moat over it where there is room for both; else as much of it
        /// as fits there alone, first without the rule, then only where it was counted. True: what wears the moat stands, since either both fit or
        /// not even the shortest does.
        /// </summary>
        bool Choose(bool two, (float first, float second) at, float wide, float most, float low)
        {
            // Put shows a line upright from here on
            float limit = SourceFloor - 4, with = Mathf.Min(Under(first, at.first, wide), two ? Under(second, at.second, wide) : float.MaxValue) - 8;
            string rule = two ? "" : ChainFateWords.Rule + "\n", all = rule + ChainFateWords.Brief;
            if (HudKit.Measure(source.Text, all, most).y <= with - limit)
            {
                source.Say(all, false);
                return true;
            }

            // of a person the line that nobody counted it for nurses alone stands whatever else does
            float top = low;
            if (ChainFateStage.First.Person) top = Mathf.Min(top, Under(first, at.first, wide));
            if (two && ChainFateStage.Second.Person) top = Mathf.Min(top, Under(second, at.second, wide));
            foreach (string says in new[] { all, ChainFateWords.Brief, ChainFateWords.From })
            {
                if (HudKit.Measure(source.Text, says, most).y > top - 4 - limit) continue;
                source.Say(says, false);
                return false;
            }

            source.Say(all, false);
            return true;
        }

        /// <summary>Where a thing's words would end with what wears its moat.</summary>
        static float Under(Block b, float y, float most) => y - High(b.Wears, most);

        /// <returns>Where it ends; where it was asked to stand if it is left out.</returns>
        float Wears(Block b, ChainFateStage.Thing t, Vector2 at, float most, bool stands)
        {
            if (stands || t.Person) return Put(b.Wears, at.x, at.y, most);
            b.Wears.Clear = 0;
            return float.MaxValue;
        }

        /// <summary>
        /// The words of one thing round its crowns, to the right of all that stands at the left; returns where its odds end, and where what wears
        /// its moat would stand.
        /// </summary>
        float Lay(Block b, ChainFateStage.Thing t, bool two, bool portrait, float from, out Vector2 wears)
        {
            bool pair = !(two && portrait);
            Vector3 then = t.Then.At, today = pair ? t.Today.At : then;
            Vector2 foot = On(new Vector3(today.x, today.y + t.Made.Ground, 0)), feet = On(new Vector3(then.x, then.y + t.Made.Ground, 0));
            float field = feet.x, middle = pair ? 0.5f * (foot.x + feet.x) : field;

            // over the field: how large one in ten of them got, or the one that plays; a field that goes on past the top of the screen has them there
            Vector2 high = HudKit.Measure(b.High.Text, b.High.Text.text);
            float over = Mathf.Min(Over(t) + 8 + high.y, size.y - (portrait ? 190 : 84));
            bool halves = two && portrait;
            if (!halves) Put(b.High, field, over);

            float w = b.Name.Fit(), above = middle, tall = 1;
            if (halves)
            {
                // two side by side: each keeps to its half, a long name in two lines
                float room = 0.5f * size.x - 24;
                if (w > room && b.Name.Text.text.IndexOf('\n') < 0) b.Name.Text.text = Broken(b.Name.Text.text);
                if (b.Name.Text.text.IndexOf('\n') >= 0) (w, tall) = (HudKit.Measure(b.Name.Text, b.Name.Text.text).x, 2);
                if (w > room)
                {
                    b.Name.Text.fontSize *= room / w;
                    w = room;
                }

                float left = middle < 0.5f * size.x ? 0 : 0.5f * size.x;
                above = Mathf.Clamp(middle, left + 0.5f * w + 12, left + 0.5f * size.x - 0.5f * w - 12);
            }

            if (!two && portrait)
            {
                // to the left of what stands over the field; a long name takes two lines there
                // while the camera is still on its way there may be no room at all: the name must not shrink to nothing then, nor stay small
                float room = Mathf.Max(90, Mathf.Min(field - 0.5f * high.x, size.x - 12 - high.x) - 14 - 16);
                if (w > room && !GraphRoot.Instance.Rig.Flying && b.Name.Text.text.IndexOf('\n') < 0) b.Name.Text.text = Broken(b.Name.Text.text);
                if (b.Name.Text.text.IndexOf('\n') >= 0) (w, tall) = (HudKit.Measure(b.Name.Text, b.Name.Text.text).x, 2);
                float was = b.Name.Text.fontSize, now = Mathf.Min(28, was * room / Mathf.Max(1, w));
                if (Mathf.Abs(now - was) > 0.25f) b.Name.Text.fontSize = now;
                w = Mathf.Min(w * now / was, room);
                above = Mathf.Clamp(foot.x, 0.5f * w + 16, Mathf.Max(0.5f * w + 16, room + 16 - 0.5f * w));
            }

            float at = Mathf.Min(Top(t, two, portrait), size.y - (portrait ? 212 : 96)) + 16 * (tall - 1);
            // upright the name stays under the line that leads back
            if (portrait && FrontierWalk.RowAt != Vector2.zero) at = Mathf.Min(at, size.y - FrontierWalk.RowAt.y - 30 - 22 * tall);
            // a name of two lines must not push the odds down onto the crown: then it is set smaller and comes nearer to the line over it
            if (halves && tall > 1 && FrontierWalk.RowAt != Vector2.zero &&
                at - 16 * tall - High(b.Moat, 0.5f * size.x - 24) - 4 - High(b.High, 0.5f * size.x - 24) < On(t.Then.At + new Vector3(0, t.Made.Tall, 0)).y)
            {
                b.Name.Text.fontSize = Mathf.Min(b.Name.Text.fontSize, 24);
                w = Mathf.Min(HudKit.Measure(b.Name.Text, b.Name.Text.text).x, 0.5f * size.x - 24);
                at = Mathf.Min(Top(t, two, portrait) + 16 * (tall - 1), size.y - FrontierWalk.RowAt.y - 6 - 22 * tall);
            }

            // beside the buttons at the left, not over them
            if (!portrait && size.y - at + 50 > Asks - 12 && size.y - at - 22 < Asks + 84)
                above = Mathf.Max(above, from + 28 + 0.5f * Mathf.Max(w, HudKit.Measure(b.Moat.Text, b.Moat.Text.text).x));
            b.Name.Rect.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(above, at), new Vector2(w + 12, 44 * tall));
            float moat = Put(b.Moat, above, at - (portrait ? 16 : 22) * tall, halves ? 0.5f * size.x - 24 : 0);
            // and the largest of them under its own moat, not across it
            if (halves)
            {
                // where the name or the moat takes two lines the odds take one, or they would lie on the crown
                if (tall > 1 || b.Moat.Text.rectTransform.sizeDelta.y > 1.8f * b.Moat.Text.fontSize) b.High.Join(0.5f * size.x - 24);
                Put(b.High, above, Mathf.Min(over, moat - 4));
            }
            if (b.Today.Text.gameObject.activeSelf != pair) b.Today.Text.gameObject.SetActive(pair);
            float y = Mathf.Min(foot.y, feet.y) - (portrait ? 22 : 33);
            if (pair) Put(b.Today, foot.x, y);
            // the place of the odds stays free while a single future plays
            y = Put(b.Then, field, y) - 4;
            Put(b.Gone, field, y);
            if (!t.Person) y -= HudKit.Measure(b.Gone.Text, "Ag").y;
            y -= portrait ? 10 : 12;
            wears = new Vector2(!two && portrait ? 0.5f * size.x : middle, y);
            return portrait ? y + 10 : float.MaxValue;
        }

        /// <summary>A name in two lines, as even as its words allow.</summary>
        static string Broken(string name)
        {
            int best = -1;
            for (int i = name.IndexOf(' '); i >= 0; i = name.IndexOf(' ', i + 1))
            {
                if (best < 0 || Mathf.Abs(2 * i - name.Length) < Mathf.Abs(2 * best - name.Length)) best = i;
            }

            return best < 0 ? name : name.Substring(0, best) + "\n" + name.Substring(best + 1);
        }
    }

    /// <summary>
    /// Today and the four years ahead that were counted, in the place of the year line: what has not happened is loose dots that thin out. Drag
    /// it, click a year, or let it run from today once more.
    /// </summary>
    internal sealed class ChainFateRow
    {
        const int Dots = 30;

        public readonly RectTransform Rect;
        readonly RectTransform track, knob;
        readonly Image hit, playImage;
        readonly Image[] dots = new Image[Dots], marks;
        readonly FrontierWord play;
        readonly FrontierWord[] words;
        float width = 440;

        public ChainFateRow(RectTransform parent)
        {
            Rect = UiFactory.Rect(parent, "Years ahead");
            play = new FrontierWord(Rect, "Again", " ", 14, FrontierUi.Quiet, () => ChainFate.Start(ChainFate.Want > 0 ? ChainFate.Want : ChainFate.Last, 0.4f));
            playImage = FrontierUi.Picture(play.Rect, "Mark", FrontierMark.Play, FrontierUi.Plain, 14);
            track = UiFactory.Rect(Rect, "Track");
            hit = track.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            FrontierDrag drag = track.gameObject.AddComponent<FrontierDrag>();
            drag.Moved = Drag;
            // only of the years that were counted something can be said: let go it comes to rest at one of them
            drag.Ended = ChainFate.Rest;
            for (int i = 0; i < Dots; i++) dots[i] = FrontierUi.Picture(track, "Dot", FrontierMark.Disc, Color.white, 5);
            marks = new Image[ChainFate.Stops.Length];
            words = new FrontierWord[marks.Length];
            for (int i = 0; i < marks.Length; i++)
            {
                int year = ChainFate.Stops[i];
                marks[i] = FrontierUi.Picture(track, "Mark", FrontierMark.Disc, FrontierUi.Bright, 6);
                words[i] = new FrontierWord(Rect, "Year", year == 0 ? "Today" : year == ChainFate.Last ? year + " years" : year.ToString(), FrontierUi.Small, FrontierUi.Quiet, () => ChainFate.Look(year));
            }

            knob = FrontierUi.Picture(track, "Knob", FrontierMark.Disc, FrontierUi.Bright, 16).rectTransform;
            LabelSystem.KeepClear(Rect);
        }

        float X(float years) => years / ChainFate.Last * width;

        void Drag(Vector2 screen, Camera cam)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, cam, out Vector2 at)) return;
            float years = Mathf.Clamp01((at.x - track.rect.xMin) / width) * ChainFate.Last;
            // near a year that was counted it lands on it
            int near = ChainFate.Nearest(years);
            ChainFate.Pull(Mathf.Abs(near - years) < 0.35f ? near : years);
        }

        public void Layout(Vector2 size, bool portrait, float safeBottom)
        {
            width = portrait ? size.x - 2 * HudKit.PortraitMargin - 118 : 440;
            Rect.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(portrait ? -3 : 0, portrait ? safeBottom + 6 : 8), new Vector2(width + 128, 40));
            const float y = 12;
            HudKit.PlaceTopLeft(play.Rect, 0, y - 15, new Vector2(30, 30));
            playImage.rectTransform.anchoredPosition = Vector2.zero;
            HudKit.PlaceTopLeft(track, 72, y - 14, new Vector2(width, 28));
            hit.raycastPadding = portrait ? new Vector4(-20, -4, -20, -4) : new Vector4(-12, 0, -12, 0);
            for (int i = 0; i < Dots; i++)
            {
                float k = (i + 0.7f) / Dots;
                dots[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(k * width, (FrontierLand.Hash(i, 5, 9) - 0.5f) * 15f * k), Vector2.one * Mathf.Lerp(4.5f, 3.2f, k));
            }

            for (int i = 0; i < marks.Length; i++)
            {
                float x = X(ChainFate.Stops[i]), w = words[i].Fit();
                marks[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), new Vector2(6, 6));
                HudKit.PlaceTopLeft(words[i].Rect, 72 + x - w * 0.5f - 6, y + 2, words[i].Rect.sizeDelta);
                words[i].Reach = portrait ? 6 : 0;
            }
        }

        public void Tick(float dt)
        {
            float x = X(ChainFate.Years);
            knob.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(x, 0), knob.sizeDelta);
            for (int i = 0; i < Dots; i++)
            {
                float k = (i + 0.7f) / Dots;
                Color c = Color.white;
                c.a = k * width <= x ? 1 - 0.35f * k : Mathf.Lerp(0.50f, 0.22f, k);
                if (dots[i].color != c) dots[i].color = c;
            }

            int now = ChainFate.Nearest(ChainFate.Want);
            for (int i = 0; i < words.Length; i++)
            {
                words[i].Rest = ChainFate.Stops[i] == now ? FrontierUi.Bright : FrontierUi.Quiet;
                words[i].Tick(dt);
            }

            play.Tick(dt);
            playImage.color = play.Text.color;
        }
    }
}
