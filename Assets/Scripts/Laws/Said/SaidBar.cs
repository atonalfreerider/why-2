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
    /// The words of "What we said" (<see cref="SaidLayer"/>): the years under the wall and today under the curtain, the groups
    /// over the row of "What next", and the names of the next to be read, which light their plates and open their cards. A
    /// click on the dark or Escape, with no card open, goes back to all of them.
    /// </summary>
    public sealed class SaidBar : GraphModule
    {
        /// <summary>Beside the bar of "What next", under the frontier's cards and search.</summary>
        const int SortingOrder = 41;

        const float WordSize = 18, YearSize = 16, HeadSize = 17, NameSize = 16, Gap = 40, Row = 27;

        /// <summary>After the bar of What next.</summary>
        public override int Order => 77;

        GraphRoot root;
        Canvas canvas;
        RectTransform groups, underline, years, list;
        UiFade fade, listFade;
        TextMeshProUGUI head;
        readonly List<FrontierWord> words = new List<FrontierWord>(), names = new List<FrontierWord>();
        readonly List<TextMeshProUGUI> marks = new List<TextMeshProUGUI>();
        readonly List<RectTransform> hairs = new List<RectTransform>();
        int layout = -1, version = -1;
        float lineW, lineX, extra = -1;
        Matrix4x4 seen;
        bool hadCard;
        Vector2 pressed;
        bool down;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("What we said", SortingOrder, transform);
            RectTransform content = UiFactory.Rect(canvas.transform, "Content").Fill();
            years = FrontierUi.Sheet(content, "Years");
            list = FrontierUi.Sheet(content, "Next to be read");
            list.gameObject.AddComponent<GraphicRaycaster>();
            head = FrontierUi.Bare(HudKit.Line(list, "Head", "", HeadSize, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.TopLeft));
            groups = UiFactory.Rect(content, "Groups");
            Image under = UiFactory.Rect(groups, "Chosen").gameObject.AddComponent<Image>();
            under.raycastTarget = false;
            under.color = FrontierUi.Bright;
            underline = under.rectTransform;
            LabelSystem.KeepClear(groups);
            fade = new UiFade(content.gameObject, 0, 3, true);
            listFade = new UiFade(list.gameObject, 0, 5, true);
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            foreach (FrontierWord w in words) Destroy(w.Rect.gameObject);
            words.Clear();
            layout = version = -1;
            SaidLayer said = SaidLayer.Now;
            if (said == null) return;
            // a text is measured only once it has been active
            fade.Snap(1);
            listFade.Snap(1);
            foreach (FrontierWord w in names) Destroy(w.Rect.gameObject);
            names.Clear();
            for (int i = 0; i < SaidLayer.MostNamed; i++)
            {
                int k = i;
                FrontierWord name = new FrontierWord(list, "Name " + i, "Name", NameSize, FrontierUi.Plain, () =>
                {
                    SaidLayer now = SaidLayer.Now;
                    if (now != null && k < now.Next.Count) FrontierState.Picked = now.Next[k].Pick;
                });
                FrontierUi.Bare(name.Text);
                name.Reach = 2;
                names.Add(name);
            }

            for (int i = 0; i < said.Book.groups.Length; i++)
            {
                int k = i;
                string word = said.Book.groups[i].word;
                words.Add(new FrontierWord(groups, word, word, WordSize, FrontierUi.Quiet, () => SaidLayer.Now?.Choose(k)));
            }

            listFade.Snap(0);
            fade.Snap(0);
        }

        /// <summary>The picture has the screen: not beside the clock, not under the tour.</summary>
        bool Here => SaidLayer.Now != null && SaidLayer.Now.Open && FrontierHud.Shown && FrontierRoot.Here && FrontierMode.Now == Mode.Next && !root.TourActive;

        void Update()
        {
            SaidLayer said = SaidLayer.Now;
            if (said == null || !said.Open || !Here || HudKit.TypingInField())
            {
                down = false;
                return;
            }

            Keyboard kb = Keyboard.current;
            // with a card open Escape and the click close the card (FrontierPointer), and that is all they do
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !hadCard) said.Choose(0);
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
            if (FrontierPicks.Hovered == null && !HudKit.PointerOverUi() && (at - pressed).magnitude <= 6 * LabelSystem.UiScale) said.Choose(0);
        }

        void LateUpdate()
        {
            if (fade == null) return;
            float dt = GraphTime.Delta;
            bool here = Here;
            fade.Speed = here ? 3 : 9;
            fade.Show(here && SaidLayer.Now.Appear > 0.5f);
            fade.Tick(dt);
            hadCard = FrontierState.Picked != null || LawDesk.Shown != null;
            SaidLayer said = SaidLayer.Now;
            if (said == null) return;
            if (!here || hadCard) said.Pointed = null;
            if (fade.Alpha <= 0 && !fade.Shown) return;

            bool anew = layout != ScreenLayout.Version || extra != NextBar.RowExtra;
            if (anew)
            {
                layout = ScreenLayout.Version;
                extra = NextBar.RowExtra;
                Layout();
            }

            if (anew || version != said.Version)
            {
                version = said.Version;
                Write(said);
                seen = Matrix4x4.zero;
            }

            Groups(said, dt);
            Places(said);
            listFade.Show(here && !hadCard);
            listFade.Tick(dt);
            if (listFade.Alpha <= 0) return;
            SaidLayer.Item pointed = null;
            for (int i = 0; i < said.Next.Count && i < names.Count; i++)
            {
                if (names[i].Hovered) pointed = said.Next[i];
                names[i].Rest = names[i].Hovered ? FrontierUi.Bright : FrontierUi.Plain;
                names[i].Tick(dt);
            }

            if (!hadCard) said.Pointed = pointed;
        }

        /// <summary>The groups over the row of "What next": where the other pictures have theirs.</summary>
        void Layout()
        {
            Vector2 size = UiFactory.CanvasSize;
            bool tall = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float _);
            float foot = tall ? bottom : 0;
            float letters = 0;
            foreach (FrontierWord w in words)
            {
                w.Text.fontSize = tall ? 14 : WordSize;
                w.Reach = tall ? 9 : 4;
                letters += w.Fit();
            }

            float gap = tall ? Mathf.Clamp((size.x - 20 - letters) / Mathf.Max(1, words.Count - 1), 2, Gap) : Gap - 12;
            float all = letters + gap * Mathf.Max(0, words.Count - 1), x = 0;
            groups.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, foot + (tall ? 108 + extra : 100)), new Vector2(all, 30));
            foreach (FrontierWord w in words) x = w.Place(x, 15) + gap;
            lineW = 0;
        }

        /// <summary>The words that change with what is shown: the years, and the names of the next to be read.</summary>
        void Write(SaidLayer said)
        {
            bool tall = ScreenLayout.IsPortrait;
            for (int i = 0; i < Mathf.Max(marks.Count, said.Marks.Count); i++)
            {
                if (i == marks.Count) marks.Add(FrontierUi.Bare(HudKit.Line(years, "Mark", "", YearSize, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Center)));
                TextMeshProUGUI t = marks[i];
                bool on = i < said.Marks.Count;
                if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
                if (!on) continue;
                SaidLayer.Mark m = said.Marks[i];
                t.text = m.Text;
                t.fontSize = tall ? m.Quiet ? 13 : 14 : YearSize;
                t.color = m.Quiet ? GraphStyle.TextDim : m.Text == "today" ? FrontierUi.Bright : FrontierUi.Quiet;
                t.alignment = m.Left ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
                t.rectTransform.sizeDelta = HudKit.Measure(t, m.Text);
            }

            // the names: wide, right-aligned beside today or at the top right; upright, under the wall
            Vector2 size = UiFactory.CanvasSize;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float below, out float _);
            head.text = said.NextHead;
            head.fontSize = tall ? 14 : HeadSize;
            float row = tall ? 22 : Row;
            Vector2 at = tall ? new Vector2(16, size.y - (150 + below + NextBar.RowExtra + 94)) : said.ListAt;
            head.alignment = tall ? TextAlignmentOptions.TopLeft : TextAlignmentOptions.TopRight;
            Vector2 high = HudKit.Measure(head, said.NextHead);
            if (!tall && said.ListStands) at.y -= high.y + 3 + said.NextNames.Count * row;
            HudKit.PlaceTopLeft(head.rectTransform, tall ? at.x : at.x - high.x, at.y, high);
            // where the list stands on the ground, the first name is the lowest, as its plate is, and a hairline joins the two
            bool up = !tall && said.ListStands;
            for (int i = 0; i < names.Count; i++)
            {
                FrontierWord name = names[i];
                bool on = i < said.NextNames.Count;
                if (name.Rect.gameObject.activeSelf != on) name.Rect.gameObject.SetActive(on);
                bool joined = on && up && i < said.Next.Count;
                if (i < hairs.Count) hairs[i].gameObject.SetActive(joined);
                if (!on) continue;
                name.Text.text = said.NextNames[i];
                name.Text.fontSize = tall ? 14 : NameSize;
                name.Fit();
                float y = at.y + high.y + 3 + (up ? said.NextNames.Count - 1 - i : i) * row;
                HudKit.PlaceTopLeft(name.Rect, tall ? at.x - 6 : at.x + 6 - name.Rect.sizeDelta.x, y, name.Rect.sizeDelta);
                if (!joined) continue;
                while (hairs.Count <= i)
                {
                    Image hair = UiFactory.Rect(list, "Hairline").gameObject.AddComponent<Image>();
                    hair.raycastTarget = false;
                    hair.color = new Color(0.62f, 0.66f, 0.76f, 0.35f);
                    hairs.Add(hair.rectTransform);
                }

                SaidLayer.Item plate = said.Next[i];
                Vector2 from = new Vector2(at.x + 10, y + 0.5f * name.Rect.sizeDelta.y), to = new Vector2(plate.At.x - 0.5f * plate.Size.x - 2, plate.At.y);
                Vector2 along = to - from;
                RectTransform line = hairs[i];
                line.gameObject.SetActive(true);
                // canvas units run down from the top, the turn of a rect runs the other way
                line.Place(new Vector2(0, 1), new Vector2(0, 0.5f), new Vector2(from.x, -from.y), new Vector2(along.magnitude, 1));
                line.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
            }
        }

        void Groups(SaidLayer said, float dt)
        {
            for (int i = 0; i < words.Count; i++)
            {
                words[i].Rest = i == said.Chosen ? FrontierUi.Bright : FrontierUi.Quiet;
                words[i].Tick(dt);
            }

            if (said.Chosen >= words.Count) return;
            RectTransform at = words[said.Chosen].Rect;
            float x = at.anchoredPosition.x + 6, w = at.sizeDelta.x - 12, k = 1 - Mathf.Exp(-14 * dt);
            bool there = lineW <= 0 || Mathf.Abs(x - lineX) + Mathf.Abs(w - lineW) < 0.2f;
            lineX = there ? x : Mathf.Lerp(lineX, x, k);
            lineW = there ? w : Mathf.Lerp(lineW, w, k);
            HudKit.PlaceTopLeft(underline, lineX, 28, new Vector2(lineW, 2));
        }

        /// <summary>The words of the wall stand where the eye sees their places.</summary>
        void Places(SaidLayer said)
        {
            Camera cam = root.Rig.Cam;
            if (cam == null) return;
            Matrix4x4 sees = cam.projectionMatrix * cam.worldToCameraMatrix;
            if (sees == seen) return;
            seen = sees;
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
            for (int i = 0; i < said.Marks.Count && i < marks.Count; i++)
            {
                SaidLayer.Mark m = said.Marks[i];
                Vector3 p = cam.WorldToScreenPoint(said.World(m.At));
                marks[i].rectTransform.Place(Vector2.zero, new Vector2(m.Left ? 0 : 0.5f, 0.5f), new Vector2(Mathf.Round(p.x / scale), Mathf.Round(p.y / scale)), marks[i].rectTransform.sizeDelta);
            }
        }
    }
}
