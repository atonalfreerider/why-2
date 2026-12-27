using System;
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
    /// The words of "Who stays" (<see cref="StaysLayer"/>): the three groups over the row of "What next", under it the line of
    /// time of its own with the dates of the group (drag, click, left and right keys), and under each large head its seat and
    /// its chance. A name, or its head, opens the card.
    /// </summary>
    public sealed class StaysBar : GraphModule
    {
        /// <summary>Beside the bar of "What next", under the frontier's cards and search.</summary>
        const int SortingOrder = 41;

        const float WordSize = 18, NameSize = 17, NumberSize = 15, DateSize = 15, Gap = 40;

        /// <summary>After the bar of What next.</summary>
        public override int Order => 77;

        sealed class Under
        {
            public FrontierWord Name;
            public TextMeshProUGUI Number;
            public StaysLayer.Seat Seat;
        }

        GraphRoot root;
        Canvas canvas;
        RectTransform canvasRect, groups, track, knob, underline, names;
        Image line, solid;
        UiFade fade;
        readonly List<FrontierWord> words = new List<FrontierWord>();
        readonly List<Image> dots = new List<Image>();
        readonly List<TextMeshProUGUI> dates = new List<TextMeshProUGUI>();
        readonly List<Under> under = new List<Under>();
        float width = 420, lineW, lineX;
        int layout = -1, chosen = -1, date = -1, version = -1;
        Matrix4x4 seen;
        bool dragging;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            canvas = UiFactory.CreateCanvas("Who stays", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            RectTransform content = UiFactory.Rect(canvasRect, "Content").Fill();
            names = FrontierUi.Sheet(content, "Names");
            names.gameObject.AddComponent<GraphicRaycaster>();

            groups = UiFactory.Rect(content, "Groups");
            Image under_ = UiFactory.Rect(groups, "Chosen").gameObject.AddComponent<Image>();
            under_.raycastTarget = false;
            under_.color = FrontierUi.Bright;
            underline = under_.rectTransform;

            track = UiFactory.Rect(content, "Line of time");
            Image hit = track.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            FrontierUi.Clickable(track.gameObject);
            FrontierDrag drag = track.gameObject.AddComponent<FrontierDrag>();
            drag.Moved = Drag;
            drag.Ended = () =>
            {
                dragging = false;
                StaysLayer.Now?.Release();
            };
            line = Bar("Ahead", new Color(0.62f, 0.64f, 0.70f, 0.45f));
            solid = Bar("Told", FrontierUi.Bright);
            knob = FrontierUi.Picture(track, "Knob", FrontierMark.Disc, FrontierUi.Bright, 16).rectTransform;
            LabelSystem.KeepClear(groups);
            LabelSystem.KeepClear(track);
            fade = new UiFade(content.gameObject, 0, 3, true);
        }

        Image Bar(string name, Color color)
        {
            Image image = UiFactory.Rect(track, name).gameObject.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            foreach (FrontierWord w in words) Destroy(w.Rect.gameObject);
            words.Clear();
            layout = chosen = date = version = -1;
            StaysLayer stays = StaysLayer.Now;
            if (stays == null) return;
            // a text is measured only while it is active
            fade.Snap(1);
            for (int i = 0; i < stays.Kins.Length; i++)
            {
                int k = i;
                string name = stays.Kins[i].Data.name;
                words.Add(new FrontierWord(groups, name, name, WordSize, FrontierUi.Quiet, () => StaysLayer.Now?.Choose(k)));
            }

            fade.Snap(0);
        }

        /// <summary>The picture has the screen: not beside the clock, not under a walk or a tour.</summary>
        bool Here => StaysLayer.Now != null && StaysLayer.Now.Open && FrontierHud.Shown && FrontierRoot.Here && FrontierMode.Now == Mode.Next && !FrontierWalk.Running && !root.TourActive;

        void Drag(Vector2 screen, Camera cam)
        {
            StaysLayer stays = StaysLayer.Now;
            if (stays == null || !RectTransformUtility.ScreenPointToLocalPointInRectangle(track, screen, cam, out Vector2 at)) return;
            float along = Mathf.Clamp01((at.x - track.rect.xMin - 24) / width) * (stays.Dates - 1);
            // a press beside a date goes to it; a hand that moves takes the line anywhere
            if (!dragging) stays.Go(Mathf.RoundToInt(along));
            else stays.Drag(along);
            dragging = true;
        }

        void Update()
        {
            StaysLayer stays = StaysLayer.Now;
            Keyboard kb = Keyboard.current;
            if (kb == null || stays == null || !stays.Open || !Here || HudKit.TypingInField()) return;
            if (kb.leftArrowKey.wasPressedThisFrame) stays.Go(Mathf.CeilToInt(stays.Pos) - 1);
            if (kb.rightArrowKey.wasPressedThisFrame) stays.Go(Mathf.FloorToInt(stays.Pos) + 1);
        }

        void LateUpdate()
        {
            if (fade == null) return;
            float dt = GraphTime.Delta;
            bool here = Here;
            fade.Speed = here ? 3 : 9;
            fade.Show(here && StaysLayer.Now.Appear > 0.5f);
            fade.Tick(dt);
            if (fade.Alpha <= 0 && !fade.Shown) return;
            StaysLayer stays = StaysLayer.Now;
            if (stays == null) return;

            bool anew = layout != ScreenLayout.Version || chosen != stays.Chosen;
            if (anew)
            {
                layout = ScreenLayout.Version;
                chosen = stays.Chosen;
                Layout(stays);
                date = version = -1;
            }

            Words(stays, dt);
            Line(stays);
            Names(stays, dt, anew);
        }

        void Layout(StaysLayer stays)
        {
            Vector2 size = UiFactory.CanvasSize;
            bool tall = ScreenLayout.IsPortrait;
            HudKit.SafeInsets(UiFactory.CanvasScale, out float bottom, out float _);
            float foot = tall ? bottom : 0;

            // the three words over the row
            float letters = 0;
            foreach (FrontierWord w in words)
            {
                w.Text.fontSize = tall ? 17 : WordSize;
                w.Reach = tall ? 9 : 4;
                letters += w.Fit() + 12;
            }

            float gap = tall ? Mathf.Clamp((size.x - 32 - letters) / Mathf.Max(1, words.Count - 1), 8, Gap) : Gap;
            float all = letters + gap * Mathf.Max(0, words.Count - 1), x = 0;
            groups.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, foot + (tall ? 108 : 100)), new Vector2(all, 30));
            foreach (FrontierWord w in words) x = w.Place(x, 15) + gap;
            lineW = 0;

            // the line of time, its dates under it
            width = tall ? Mathf.Min(size.x - 200, 560) : 420;
            int n = stays.Dates;
            track.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0.5f), new Vector2(0, foot + 40), new Vector2(width + 48, 28));
            while (dots.Count < n)
            {
                dots.Add(FrontierUi.Picture(track, "Date", FrontierMark.Disc, FrontierUi.Bright, 8));
                TextMeshProUGUI t = FrontierUi.Bare(HudKit.Line(track, "Name", "", DateSize, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Center));
                dates.Add(t);
                int i = dates.Count - 1;
                t.raycastTarget = true;
                Button b = t.gameObject.AddComponent<Button>();
                b.transition = Selectable.Transition.None;
                b.navigation = new Navigation { mode = Navigation.Mode.None };
                b.onClick.AddListener(() =>
                {
                    HudKit.ReleaseSelection();
                    StaysLayer.Now?.Go(i);
                });
                FrontierUi.Clickable(t.gameObject);
            }

            TodayBook.Group group = stays.Kins[stays.Chosen].Data;
            for (int i = 0; i < dots.Count; i++)
            {
                bool on = i < n;
                dots[i].gameObject.SetActive(on);
                dates[i].gameObject.SetActive(on);
                if (!on) continue;
                float at = 24 + width * i / (n - 1);
                dots[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(at, 0), new Vector2(8, 8));
                string name = group.dates[i].name;
                dates[i].text = name.Length > 0 ? char.ToUpperInvariant(name[0]) + name.Substring(1) : name;
                dates[i].rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(at, -21), new Vector2(Mathf.Min(150, width / (n - 1) - 4), 22));
            }

            knob.SetAsLastSibling();
            line.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(width, 2));
        }

        void Words(StaysLayer stays, float dt)
        {
            for (int i = 0; i < words.Count; i++)
            {
                words[i].Rest = i == stays.Chosen ? FrontierUi.Bright : FrontierUi.Quiet;
                words[i].Tick(dt);
            }

            if (stays.Chosen >= words.Count) return;
            RectTransform at = words[stays.Chosen].Rect;
            float x = at.anchoredPosition.x + 6, w = at.sizeDelta.x - 12, k = 1 - Mathf.Exp(-14 * dt);
            bool there = lineW <= 0 || Mathf.Abs(x - lineX) + Mathf.Abs(w - lineW) < 0.2f;
            lineX = there ? x : Mathf.Lerp(lineX, x, k);
            lineW = there ? w : Mathf.Lerp(lineW, w, k);
            HudKit.PlaceTopLeft(underline, lineX, 28, new Vector2(lineW, 2));
        }

        void Line(StaysLayer stays)
        {
            float t = stays.Pos / (stays.Dates - 1);
            knob.Place(new Vector2(0, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(24 + width * t, 0), new Vector2(16, 16));
            solid.rectTransform.Place(new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(24, 0), new Vector2(width * t, 2));
            if (stays.Date == date) return;
            for (int i = 0; i < dates.Count; i++) dates[i].color = i == stays.Date ? FrontierUi.Bright : FrontierUi.Quiet;
        }

        /// <summary>Under each large head its seat and what stands there at the date the line is at.</summary>
        void Names(StaysLayer stays, float dt, bool anew)
        {
            StaysLayer.Kin kin = stays.Kins[stays.Chosen];
            if (anew || version != stays.Version)
            {
                int n = 0;
                foreach (StaysLayer.Seat s in kin.Seats)
                {
                    if (!s.Who.front || !s.Stands) continue;
                    if (n == under.Count) under.Add(Make(n));
                    Under u = under[n++];
                    u.Seat = s;
                    u.Name.Text.text = s.Short;
                    u.Name.Fit();
                    u.Name.Rect.gameObject.SetActive(true);
                    u.Number.gameObject.SetActive(true);
                }

                for (; n < under.Count; n++)
                {
                    under[n].Seat = null;
                    under[n].Name.Rect.gameObject.SetActive(false);
                    under[n].Number.gameObject.SetActive(false);
                }
            }

            Camera cam = root.Rig.Cam;
            if (cam == null) return;
            Matrix4x4 sees = cam.projectionMatrix * cam.worldToCameraMatrix;
            bool moved = anew || version != stays.Version || sees != seen;
            bool told = date != stays.Date || version != stays.Version;
            version = stays.Version;
            date = stays.Date;
            seen = sees;
            float scale = Mathf.Max(1e-4f, canvas.scaleFactor);
            // upright the rows stand close: the two lines sit right under the neck
            float first = ScreenLayout.IsPortrait ? 13 : 25, second = ScreenLayout.IsPortrait ? 31 : 45;
            StaysLayer.Seat pointed = null;
            foreach (Under u in under)
            {
                if (u.Seat == null) continue;
                if (u.Name.Hovered) pointed = u.Seat;
                u.Name.Rest = FrontierState.Picked?.Data == u.Seat || FrontierPicks.Hovered?.Data == u.Seat ? FrontierUi.Bright : FrontierUi.Plain;
                u.Name.Tick(dt);
                if (told) u.Number.text = u.Seat.Says[stays.Date];
                if (!moved) continue;
                Vector3 p = cam.WorldToScreenPoint(StaysLayer.FootOf(u.Seat));
                Vector2 at = new Vector2(p.x, p.y) / scale;
                u.Name.Rect.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round(at.x), Mathf.Round(at.y - first)), u.Name.Rect.sizeDelta);
                u.Number.rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), new Vector2(Mathf.Round(at.x), Mathf.Round(at.y - second)), new Vector2(160, 20));
            }

            stays.Named = pointed;
        }

        Under Make(int i)
        {
            Under u = new Under
            {
                Name = new FrontierWord(names, "Seat " + i, "", NameSize, FrontierUi.Plain, null),
                Number = FrontierUi.Bare(HudKit.Line(names, "Chance " + i, "", NumberSize, FrontierUi.Quiet, FontStyles.Normal, TextAlignmentOptions.Center))
            };
            FrontierUi.Bare(u.Name.Text);
            u.Name.Act = () =>
            {
                if (u.Seat != null) FrontierState.Picked = u.Seat.Pick;
            };
            return u;
        }
    }
}
