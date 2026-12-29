using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The words of "Six months" (<see cref="MonthsLayer"/>): those that stand over places of the picture, and the row of its groups over the
    /// row of "What next". A name lights what it names and opens it. A click on the dark or Escape, with no card open, goes back to the glance.
    /// Another picture that speaks in the same way (<see cref="ITold"/>) has a bar that only says whose words it writes.
    /// </summary>
    public class MonthsBar : GraphModule
    {
        /// <summary>The picture whose words these are; null while there is none.</summary>
        internal virtual ITold Told => MonthsLayer.Now;

        /// <summary>What it is called.</summary>
        internal virtual string Called => "Six months";

        /// <summary>Beside the bar of "What next", under the frontier's cards and search.</summary>
        const int SortingOrder = 41;

        const float WordSize = 18, Gap = 28;

        /// <summary>After the bar of What next.</summary>
        public override int Order => 78;

        /// <summary>A word on the screen, and how strongly it is there.</summary>
        sealed class Shown
        {
            public FrontierWord Word;
            public CanvasGroup Group;
            public float Alpha = -1;
        }

        GraphRoot root;
        Canvas canvas;
        RectTransform groups, underline, sheet;
        UiFade fade, rowFade;
        Shown tip;
        readonly List<FrontierWord> words = new List<FrontierWord>();
        readonly List<Shown> says = new List<Shown>();
        int layout = -1, version = -1, tips = -1, used;
        float lineW, lineX, lineY, extra = -1;
        Matrix4x4 seen;
        bool hadCard, down;
        Vector2 pressed;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas(Called, SortingOrder, transform);
            RectTransform content = UiFactory.Rect(canvas.transform, "Content").Fill();
            sheet = FrontierUi.Sheet(content, "Words");
            sheet.gameObject.AddComponent<GraphicRaycaster>();
            groups = UiFactory.Rect(content, "Groups");
            Image under = UiFactory.Rect(groups, "Chosen").gameObject.AddComponent<Image>();
            under.raycastTarget = false;
            under.color = FrontierUi.Bright;
            underline = under.rectTransform;
            LabelSystem.KeepClear(groups);
            fade = new UiFade(content.gameObject, 0, 6, true);
            rowFade = new UiFade(groups.gameObject, 1, 6, true);
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            foreach (FrontierWord w in words) Destroy(w.Rect.gameObject);
            words.Clear();
            layout = version = tips = -1;
            ITold months = Told;
            if (months == null) return;
            // a text is measured only once it has been active
            fade.Snap(1);
            for (int i = 0; i < months.Groups.Length; i++)
            {
                int k = i;
                words.Add(new FrontierWord(groups, months.Groups[i], months.Groups[i], WordSize, FrontierUi.Quiet, () => Told?.Choose(k)));
            }

            fade.Snap(0);
        }

        /// <summary>The picture has the screen: not beside the clock, not under the tour.</summary>
        bool Here => Told != null && Told.Open && FrontierHud.Shown && FrontierRoot.Here && FrontierMode.Now == Mode.Next && !root.TourActive;

        void Update()
        {
            ITold months = Told;
            if (months == null || !months.Open || !Here || HudKit.TypingInField())
            {
                down = false;
                return;
            }

            Keyboard kb = Keyboard.current;
            // with a card open Escape and the click close the card (FrontierPointer), and that is all they do
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !hadCard) months.Choose(0);
            Mouse mouse = Mouse.current;
            if (mouse == null) return;
            Vector2 at = mouse.position.ReadValue();
            if (mouse.leftButton.wasPressedThisFrame)
            {
                down = !HudKit.PointerOverUi() && !hadCard;
                pressed = at;
            }

            if (!mouse.leftButton.wasReleasedThisFrame || !down) return;
            down = false;
            if (FrontierPicks.Hovered == null && !HudKit.PointerOverUi() && (at - pressed).magnitude <= 6 * LabelSystem.UiScale) months.Choose(0);
        }

        void LateUpdate()
        {
            if (fade == null) return;
            float dt = GraphTime.Delta;
            bool here = Here;
            ITold months = Told;
            fade.Speed = here ? 6 : 9;
            fade.Show(here && months.Appear > 0.5f);
            fade.Tick(dt);
            hadCard = FrontierState.Picked != null || LawDesk.Shown != null;
            if (months == null) return;
            if (!here) months.Pointed = -1;
            if (fade.Alpha <= 0 && !fade.Shown) return;

            if (layout != ScreenLayout.Version || extra != NextBar.RowExtra)
            {
                layout = ScreenLayout.Version;
                extra = NextBar.RowExtra;
                Layout();
                version = -1;
            }

            if (version != months.Version)
            {
                version = months.Version;
                used = months.Says.Count;
                for (int i = 0; i < Mathf.Max(says.Count, used); i++) Write(i < says.Count ? says[i] : Another(), i < used ? months.Says[i] : default);
                seen = Matrix4x4.zero;
            }

            if (tips != months.Tips)
            {
                tips = months.Tips;
                tip ??= Make("Tip");
                Write(tip, months.Tip);
                seen = Matrix4x4.zero;
            }

            // on a phone the card comes up over the row
            rowFade.Show(!hadCard || !ScreenLayout.IsPortrait);
            rowFade.Tick(dt);
            Groups(months, dt);
            Places(months);
            Lights(months, dt);
        }

        Shown Another()
        {
            Shown s = Make("Word");
            says.Add(s);
            return s;
        }

        Shown Make(string name)
        {
            FrontierWord w = new FrontierWord(sheet, name, "Word", 16, FrontierUi.Plain, null);
            return new Shown { Word = w, Group = w.Rect.gameObject.AddComponent<CanvasGroup>() };
        }

        /// <summary>Says something with a word; a word with nothing to say is not there.</summary>
        static void Write(Shown s, MonthsLayer.Say say)
        {
            GameObject go = s.Word.Rect.gameObject;
            bool on = !string.IsNullOrEmpty(say.Text);
            if (go.activeSelf != on) go.SetActive(on);
            s.Alpha = -1;
            if (!on)
            {
                if (s.Word.Act != null) s.Word.Act = null;
                return;
            }

            TextMeshProUGUI t = s.Word.Text;
            t.textWrappingMode = say.Wrap > 0 ? TextWrappingModes.Normal : TextWrappingModes.NoWrap;
            t.fontSize = say.Size;
            t.alignment = say.Align;
            t.lineSpacing = -4;
            t.text = say.Text;
            t.color = s.Word.Rest = say.Tone;
            t.margin = Vector4.zero;
            s.Word.Act = say.Act;
            s.Word.Reach = ScreenLayout.IsPortrait ? 1 : 5;
            Vector2 size = say.Wrap > 0 ? FrontierUi.Balanced(t, say.Wrap) : HudKit.Measure(t, say.Text);
            if (say.Room.x > 0)
            {
                // the letters keep their width; what is over is target
                t.margin = new Vector4(0, 0, Mathf.Max(0, say.Room.x - say.Wrap), 0);
                size = say.Room;
            }

            s.Word.Rect.sizeDelta = size;
        }

        /// <summary>The groups over the row of "What next": where the other pictures have theirs; on a phone in two lines.</summary>
        void Layout()
        {
            Vector2 size = UiFactory.CanvasSize;
            bool tall = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float _);
            float foot = tall ? bottom + 108 + extra : 100, step = tall ? 27 : 0;
            int rows = tall ? 2 : 1, each = (words.Count + rows - 1) / rows;
            groups.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, foot), new Vector2(size.x, 30 + step));
            for (int r = 0; r < rows; r++)
            {
                float letters = 0;
                int from = r * each, to = Mathf.Min(words.Count, from + each);
                for (int i = from; i < to; i++)
                {
                    words[i].Text.fontSize = tall ? 14 : WordSize;
                    words[i].Reach = tall ? 6 : 4;
                    letters += words[i].Fit();
                }

                float gap = tall ? Mathf.Clamp((size.x - 28 - letters) / Mathf.Max(1, to - from - 1), 2, 34) : Gap;
                float x = 0.5f * (size.x - letters - gap * (to - from - 1));
                for (int i = from; i < to; i++) x = words[i].Place(x, 15 + r * step) + gap;
            }

            lineW = 0;
        }

        void Groups(ITold months, float dt)
        {
            for (int i = 0; i < words.Count; i++)
            {
                words[i].Rest = i == months.Lit ? FrontierUi.Bright : FrontierUi.Quiet;
                words[i].Tick(dt);
            }

            if (months.Lit >= words.Count) return;
            RectTransform at = words[months.Lit].Rect;
            float x = at.anchoredPosition.x + 6, w = at.sizeDelta.x - 12, y = 13 - at.anchoredPosition.y + 2, k = 1 - Mathf.Exp(-14 * dt);
            // from one line of the row to the other it does not slide
            bool there = lineW <= 0 || y != lineY || Mathf.Abs(x - lineX) + Mathf.Abs(w - lineW) < 0.2f;
            if (there && x == lineX && w == lineW && y == lineY) return;
            lineX = there ? x : Mathf.Lerp(lineX, x, k);
            lineW = there ? w : Mathf.Lerp(lineW, w, k);
            lineY = y;
            HudKit.PlaceTopLeft(underline, lineX, y + 11, new Vector2(lineW, 2));
        }

        /// <summary>The words of the picture stand where the eye sees their places.</summary>
        void Places(ITold months)
        {
            Camera cam = root.Rig.Cam;
            if (cam == null) return;
            Matrix4x4 sees = cam.projectionMatrix * cam.worldToCameraMatrix;
            if (sees == seen) return;
            seen = sees;
            for (int i = 0; i < used; i++) Place(says[i], months.Says[i]);
            if (tip != null && months.Tip.Text != null) Place(tip, months.Tip);

            void Place(Shown s, in MonthsLayer.Say say)
            {
                float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
                Vector3 p = cam.WorldToScreenPoint(months.World(say.At));
                RectTransform r = s.Word.Rect;
                r.anchorMin = r.anchorMax = Vector2.zero;
                r.pivot = say.Pivot;
                // whole pixels, or the letters swim
                r.anchoredPosition = new Vector2(Mathf.Round(p.x), Mathf.Round(p.y)) / scale;
            }
        }

        /// <summary>Each word as strong as what it belongs to; what the pointer rests on by its name.</summary>
        void Lights(ITold months, float dt)
        {
            int pointed = -1, hot = months.Hot;
            bool tipped = months.Tip.Text != null;
            float comes = Mathf.Clamp01((months.Clock - 0.55f) / 0.4f) * Mathf.Clamp01(months.Shown);
            for (int i = 0; i < used; i++)
            {
                MonthsLayer.Say say = months.Says[i];
                FrontierWord w = says[i].Word;
                if (w.Act != null)
                {
                    if (w.Hovered && say.Id >= 0) pointed = say.Id;
                    w.Tick(dt);
                }

                bool there = say.When == 0 || say.When == 1 && hot == say.Id || say.When == 2 && hot != say.Id || say.When == 3 && hot != say.Id && !tipped || say.When == 4 && !tipped;
                Light(says[i], there ? comes * (hot >= 0 && say.Id >= 0 && say.Id != hot ? Mathf.Max(0.3f, months.Others) : 1) : 0, dt);
            }

            if (tip != null && months.Tip.Text != null) Light(tip, comes, dt);
            months.Pointed = pointed;
        }

        static void Light(Shown s, float to, float dt)
        {
            float a = s.Alpha < 0 ? to : Mathf.MoveTowards(s.Alpha, to, dt / 0.12f);
            if (a == s.Alpha) return;
            s.Alpha = a;
            s.Group.alpha = a;
        }
    }
}
