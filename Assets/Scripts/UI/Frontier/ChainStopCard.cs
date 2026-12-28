using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    /// <summary>
    /// What one may ask of any thing while something has stopped. Under the pointer: how much of it is left. After a click a small card
    /// beside it, on no name: on what it stands that has stopped, how long its stock lasts, and one button that stops this instead. The
    /// picture and the card say how much in words; behind "more" stand the numbers, with how far the rule was right on real stops. On a
    /// screen held upright the card stands at the foot of the tree, over all rows.
    /// </summary>
    public sealed class ChainStopCard : GraphModule
    {
        /// <summary>Under the interface: its cards and its search lie over this.</summary>
        const int SortingOrder = 41;

        /// <summary>How wide its lines may be, the room round them, how high the button is, and how high the rows at the foot of a wide screen.</summary>
        const float Wide = 264, Unfolded = 330, Edge = 16, Press = 44, Rows = 124;

        const float TitleSize = 18, Size = 15;

        public override int Order => 79;

        GraphRoot root;
        Canvas canvas;
        RectTransform card, button, pointer;
        TextMeshProUGUI title, left, why, numbers, pointed;
        FrontierWord more;
        bool unfolded;
        int hundred;
        Image rim;
        UiFade cardFade, pointerFade;
        ChainNet.Node told, hovered;
        ChainStory of;
        Vector2 size, off, pointerSize;
        float nameWide;
        int layout, days = -1;
        bool placed;
        readonly List<(LabelSpec spec, Rect letters, float em)> names = new List<(LabelSpec, Rect, float)>();

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("What fell, and why", SortingOrder, transform);
            card = HudKit.FramedPanel(canvas.transform, "Card", 0.94f, true);
            title = Text(card, "Name", TitleSize, FrontierUi.Bright);
            left = Text(card, "Left", Size + 1, FrontierUi.Bright);
            why = Text(card, "Why", Size, FrontierUi.Plain);
            why.lineSpacing = 4;
            button = (RectTransform)HudKit.Button(card, "Instead", "What if this stops instead?", Size + 1, Instead).transform;
            rim = button.GetComponent<Image>();
            FrontierUi.Clickable(button.gameObject);
            more = new FrontierWord(card, "More", "more", Size, FrontierUi.Quiet, Unfold) { Reach = 8 };
            numbers = Text(card, "Numbers", Size - 0.5f, FrontierUi.Quiet);
            numbers.lineSpacing = 4;
            LabelSystem.KeepClear(card);
            cardFade = new UiFade(card.gameObject, 0, 7, true);

            pointer = UiFactory.Rect(FrontierUi.Sheet(canvas.transform, "Pointer"), "What is left");
            FrontierUi.Patch(pointer).rectTransform.Fill(-26, -14, -26, -34);
            pointed = Text(pointer, "Words", Size, FrontierUi.Plain);
            pointed.rectTransform.Fill();
            pointerFade = new UiFade(pointer.gameObject, 0, 9, false);
        }

        static TextMeshProUGUI Text(Transform parent, string name, float size, Color color)
        {
            TextMeshProUGUI t = FrontierUi.Bare(HudKit.Line(parent, name, "", size, color));
            t.textWrappingMode = TextWrappingModes.Normal;
            return t;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            told = hovered = null;
            of = null;
            layout = days = -1;
            unfolded = false;
            cardFade.Snap(0);
            pointerFade.Snap(0);
        }

        static bool Here => ChainState.Net != null && ChainState.Shock != null && !ChainState.Returning && FrontierHud.Shown && FrontierMode.Now == Mode.Why && ChainRoot.Shown > 0.9f && ChainForm.Now != null;

        void Instead()
        {
            if (told != null && ChainState.Shock != null) ChainState.Stop(told);
        }

        void LateUpdate()
        {
            float dt = GraphTime.Delta;
            bool here = Here;
            ChainNet.Node now = here ? ChainState.Picked : null;
            // a card that has gone is forgotten: the next one comes folded
            if (now == null && cardFade.Alpha <= 0) told = null;
            if (now != null && (now != told || of != ChainState.Story || layout != ScreenLayout.Version))
            {
                if (now != told || of != ChainState.Story) unfolded = false;
                told = now;
                of = ChainState.Story;
                layout = ScreenLayout.Version;
                days = -1;
                placed = false;
                cardFade.Snap(0);
            }

            // the camera first comes to rest, for the card looks for its place on the screen
            bool rests = here && !root.Rig.Flying && !ChainForm.Now.Busy && ChainState.Settled01 >= 1;
            if (now != null && rests) Say();
            cardFade.Show(now != null && placed);
            cardFade.Tick(dt);
            if (cardFade.Alpha > 0 && told != null && placed) Stand();
            more.Tick(dt);
            Point(here, dt);
        }

        /// <summary>The words, new whenever a number in them is; and with the first of them the place.</summary>
        void Say()
        {
            float since = ChainState.Months;
            int day = Mathf.RoundToInt(10 * since);
            if (day == days && placed) return;
            days = day;
            string is_ = ChainWords.Titled(of.Under(told, ChainState.Left(told.Index), since, out int of100)), because = of.Why(told, since), counted = unfolded ? Counted(of100) : "";
            if (placed && left.text == is_ && why.text == because && numbers.text == counted) return;
            hundred = of100;
            title.text = ChainWords.Label(told);
            left.text = is_;
            why.text = because;
            numbers.text = counted;
            Lay();
            if (!placed) Place();
            placed = true;
        }

        /// <summary>What the word stands for, how much of all work is lost, and how far such numbers are to be believed.</summary>
        string Counted(int of100) =>
            (of100 < 0 ? "" : (of100 == 0 ? "Less than \u2248 1" : "\u2248 " + of100) + " of 100 left\n") + ChainWords.Lost(ChainState.Fallen / of.Whole, of.Scale) + "\n" + ChainWords.StopsTried();

        /// <summary>The numbers, or no more of them. The card grows downward, on a tall screen upward, and what stood stays where it is.</summary>
        void Unfold()
        {
            unfolded = !unfolded;
            numbers.text = unfolded ? Counted(hundred) : "";
            float high = size.y;
            Lay();
            off.y -= 0.5f * (size.y - high);
        }

        void Lay()
        {
            bool upright = ScreenLayout.IsPortrait, asks = !of.Stopped(told) || of.Middle.Count > 1;
            float wide = upright ? UiFactory.CanvasSize.x - 2 * HudKit.PortraitMargin - 2 * Edge : Wide;
            Vector2 a = HudKit.Measure(title, title.text, wide), b = HudKit.Measure(left, left.text, wide), c = upright ? HudKit.Measure(why, why.text, wide) : FrontierUi.Balanced(why, wide);
            if (!upright) wide = Mathf.Max(a.x, b.x, c.x, asks ? 236 : 0, unfolded ? Unfolded : 0);
            float y = Edge - 3;
            HudKit.PlaceTopLeft(title.rectTransform, Edge, y, new Vector2(wide, a.y));
            y += a.y + 1;
            HudKit.PlaceTopLeft(left.rectTransform, Edge, y, new Vector2(wide, b.y));
            y += b.y + 7;
            // the reason keeps its lines when the numbers make the card broader
            HudKit.PlaceTopLeft(why.rectTransform, Edge, y, new Vector2(upright ? wide : c.x + 1, c.y));
            y += c.y + 12;
            button.gameObject.SetActive(asks);
            if (asks)
            {
                HudKit.PlaceTopLeft(button, Edge - 4, y, new Vector2(wide + 8, Press));
                y += Press + 6;
            }

            more.Text.text = unfolded ? "less" : "more";
            more.Place(Edge, y + 9);
            y += 26;
            numbers.gameObject.SetActive(unfolded);
            if (unfolded)
            {
                Vector2 d = HudKit.Measure(numbers, numbers.text, wide);
                HudKit.PlaceTopLeft(numbers.rectTransform, Edge, y, new Vector2(wide, d.y));
                y += d.y + 10;
            }

            size = new Vector2(wide + 2 * Edge, y);
        }

        /// <summary>Beside its crown, on no name, and on as few leaves as can be, seen from where the camera is now.</summary>
        void Place()
        {
            off = Vector2.zero;
            if (ScreenLayout.IsPortrait) return;
            ChainNet net = ChainState.Net;
            ChainForm form = ChainForm.Now;
            ChainSpots places = new ChainSpots(net, root.Rig.Pose, ChainRoot.Free);
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && ChainTreeLaw.Leaves(n) > 0) places.Thing(n, form.Of(n), n == told ? ChainSpots.Told : of.Named.Contains(n) ? 24 : 6);
            }

            float scale = Mathf.Max(0.1f, ScreenLayout.LabelScale);
            names.Clear();
            root.Labels.Shown(names);
            foreach ((LabelSpec _, Rect r, float _) in names) places.Keep((r.center - 0.5f * new Vector2(ScreenLayout.Width, ScreenLayout.Height)) / scale, 0.5f * r.size / scale + new Vector2(6, 4));
            Vector2 letters = 0.5f * canvas.scaleFactor / scale * size;
            (Vector2 at, Vector2 half) = places.Of(told.Index);
            if (half.x <= 0) (at, half) = (places.On(form.Of(told).At), new Vector2(10, 10));
            off = (at - places.On(form.Of(told).At) + places.For(at, half, letters, false, told.Index)[0].From(half, letters)) * scale / canvas.scaleFactor;
        }

        void Stand()
        {
            if (ScreenLayout.IsPortrait)
            {
                card.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, Mathf.Round(ChainRoot.Free.yMin * UiFactory.CanvasSize.y)), size);
                return;
            }

            // it goes with its thing, and never over the edge
            Vector2 screen = UiFactory.CanvasSize, at = (Vector2)root.Rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(ChainForm.Now.Of(told).At)) / canvas.scaleFactor + off;
            at.x = Mathf.Clamp(at.x, 0.5f * size.x + HudKit.Margin, screen.x - 0.5f * size.x - HudKit.Margin);
            at.y = Mathf.Clamp(at.y, 0.5f * size.y + Rows, screen.y - 0.5f * size.y - HudKit.Margin - Press);
            card.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round(at.x), Mathf.Round(at.y)), size);
        }

        /// <summary>Under the name the interface writes at the pointer: how much is left, and by what it fell.</summary>
        void Point(bool here, float dt)
        {
            Pick on = here && !PointerInput.Pressed ? FrontierPicks.Hovered : null;
            ChainNet.Node n = on?.Data as ChainNet.Node;
            if (n == ChainState.Picked) n = null;
            if (n != null)
            {
                string says = ChainState.Story.Beside(n, ChainState.Left(n.Index), ChainState.Months);
                if (n != hovered || pointed.text != says)
                {
                    hovered = n;
                    pointed.text = says;
                    pointed.fontSize = Size + 1;
                    nameWide = HudKit.Measure(pointed, on.Name).x;
                    pointed.fontSize = Size;
                    pointerSize = FrontierUi.Balanced(pointed, 260);
                    pointerSize.x = Mathf.Max(pointerSize.x, nameWide);
                }
            }

            pointerFade.Show(n != null);
            pointerFade.Tick(dt);
            if (pointerFade.Alpha <= 0) return;
            float right = UiFactory.CanvasSize.x - HudKit.Gap;
            Vector2 at = PointerInput.Position / Mathf.Max(1e-4f, canvas.scaleFactor);
            float x = Mathf.Min(at.x + 20 + nameWide > right ? at.x - 14 - nameWide : at.x + 20, right - pointerSize.x);
            pointer.Place(Vector2.zero, new Vector2(0, 1), new Vector2(Mathf.Round(x), Mathf.Round(at.y - 7)), pointerSize);
        }
    }
}
