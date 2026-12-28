using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;

namespace Why.UI
{
    using Lens = Why.Frontier.Lens;

    /// <summary>
    /// Five words, five questions: which light falls on the land. The chosen word is bright and underlined, and its
    /// question stands above; the pointer over another word shows what that one would ask. Keys 1 to 5. Right of them the one
    /// white button, always the viewer's next step: "Place me", then "Go to me", and from there "My ways up" and back.
    /// </summary>
    internal sealed class FrontierLensBar
    {
        const float WordSize = 18f, Gap = 30f, MarkSide = 11f;

        /// <summary>From how far off the button looks at the viewer's own figure, and from how far off their ways up can be seen.</summary>
        const float AtMe = 0.0022f, AtWays = 0.8f;

        /// <summary>What the white button does next.</summary>
        enum Step
        {
            Place,
            Go,
            Ways,
            River
        }

        static readonly string[] Steps = { "Place me", "Go to me", "My ways up", "My river" };

        static readonly (string word, string question, Color color, FrontierMark mark)[] Lenses =
        {
            ("People", "Where does everyone stand?", FrontierLaw.People, FrontierMark.Disc),
            ("Money", "Where does each dollar go?", FrontierLaw.People, FrontierMark.Disc),
            ("Power", "Who holds power?", FrontierLaw.State, FrontierMark.Disc),
            ("Attention", "Who is watched?", FrontierLaw.Attention, FrontierMark.Disc),
            ("Future", "What can happen next?", FrontierLaw.People, FrontierMark.Grain)
        };

        readonly RectTransform bar, underline, place;
        readonly Image shade, underlineImage, placeFill;
        readonly FrontierWord[] words = new FrontierWord[5];
        readonly Image[] marks = new Image[5];
        readonly TextMeshProUGUI question, placeText;
        readonly UiFade barFade, placeFade;
        int asked = -1;
        string asks;
        float asking, lineX, lineW, placeLit, lifted;

        /// <summary>From the first question's mark to the last one's end.</summary>
        public static float Wide { get; private set; }
        bool placeHovered;
        Step step;

        public FrontierLensBar(RectTransform parent, RectTransform shades)
        {
            shade = FrontierUi.FootShade(shades);
            bar = UiFactory.Rect(parent, "Lenses");
            question = FrontierUi.Bare(HudKit.Line(bar, "Question", "", 17, FrontierUi.Plain, FontStyles.Normal, TextAlignmentOptions.Left));
            for (int i = 0; i < words.Length; i++)
            {
                Lens lens = (Lens)i;
                words[i] = new FrontierWord(bar, Lenses[i].word, Lenses[i].word, WordSize, FrontierUi.Quiet, () => FrontierState.Ask(lens));
                marks[i] = FrontierUi.Picture(bar, "Mark " + i, Lenses[i].mark, Lenses[i].color, MarkSide);
            }

            underlineImage = UiFactory.Rect(bar, "Chosen").gameObject.AddComponent<Image>();
            underlineImage.raycastTarget = false;
            underline = underlineImage.rectTransform;

            Button button = HudKit.Button(parent, "Place me", Steps[0], 17, Press);
            place = (RectTransform)button.transform;
            placeFill = (Image)button.targetGraphic;
            placeFill.pixelsPerUnitMultiplier = 0.75f;
            button.transition = Selectable.Transition.None;
            placeText = button.GetComponentInChildren<TextMeshProUGUI>();
            placeText.fontStyle = FontStyles.Bold;
            placeText.characterSpacing = -4;
            FrontierUi.Clickable(button.gameObject, on => placeHovered = on);
            LabelSystem.KeepClear(bar);
            LabelSystem.KeepClear(question.rectTransform);      // over the levers of power it stands above the bar
            LabelSystem.KeepClear(place);
            barFade = new UiFade(bar.gameObject, 1, 4, true);
            placeFade = new UiFade(place.gameObject, 1, 4, true);
        }

        public void Listen() => asked = -1;

        /// <summary>What a word asks in the mode one is in; null where that mode has a row of words of its own.</summary>
        internal static string Asks(int lens) => FrontierMode.Now == Mode.Where ? Lenses[lens].question : FrontierMode.Words[(int)FrontierMode.Now]?.Questions?[lens];

