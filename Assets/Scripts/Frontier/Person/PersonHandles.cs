using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// What a hand can take hold of while somebody stands in the river: the picture itself (it turns, and comes nearer), the bank, the
    /// rings of the moat and the night as pale rings that lie on them, on a phone as three lines under the thumb, and a row of words at the foot.
    /// It only tells <see cref="PersonState"/> and <see cref="PersonRoot"/> what was done.
    /// </summary>
    public sealed class PersonHandles : GraphModule
    {
        /// <summary>After the pointer of the frontier (70), before its interface (75).</summary>
        public override int Order => 73;

        /// <summary>Over the scene's words, under everything the interface holds.</summary>
        const int SortingOrder = 38;

        /// <summary>Pixels one step of rarity is long under a pointer and a finger; how near a whole step catches.</summary>
        const float StepPx = 84, StepFinger = 64, Catch = 0.12f;

        GraphRoot root;
        Canvas canvas;
        RectTransform area, foot;
        UiFade fade, footFade, ringFade;
        Ring bank, fingers, night;
        Thumb more, harder;
        FrontierWord asleep, beside, another, asItIs, post, agents;
        Image way;
        readonly Image[] ticks = new Image[7];
        bool down, moved, over, loaded;
        Vector2 from, last;
        float pinch;

        /// <summary>A handle is being pulled.</summary>
        public static bool Pulling { get; private set; }

        /// <summary>The number of the output whose light the pointer is near, or -1: its name is written then, whatever it is.</summary>
        public static int Over { get; private set; } = -1;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            Pulling = false;
            canvas = UiFactory.CreateCanvas("Person", SortingOrder, transform);
            RectTransform all = (RectTransform)canvas.transform;
            area = UiFactory.Rect(all, "Picture").Fill();
            Image hit = area.gameObject.AddComponent<Image>();
            hit.color = Color.clear;
            hit.canvasRenderer.cullTransparentMesh = true;
            PersonTouch touch = area.gameObject.AddComponent<PersonTouch>();
            touch.Down = Down;
            touch.Drag = Drag;
            touch.Up = Up;
            touch.Scroll = n => PersonRoot.Step(n);

            RectTransform rings = UiFactory.Rect(area, "Rings").Fill();
            way = Bar(rings, "Way", 0.7f);
            for (int i = 0; i < ticks.Length; i++) ticks[i] = FrontierUi.Picture(rings, "Step " + i, FrontierMark.Disc, new Color(1, 1, 1, 0.75f), 5);
            bank = new Ring(rings, "Bank", TextAlignmentOptions.Left);
            fingers = new Ring(rings, "Fingers", TextAlignmentOptions.Left);
            night = new Ring(rings, "Night", TextAlignmentOptions.Center);
            float started = 0;
            bank.Touch.Down = e =>
            {
                started = PersonState.Held?.River ?? 0;
                Pull(true);
            };
            bank.Touch.Drag = e => PersonState.Pull(PersonState.Held, Caught(started + (e.position.x - e.pressPosition.x) / Mathf.Max(20, 0.21f * PersonRoot.PixelsPerMetre(BankAt()))));
            bank.Touch.Up = e =>
            {
                Pull(false);
                if (Twice(e)) PersonState.Pull(PersonState.Held, 0);
            };
            fingers.Touch.Down = e =>
            {
                started = PersonState.Held?.Rare ?? 0;
                Pull(true);
            };
            fingers.Touch.Drag = e => PersonState.Close(PersonState.Held, Near(started + (e.position.y - e.pressPosition.y) / ((e.pointerId >= 0 ? StepFinger : StepPx) * LabelSystem.UiScale), PersonState.Held?.Work.rare ?? 0));
            fingers.Touch.Up = e =>
            {
                Pull(false);
                if (Twice(e)) PersonState.Close(PersonState.Held, PersonState.Held?.Work.rare ?? 0);
            };
            night.Touch.Up = e =>
            {
                if ((e.position - e.pressPosition).magnitude < 12 * LabelSystem.UiScale) Sleep();
            };

            more = new Thumb(rings, "More runs past", -2, 4, v => PersonState.Pull(PersonState.Held, Caught(v)));
            harder = new Thumb(rings, "Harder to replace", 0, 4, v => PersonState.Close(PersonState.Held, Near(v, PersonState.Held?.Work.rare ?? 0)));
            ringFade = new UiFade(rings.gameObject, 0, 4, true);

            foot = UiFactory.Rect(all, "Foot");
            asItIs = Word("As it is", PersonState.AsItIs);
            asleep = Word("Asleep", Sleep);
            beside = Word("Beside someone", () =>
            {
                if (PersonState.Beside != null) PersonState.Stand(null);
                else PersonState.Choose(true, true);
            });
            another = Word("Another work", () => PersonState.Choose(!PersonState.Choosing));
            agents = Word("With agents", () => PersonState.SetAgents(!PersonState.Agents));
            post = Word("Send a post", PersonState.Post);
            footFade = new UiFade(foot.gameObject, 0, 4, true);
            fade = new UiFade(area.gameObject, 0, 4, true);
            LabelSystem.KeepClear(foot);
        }

        FrontierWord Word(string says, Action act) => new FrontierWord(foot, says, says, 16, FrontierUi.Quiet, act);

        static Image Bar(Transform parent, string name, float light)
        {
            Image image = UiFactory.Rect(parent, name).gameObject.AddComponent<Image>();
            image.color = new Color(1, 1, 1, light);
            image.raycastTarget = false;
            return image;
        }

        public override void OnLoaded(GraphRoot graphRoot) => loaded = PersonRoot.Stage != null;

        static void Pull(bool on)
        {
            Pulling = on;
            PersonRoot.Rest();
        }

        static bool Twice(PointerEventData e) => e.clickCount >= 2 && (e.position - e.pressPosition).magnitude < 8 * LabelSystem.UiScale;

        /// <summary>Whole steps hold on a little.</summary>
        static float Caught(float v)
        {
            float whole = Mathf.Round(v), off = v - whole;
            return Mathf.Abs(off) < Catch ? whole : whole + (off - Mathf.Sign(off) * Catch) / (1 - 2 * Catch);
        }

        /// <summary>The place it has by itself holds on a little.</summary>
        static float Near(float v, float own) => Mathf.Abs(v - own) < Catch ? own : v;

        /// <summary>Puts the handles on one of them, and goes to where they are.</summary>
        internal static void Take(PersonSelf of)
        {
            if (of == null) return;
            PersonState.Held = of;
            FrontierState.Lens = Lens.Power;
        }

        static void Sleep()
        {
            bool on = PersonState.Self != null && !PersonState.Self.Asleep;
            PersonState.Sleep(PersonState.Beside, on);
            PersonState.Sleep(PersonState.Self, on);
        }

        // ---------------------------------------------------------------- the picture itself

        void Down(PointerEventData e)
        {
            down = true;
            moved = false;
            from = last = e.position;
            PersonRoot.Rest();
        }

        void Drag(PointerEventData e)
        {
            if (!down || pinch > 0) return;
            if (!moved && (e.position - from).magnitude < 6 * LabelSystem.UiScale) return;
            moved = true;
            Vector2 d = (e.position - last) / LabelSystem.UiScale;
            last = e.position;
            PersonRoot.Turn(d.x * 0.14f, -d.y * 0.10f);
        }

        void Up(PointerEventData e)
        {
            bool click = down && !moved && pinch <= 0;
            down = false;
            if (click && PersonState.Choosing)
            {
                // beside every light: back to where they stood
                if (PersonChooser.Now == null || !PersonChooser.Now.Hit(e.position, true)) PersonState.Choose(false);
                return;
            }

            if (!click || root.Labels.ClickAt(e.position)) return;
            Hit(e.position, true);
        }

        /// <summary>What lies under a point of the picture; a click does it.</summary>
        bool Hit(Vector2 screen, bool act)
        {
            PersonSelf s = PersonState.Self;
            PersonCast cast = PersonCast.Now;
            if (PersonState.Choosing) return PersonChooser.Now != null && PersonChooser.Now.Hit(screen, false);
            if (s == null || cast == null) return false;
            Lens door = FrontierState.Lens;
            int best = Nearest(screen, 26);
            if (best >= 0)
            {
                if (act) PersonState.Output(best, !s.Does[best]);
                return true;
            }

            for (int i = 0; PersonState.Beside != null && i < 2; i++)
            {
                // of two, whoever is touched has the handles
                PersonCast.One o = cast.Two[i];
                if (o.Self == null || door == Lens.Power && PersonState.Held == o.Self || Off(screen, o.Head, Reach(o.Head, 0.30f)) >= 1) continue;
                if (act) Take(o.Self);
                return true;
            }

            // the rings round the neck lead to what keeps others out, the head to what stays
            PersonCast.One one = cast.Two[0];
            if (door != Lens.Power && !s.Asleep && !s.Owns && cast.Moat.Stands(0))
            {
                float outer = cast.Moat.Outer(0, out Vector3 round);
                Vector3 low = round + new Vector3(0.7f * outer, 0, 0.7f * outer);
                if (Off(screen, round, Reach(round, outer)) < 1 && Off(screen, low, Reach(low, 0.20f)) < 1)
                {
                    if (act) FrontierState.Lens = Lens.Power;
                    return true;
                }
            }

            if (door == Lens.People && Off(screen, one.Head, Reach(one.Head, 0.40f)) < 1)
            {
                if (act) FrontierState.Lens = Lens.Money;
                return true;
            }

            // the Tree behind is the way back
            if (PersonRoot.Since > 3 && door != Lens.Money && ChainForm.Now != null)
            {
                Vector3 trunk = root.Rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(new Vector3(0, 0.45f * ChainRoot.Height, 0)));
                float reach = 0.42f * ChainRoot.Height * ChainRoot.Transform.lossyScale.x * root.Rig.PixelsPerUnit(ChainRoot.ToWorld(new Vector3(0, 0.45f * ChainRoot.Height, 0)));
                if (trunk.z > 0 && ((Vector2)trunk - screen).magnitude < reach)
                {
                    if (act) PersonRoot.Leave();
                    return true;
                }
            }

            return false;
        }

        /// <summary>The light of an output that is seen within so many pixels of a point of the screen, or -1.</summary>
        int Nearest(Vector2 screen, float radius)
        {
            Lens door = FrontierState.Lens;
            PersonSelf s = PersonState.Self;
            int best = -1;
            float least = 1;
            if (s == null || PersonState.Beside != null || PersonState.Choosing || door != Lens.Future && door != Lens.People) return best;
            for (int i = 0; i < s.Does.Length; i++)
            {
                if (door == Lens.People && !s.Does[i]) continue;
                float d = Off(screen, PersonWords.Light(i), radius);
                if (d >= least) continue;
                least = d;
                best = i;
            }

            return best;
        }

        /// <summary>So many metres at a place of the stage, in units of the interface.</summary>
        static float Reach(Vector3 at, float metres) => metres * PersonRoot.PixelsPerMetre(at) / LabelSystem.UiScale;

        /// <summary>How far a place of the stage is from a point of the screen, in parts of a radius in pixels.</summary>
        float Off(Vector2 screen, Vector3 stage, float radius)
        {
            Vector3 p = root.Rig.Cam.WorldToScreenPoint(PersonRoot.Stage.TransformPoint(stage));
            return p.z <= 0 ? 1e6f : ((Vector2)p - screen).magnitude / (radius * LabelSystem.UiScale);
        }

        /// <summary>Two fingers come together or go apart: one comes nearer or goes back.</summary>
        void Pinch()
        {
            Touchscreen t = Touchscreen.current;
            if (t == null) return;
            int n = 0;
            Vector2 a = default, b = default;
            foreach (UnityEngine.InputSystem.Controls.TouchControl c in t.touches)
            {
                if (!c.press.isPressed) continue;
                if (n == 0) a = c.position.ReadValue();
                else if (n == 1) b = c.position.ReadValue();
                n++;
            }

            float apart = n >= 2 ? Mathf.Max(20, (a - b).magnitude) : 0;
            if (apart > 0 && pinch > 0) PersonRoot.Step(Mathf.Log(apart / pinch) * 5.5f);
            pinch = apart;
            if (n >= 2) moved = true;
        }

        // ---------------------------------------------------------------- every frame

        static Vector3 BankAt()
        {
            PersonSelf s = PersonState.Held ?? PersonState.Self;
            float w = s != null ? PersonLaw.Breadth(s.Flows) : 1.66f, x = PersonCast.Now != null && s == PersonState.Beside ? PersonCast.Now.Two[1].Shift.x : PersonCast.Now != null ? PersonCast.Now.Two[0].Shift.x : 0;
            // where two stand it is nearer to the eye than they are: what both rings say has room there
            return new Vector3(x + w / 2 + 0.03f, PersonCast.Now?.Two[0].Self != null ? PersonCast.Now.Two[0].Head.y : 0.69f, PersonRoot.Upright ? -0.55f : PersonState.Beside != null ? -1.3f : s != null && s.Owns ? -0.75f : -0.80f);
        }

        Vector2 OnCanvas(Vector3 stage, out bool before)
        {
            Vector3 p = root.Rig.Cam.WorldToScreenPoint(PersonRoot.Stage.TransformPoint(stage));
            before = p.z > 0;
            return new Vector2(p.x, p.y) / Mathf.Max(1e-4f, canvas.scaleFactor);
        }

        void Update()
        {
            if (!loaded) return;
            PersonSelf s = PersonState.Self;
            bool on = s != null && PersonRoot.Open > 0.5f && !PersonRoot.Leaving && !root.TourActive, words = on && PersonRoot.Since > 3.2f;
            float dt = GraphTime.Delta;
            fade.Show(on);
            fade.Tick(dt);
            footFade.Show(words);
            footFade.Tick(dt);
            if (!on)
            {
                Pulling = false;
                Over = -1;
                Point(false);
                return;
            }

            Pinch();
            Keyboard kb = Keyboard.current;
            if (kb != null && !HudKit.TypingInField() && kb.nKey.wasPressedThisFrame) Sleep();

            Mouse mouse = Mouse.current;
            bool free = mouse != null && !down && !Pulling && !OverOther();
            Over = free ? Nearest(mouse.position.ReadValue(), 54) : -1;
            Point(free && (root.Labels.Hovered?.OnClick != null || Hit(mouse.position.ReadValue(), false)));
            Foot(dt);
            Rings(s, dt);
        }

        /// <summary>The pointer is over something of the interface that is not the picture.</summary>
        bool OverOther() => PersonTouch.Over != area.gameObject;

        void Point(bool on)
        {
            if (on == over) return;
            over = on;
            FrontierUi.Pointed += on ? 1 : -1;
        }

        float footWide;

        void Foot(float dt)
        {
            PersonSelf s = PersonState.Self;
            bool tall = PersonRoot.Upright, alone = PersonState.Beside == null;
            bool changed = false;
            bool free = !PersonState.Choosing;
            changed |= Set(asItIs, free && (s.Pulled || PersonState.Beside != null && PersonState.Beside.Pulled || !AsUsual(s) || PersonState.Agents), "As it is");
            changed |= Set(asleep, free, s.Asleep ? "Awake" : "Asleep");
            changed |= Set(post, free && FrontierState.Lens == Lens.Attention, "Send a post");
            changed |= Set(beside, free, alone ? "Beside someone" : "Alone");
            changed |= Set(another, true, free ? "Another work" : "Back");
            changed |= Set(agents, free && alone && s.Work.Person, PersonState.Agents ? "Without agents" : "With agents");
            Vector2 size = ((RectTransform)canvas.transform).rect.size;
            if (changed || footWide != size.x)
            {
                footWide = size.x;
                float x = 0, gap = tall ? 16 : 26;
                foreach (FrontierWord w in new[] { asItIs, asleep, post, agents, beside, another })
                {
                    if (!w.Rect.gameObject.activeSelf) continue;
                    w.Text.fontSize = tall ? 15 : 16;
                    w.Reach = tall ? 9 : 4;
                    x = w.Place(x, 13) + gap;
                }

                // a screen held upright is narrow: where the words do not fit in one line, they all draw together
                float fits = Mathf.Min(1, (size.x - 16) / Mathf.Max(1, x - gap));
                foot.localScale = new Vector3(fits, fits, 1);
                foot.Place(new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, tall ? 20 : 16), new Vector2(x - gap, 26));
            }

            asItIs.Tick(dt);
            asleep.Tick(dt);
            post.Tick(dt);
            beside.Tick(dt);
            another.Tick(dt);
            agents.Tick(dt);
        }

        static bool AsUsual(PersonSelf s)
        {
            if (usualOf != s)
            {
                usualOf = s;
                usual = new PersonSelf(PersonState.Net, s.Work, s.Own, s.You).Does;
            }

            for (int i = 0; i < usual.Length; i++)
            {
                if (usual[i] != s.Does[i]) return false;
            }

            return true;
        }

        static PersonSelf usualOf;
        static bool[] usual;

        static bool Set(FrontierWord w, bool on, string says)
        {
            bool changed = w.Rect.gameObject.activeSelf != on || w.Text.text != says;
            if (!changed) return false;
            w.Show(on);
            w.Text.text = says;
            return true;
        }

        void Rings(PersonSelf s, float dt)
        {
            edge = ((RectTransform)canvas.transform).rect.width;
            bool tall = PersonRoot.Upright, power = FrontierState.Lens == Lens.Power && !PersonState.Choosing && PersonRoot.Since > 3;
            ringFade.Show(power);
            ringFade.Tick(dt);
            if (ringFade.Alpha <= 0) return;
            PersonSelf held = PersonState.Held ?? s;
            PersonCast cast = PersonCast.Now;
            PersonCast.One one = held == PersonState.Beside ? cast.Two[1] : cast.Two[0];
            more.Show(tall);
            harder.Show(tall);
            if (tall)
            {
                float w = edge - 2 * HudKit.PortraitMargin;
                more.Lay(HudKit.PortraitMargin, 280, w, held.River, dt);
                harder.Lay(HudKit.PortraitMargin, 224, w, held.Rare, dt);
            }

            // the bank: a line runs from where it was to where it is, with a point at every step of ten
            Vector3 at = BankAt();
            bool bankOn = !tall || bank.Held;
            bool far = bankOn && Mathf.Abs(held.River) > 0.02f;
            way.gameObject.SetActive(far);
            Vector3 was = at - new Vector3(0.21f * held.River, 0, 0);
            // where less runs past, the line lies right of the ring: the words begin behind it
            Vector2 stands = OnCanvas(at, out bool before);
            bank.Show(bankOn, stands, PersonWords.BankSays(held), before, dt, far ? Mathf.Max(0, OnCanvas(was, out _).x - stands.x) : 0);
            if (far)
            {
                Vector2 a = OnCanvas(was, out _), b = OnCanvas(at, out _), d = b - a;
                float length = Mathf.Max(0, d.magnitude - 13);
                way.rectTransform.Place(Vector2.zero, new Vector2(0, 0.5f), a, new Vector2(length, 1.6f));
                way.rectTransform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            }

            for (int i = 0; i < ticks.Length; i++)
            {
                int step = i - 2;
                bool shown = bankOn && (bank.Held || far) && (step == 0 || step * held.River > 0 && Mathf.Abs(step) <= Mathf.Abs(held.River) + (bank.Held ? 1.01f : 0.01f));
                ticks[i].gameObject.SetActive(shown);
                if (shown) ticks[i].rectTransform.Place(Vector2.zero, new Vector2(0.5f, 0.5f), OnCanvas(was + new Vector3(0.21f * step, 0, 0), out _), new Vector2(5, 5));
            }

            Vector3 hand = held.Owns ? one.Ring + new Vector3(one.RingRadius, 0.04f, 0) : cast.Moat.Rim(held == PersonState.Beside ? 1 : 0) + new Vector3(0, -0.05f, 0);
            fingers.Show((!tall || fingers.Held) && !held.Asleep, OnCanvas(hand, out before), PersonWords.RareSays(held), before, dt);
            Vector3 top = one.Body.Top;
            night.Show(true, OnCanvas(top + new Vector3(0, held.Asleep ? 0.04f : 0.08f, tall ? 0.10f : 0.30f), out before), PersonWords.NightSays(held), before, dt, 0, tall && held.Owns && PersonState.Beside == null && PersonRoot.High < 1400);
        }

        void OnDestroy()
        {
            Pulling = false;
            Point(false);
        }

        /// <summary>How wide the picture is, in units of the interface.</summary>
        static float edge = 1920;

        // ---------------------------------------------------------------- the pieces

        /// <summary>A pale ring that lies on something one can pull, with what it is beside it.</summary>
        sealed class Ring
        {
            public readonly PersonTouch Touch;
            readonly RectTransform at;
            readonly Image ring, dot;
            readonly TextMeshProUGUI says;
            readonly bool under;
            float light, broad;

            public bool Held => Touch.Held;

            public Ring(Transform parent, string name, TextAlignmentOptions align)
            {
                at = UiFactory.Rect(parent, name);
                at.anchorMin = at.anchorMax = Vector2.zero;
                at.pivot = new Vector2(0.5f, 0.5f);
                at.sizeDelta = new Vector2(56, 56);
                Image hit = at.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.canvasRenderer.cullTransparentMesh = true;
                Touch = at.gameObject.AddComponent<PersonTouch>();
                Touch.Scroll = n => PersonRoot.Step(n);
                ring = FrontierUi.Picture(at, "Ring", FrontierMark.Ring, Color.white, 30);
                dot = FrontierUi.Picture(at, "Dot", FrontierMark.Disc, Color.white, 7);
                under = align == TextAlignmentOptions.Center;
                says = FrontierUi.Bare(HudKit.Line(at, "Says", "", 16, FrontierUi.Plain, FontStyles.Normal, under ? TextAlignmentOptions.Bottom : TextAlignmentOptions.Left));
                says.lineSpacing = -4;
                says.rectTransform.anchorMin = says.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
                says.rectTransform.pivot = under ? new Vector2(0.5f, 0) : new Vector2(0, 0.5f);
                says.rectTransform.anchoredPosition = under ? new Vector2(0, 21) : new Vector2(24, 0);
                says.rectTransform.sizeDelta = new Vector2(360, 60);
                FrontierUi.Clickable(at.gameObject, on => over = on);
            }

            bool over;

            /// <summary>past: how far behind the ring its words begin. aside: words that stand over it stand beside it, where others stand over it.</summary>
            public void Show(bool on, Vector2 place, string text, bool before, float dt, float past = 0, bool aside = false)
            {
                on &= before;
                if (at.gameObject.activeSelf != on) at.gameObject.SetActive(on);
                if (!on) return;
                at.anchoredPosition = place;
                light = Mathf.MoveTowards(light, Held ? 1 : over ? 0.9f : 0.62f, 5 * dt);
                Color c = new Color(1, 1, 1, light);
                if (ring.color != c)
                {
                    ring.color = dot.color = c;
                    float size = Mathf.Lerp(28, 34, Mathf.InverseLerp(0.62f, 1, light));
                    ring.rectTransform.sizeDelta = new Vector2(size, size);
                    says.alpha = Mathf.Lerp(0.8f, 1, light);
                }

                if (says.text != text)
                {
                    says.text = text;
                    broad = says.preferredWidth;
                }

                // at the edge of the picture they stand over it, and end where it ends
                bool centred = under && !aside, back = !centred && place.x + 24 + past + broad > edge - 12;
                Vector2 from = centred ? new Vector2(0, 21) : back ? new Vector2(17, 19) : new Vector2(24 + past, 0);
                if (says.rectTransform.anchoredPosition == from) return;
                says.rectTransform.anchoredPosition = from;
                says.alignment = centred ? TextAlignmentOptions.Bottom : back ? TextAlignmentOptions.BottomRight : TextAlignmentOptions.Left;
                says.rectTransform.pivot = centred ? new Vector2(0.5f, 0) : back ? new Vector2(1, 0) : new Vector2(0, 0.5f);
            }
        }

        /// <summary>A line under the thumb with the same ring on it, for a screen held upright.</summary>
        sealed class Thumb
        {
            readonly RectTransform at, ringAt;
            readonly TextMeshProUGUI says;
            readonly PersonTouch touch;
            readonly float first, last;
            float width = 1;

            public Thumb(Transform parent, string text, float from, float to, Action<float> moved)
            {
                first = from;
                last = to;
                at = UiFactory.Rect(parent, text);
                Image hit = at.gameObject.AddComponent<Image>();
                hit.color = Color.clear;
                hit.canvasRenderer.cullTransparentMesh = true;
                Image line = Bar(at, "Line", 0.45f);
                line.rectTransform.anchorMin = new Vector2(0, 0.28f);
                line.rectTransform.anchorMax = new Vector2(1, 0.28f);
                line.rectTransform.sizeDelta = new Vector2(0, 2);
                line.rectTransform.anchoredPosition = Vector2.zero;
                int steps = Mathf.RoundToInt(to - from);
                for (int i = 0; i <= steps; i++)
                {
                    Image tick = FrontierUi.Picture(at, "Step " + i, FrontierMark.Disc, new Color(1, 1, 1, 0.7f), 6);
                    tick.rectTransform.anchorMin = tick.rectTransform.anchorMax = new Vector2(i / (float)steps, 0.28f);
                    tick.rectTransform.anchoredPosition = Vector2.zero;
                }

                Image ring = FrontierUi.Picture(at, "Ring", FrontierMark.Ring, Color.white, 32);
                ringAt = ring.rectTransform;
                Image dot = FrontierUi.Picture(ringAt, "Dot", FrontierMark.Disc, Color.white, 9);
                dot.rectTransform.anchoredPosition = Vector2.zero;
                says = FrontierUi.Bare(HudKit.Line(at, "Says", text, 15, FrontierUi.Plain, FontStyles.Normal, TextAlignmentOptions.Left));
                HudKit.PlaceTopLeft(says.rectTransform, 0, 0, new Vector2(320, 20));
                touch = at.gameObject.AddComponent<PersonTouch>();
                Action<PointerEventData> move = e =>
                {
                    if (RectTransformUtility.ScreenPointToLocalPointInRectangle(at, e.position, e.pressEventCamera, out Vector2 p)) moved(Mathf.Lerp(first, last, Mathf.Clamp01((p.x - at.rect.xMin) / width)));
                };
                touch.Down = e =>
                {
                    Pull(true);
                    move(e);
                };
                touch.Drag = move;
                touch.Up = e => Pull(false);
            }

            public void Show(bool on)
            {
                if (at.gameObject.activeSelf != on) at.gameObject.SetActive(on);
            }

            public void Lay(float x, float y, float w, float value, float dt)
            {
                width = w;
                at.Place(Vector2.zero, Vector2.zero, new Vector2(x, y), new Vector2(w, 48));
                ringAt.anchorMin = ringAt.anchorMax = new Vector2(Mathf.InverseLerp(first, last, value), 0.28f);
                ringAt.anchoredPosition = Vector2.zero;
            }
        }
    }

    /// <summary>Hears a pointer, a finger or a wheel on something of the interface.</summary>
    public sealed class PersonTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler, IScrollHandler, IPointerEnterHandler, IPointerExitHandler
    {
        public Action<PointerEventData> Down, Drag, Up;
        public Action<float> Scroll;

        /// <summary>It is held down now.</summary>
        public bool Held { get; private set; }

        /// <summary>What the pointer is over among all of these, or null.</summary>
        public static GameObject Over { get; private set; }

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left && e.button != PointerEventData.InputButton.Right) return;
            Held = true;
            Down?.Invoke(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (Held) Drag?.Invoke(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (!Held) return;
            Held = false;
            Up?.Invoke(e);
        }

        public void OnScroll(PointerEventData e)
        {
            // the wheel of the mouse itself: the interface counts it in other units on every system
            float y = Mouse.current != null ? Mouse.current.scroll.ReadValue().y : e.scrollDelta.y;
            if (Mathf.Abs(y) < 0.01f) y = e.scrollDelta.y;
            Scroll?.Invoke(Mathf.Clamp(Mathf.Abs(y) > 20 ? y / 120 : y, -4, 4));
        }

        public void OnPointerEnter(PointerEventData e) => Over = gameObject;

        public void OnPointerExit(PointerEventData e)
        {
            if (Over == gameObject) Over = null;
        }

        void OnDisable()
        {
            Held = false;
            if (Over == gameObject) Over = null;
        }
    }
}