        /// <summary>Placed and seen from afar, the viewer wants to come to themselves; standing there, to see where they could go.</summary>
        static Step Next()
        {
            // where one asks why the viewer has a place too: in the river of money
            if (FrontierMode.Now == Mode.Why && PersonRoot.Stage != null) return FrontierYou.Zone < 0 || PersonRoot.Mine ? Step.Place : Step.River;
            Pick you = FrontierState.You;
            if (you == null) return Step.Place;
            float d = FrontierRoot.Distance;
            return d < 0.02f && (you.World - FrontierRoot.ToWorld(FrontierRoot.Focus)).magnitude < 1.5f * d ? Step.Ways : Step.Go;
        }

        void Press()
        {
            Pick you = FrontierState.You;
            switch (Next())
            {
                case Step.Place:
                    FrontierState.Placing = !FrontierState.Placing;
                    break;
                case Step.River:
                    PersonRoot.ToMine();
                    break;
                case Step.Go:
                    // the part that draws a person flies there when they are picked; picked already, the flight is ours. An open panel
                    // stays: closed before anything was set, it takes the viewer off the land again
                    FrontierPlaces.Go(you.World, AtMe);
                    FrontierState.Picked = you;
                    break;
                default:
                    FrontierState.Placing = true;
                    // the panel takes the right side, on a phone the lower half: the figure stands in the middle of the rest
                    CameraRig rig = GraphRoot.Instance.Rig;
                    CameraPose pose = rig.Pose;
                    pose.Distance = AtWays;
                    pose.Pitch = 30;
                    pose.Yaw = 0;
                    float unit = LabelSystem.UiScale / FrontierRoot.PixelsAtOne;
                    pose.Target = you.World + (ScreenLayout.IsPortrait ? Vector3.zero : Vector3.right * (200 * unit * AtWays));
                    if (ScreenLayout.IsPortrait) pose.Target = FrontierPlaces.Lift(rig, pose, you.World, 120 * unit);
                    FrontierPlaces.Go(pose.Target, AtWays, 1.8f, pose.Pitch, pose.Yaw);
                    break;
            }
        }

        public void Keys(Keyboard kb)
        {
            if (Asks(0) == null) return;
            if (kb.digit1Key.wasPressedThisFrame || kb.numpad1Key.wasPressedThisFrame) FrontierState.Ask(Lens.People);
            else if (kb.digit2Key.wasPressedThisFrame || kb.numpad2Key.wasPressedThisFrame) FrontierState.Ask(Lens.Money);
            else if (kb.digit3Key.wasPressedThisFrame || kb.numpad3Key.wasPressedThisFrame) FrontierState.Ask(Lens.Power);
            else if (kb.digit4Key.wasPressedThisFrame || kb.numpad4Key.wasPressedThisFrame) FrontierState.Ask(Lens.Attention);
            else if (kb.digit5Key.wasPressedThisFrame || kb.numpad5Key.wasPressedThisFrame) FrontierState.Ask(Lens.Future);
        }

        public void Layout(Vector2 size, bool portrait, float safeBottom)
        {
            float gap = Gap, mark = portrait ? 14 : 18, letters = 0;
            foreach (FrontierWord w in words)
            {
                w.Text.fontSize = portrait ? 16 : WordSize;
                w.Reach = portrait ? 9 : 4;
                letters += mark + w.Fit();
            }

            // a phone gives them its whole width
            if (portrait) gap = Mathf.Max(8, (size.x - 2 * HudKit.PortraitMargin - letters) / (words.Length - 1));
            float width = letters + gap * (words.Length - 1);

            const float height = 66;
            float bottom = portrait ? safeBottom + 56 : 48;
            Wide = width;
            bar.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, bottom), new Vector2(width, height));
            float x = 0;
            for (int i = 0; i < words.Length; i++)
            {
                HudKit.PlaceTopLeft(marks[i].rectTransform, x, 46 - MarkSide * 0.5f, new Vector2(MarkSide, MarkSide));
                x = words[i].Place(x + mark, 46) + gap;
            }

            // the question over the words; on a phone it shares its row with the button
            question.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, portrait ? 6 : 0), new Vector2(320, 24));
            if (portrait) place.Place(new Vector2(1, 0), new Vector2(1, 0), new Vector2(-HudKit.PortraitMargin, bottom + height - 24), Pill());
            else place.Place(new Vector2(0.5f, 0), new Vector2(0, 0.5f), new Vector2(width * 0.5f + 44, bottom + height - 46), Pill());
            // higher where the legend stands over the questions (FrontierReadout.Layout)
            shade.rectTransform.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(size.x, portrait ? 300 : size.x < 1640 ? 330 : 210));
            lineW = 0;
            if (asked >= 0) Over(asked);
        }

        /// <summary>The button is as wide as its words.</summary>
        Vector2 Pill()
        {
            bool portrait = ScreenLayout.IsPortrait;
            return new Vector2(HudKit.Measure(placeText, placeText.text).x + (portrait ? 26 : 40), portrait ? 34 : 38);
        }

        /// <summary>The question begins where its word begins, but never runs past the last word; on a phone it keeps to the left.</summary>
        void Over(int i)
        {
            if (ScreenLayout.IsPortrait) return;
            float w = HudKit.Measure(question, question.text).x;
            float x = Mathf.Min(marks[i].rectTransform.anchoredPosition.x, bar.sizeDelta.x - w);
            question.rectTransform.Place(new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, lifted), new Vector2(w, 24));
        }

        public void Tick(float dt)
        {
            // -1: the picture answers none of the five, and no word is lit
            int chosen = FrontierMode.Now == Mode.Why && ChainFolkLayer.Unasked ? -1 : (int)FrontierState.Lens, shown = chosen;
            bool here = Asks(0) != null;
            barFade.Show(here);
            barFade.Tick(dt);
            placeFade.Show(here && !FrontierWalk.Running);
            placeFade.Tick(dt);
            shade.enabled = !(FrontierMode.Now == Mode.Next && NextState.Away); // the next year's lanes reach the foot
            if (barFade.Alpha <= 0) return;
            for (int i = 0; i < words.Length; i++)
            {
                if (words[i].Hovered) shown = i;
                bool on = i == chosen;
                words[i].Rest = on ? FrontierUi.Bright : FrontierUi.Quiet;
                words[i].Tick(dt);
                Color c = Lenses[i].color;
                c.a = on || words[i].Hovered ? 1 : 0.7f;
                if (marks[i].color != c) marks[i].color = c;
            }

            // the question under the pointer, else the one being asked
            string now = shown < 0 ? null : Asks(shown);
            if (now != null && (shown != asked || now != asks))
            {
                asking = asked < 0 ? 0 : Mathf.MoveTowards(asking, 0, dt * 9);
                if (asking <= 0)
                {
                    asked = shown;
                    asks = now;
                    question.text = now;
                    Over(shown);
                }
            }
            else asking = Mathf.MoveTowards(asking, shown < 0 ? 0 : 1, dt * (shown < 0 ? 9 : 5));

            // over the levers of power
            float lift = FrontierLeverRow.High * Mathf.SmoothStep(0, 1, FrontierLeverRow.Up);
            if (lift != lifted)
            {
                lifted = lift;
                if (asked >= 0) Over(asked);
            }

            question.color = shown == chosen ? FrontierUi.Bright : FrontierUi.Quiet;
            question.alpha = asking;

            // the line glides to the chosen word; where there is none, the next one is underlined where it stands
            if (underlineImage.enabled != chosen >= 0) underlineImage.enabled = chosen >= 0;
            if (chosen < 0) lineW = 0;
            else
            {
                float x = words[chosen].Rect.anchoredPosition.x + 6, w = words[chosen].Rect.sizeDelta.x - 12, k = 1 - Mathf.Exp(-14 * dt);
                if (lineW <= 0)
                {
                    lineX = x;
                    lineW = w;
                }

                // and lies still once it is there: a canvas is built again for the smallest move
                bool there = Mathf.Abs(x - lineX) + Mathf.Abs(w - lineW) < 0.2f;
                lineX = there ? x : Mathf.Lerp(lineX, x, k);
                lineW = there ? w : Mathf.Lerp(lineW, w, k);
                HudKit.PlaceTopLeft(underline, lineX, 61, new Vector2(lineW, 2));
                underlineImage.color = there ? Lenses[chosen].color : Color.Lerp(underlineImage.color, Lenses[chosen].color, k);
            }

            Step next = Next();
            if (next != step)
            {
                step = next;
                placeText.text = Steps[(int)step];
                place.sizeDelta = Pill();
            }

            // while the panel it opened waits for the first number the button steps back
            placeLit = Mathf.MoveTowards(placeLit, FrontierState.Placing && step == Step.Place ? 0 : placeHovered ? 1 : 0.86f, dt * 5);
            placeFill.color = Color.Lerp(new Color(1, 1, 1, 0.14f), Color.white, placeLit);
            placeText.color = Color.Lerp(FrontierUi.Plain, GraphStyle.Background, Mathf.InverseLerp(0.3f, 0.6f, placeLit));
        }
    }
}
