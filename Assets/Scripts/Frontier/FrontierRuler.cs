using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>Who owns more than the sea's height: the share of every land's adults and of the world's. One count for the ruler and the names.</summary>
    static class SeaShares
    {
        /// <summary>Of each land's adults, the share who own more, and how many adults that is.</summary>
        public static readonly float[] Share = new float[32];

        public static readonly double[] Count = new double[32];

        /// <summary>The same for all lands together.</summary>
        public static double World { get; private set; }

        public static double WorldCount { get; private set; }

        /// <summary>True for the year the curves were measured in; other years say "≈".</summary>
        public static bool Measured { get; private set; } = true;

        /// <summary>Raised when the shares changed.</summary>
        public static int Version { get; private set; }

        /// <summary>From here on the lists of fortunes are complete (dollars).</summary>
        static double listed;

        static readonly double[] atBillion = new double[32];
        static FrontierLand known;
        static double asked = -1;
        static float year;

        /// <summary>Counts for an amount in the year shown; free when nothing changed.</summary>
        public static void Ask(double dollars)
        {
            FrontierLand land = FrontierRoot.Land;
            if (land == known && Math.Abs(dollars - asked) < 1e-3 * asked + 1e-6 && year == land.Year) return;
            if (land != known)
            {
                known = land;
                listed = land.Summit.Count > 0 ? land.Summit.Min(r => r.bn) * 1e9 : double.PositiveInfinity;
                for (int i = 0; i < land.Zones.Count; i++) atBillion[i] = 0;
            }

            asked = dollars;
            year = land.Year;
            Measured = Mathf.Abs(year - FrontierLand.BaseYear) < 0.5f;
            double all = 0;
            WorldCount = 0;
            for (int i = 0; i < land.Zones.Count; i++)
            {
                double adults = land.Zones[i].adults * land.Population(i, year) / land.Population(i, FrontierLand.BaseYear);
                double n = More(land, i, dollars, adults);
                Count[i] = n;
                Share[i] = (float)(n / adults);
                WorldCount += n;
                all += adults;
            }

            World = WorldCount / all;
            Version++;
        }

        static double More(FrontierLand land, int zone, double dollars, double adults)
        {
            FrontierLand.ZoneFacts z = land.Zones[zone];
            double grown = land.Income(zone, land.Year), then = dollars / grown;
            if (then >= listed)
            {
                int n = 0;
                foreach (FrontierLand.Rich r in land.Summit)
                {
                    if (r.zone == z.id && r.bn * 1e9 > then) n++;
                }

                return n;
            }

            // from a billion up the number of billionaires is known, and the richest: a straight run between them
            if (then >= 1e9) return z.richest * 1e9 <= then ? 0 : z.billionaires * Math.Pow(then / 1e9, -Math.Log(z.billionaires) / Math.Log(z.richest));
            double share = Math.Pow(10, -land.RankOf(zone, dollars));
            if (then <= 1e7) return adults * share;
            // the curve's far end bends onto that number
            if (atBillion[zone] <= 0) atBillion[zone] = Math.Max(1, z.adults * Math.Pow(10, -land.RankOf(zone, 1e9 * grown)));
            return adults * share * Math.Pow(z.billionaires / atBillion[zone], 0.5 * Math.Log10(then / 1e7));
        }

        /// <summary>"60", "900", "12,000", "3.4 million": two digits, spelled out.</summary>
        public static string Rounded(double n)
        {
            if (n >= 100)
            {
                double p = Math.Pow(10, Math.Floor(Math.Log10(n)) - 1);
                n = Math.Round(n / p) * p;
            }

            return HudKit.FormatCount(Math.Max(1, Math.Round(n)));
        }

        /// <summary>One sentence on the whole world: "Half of all adults own less than this".</summary>
        public static string Sentence()
        {
            if (WorldCount < 0.5) return "Nobody owns this much";
            if (WorldCount < 1.5) return "One person owns more than this";
            if (WorldCount < 5e5) return (WorldCount < 45 && Measured ? "" : "≈") + Rounded(WorldCount) + " people own more than this";
            string about = Measured ? "" : "≈";
            if (World < 0.1) return about + "1 in " + Rounded(1 / World) + " adults owns more than this";
            int less = (int)Math.Round(100 * (1 - World));
            return less >= 48 && less <= 52 ? "Half of all adults own less than this" : about + less.ToString(CultureInfo.InvariantCulture) + "% of all adults own less than this";
        }
    }

    /// <summary>
    /// The frontier's ruler and legend: one thread of light at the left edge that stands in the world where the viewer looks,
    /// so its marks are true for the ground there. On it rides one ring, the only thing that moves the sea; once the viewer has
    /// a place of their own, the same ring moves the shore they want to reach.
    /// </summary>
    public sealed class FrontierRuler : GraphModule
    {
        public override int Order => 72;

        /// <summary>Under the HUD's blocks (40).</summary>
        const int SortingOrder = 38;

        /// <summary>Where the ruler stands on its canvas, from the top left.</summary>
        struct Slot
        {
            public float Line, Top, Bottom;

            /// <summary>The world from afar: where nothing owned lies, and the size of a step.</summary>
            public float Base, Step;
        }

        static readonly Slot Wide = new Slot { Line = 104, Top = 236, Bottom = 862, Base = 812, Step = 58 };
        static readonly Slot Tall = new Slot { Line = 82, Top = 226, Bottom = 644, Base = 610, Step = 40 };

        /// <summary>The height of a tall canvas of a phone as wide as 9 to 16, for which <see cref="Tall"/> is laid out.</summary>
        const float PhoneHigh = 889;

        /// <summary>How far down the canvas there is room for the ruler and its words: there the legend begins (FrontierReadout).</summary>
        internal static float Floor { get; set; } = 1e6f;

        /// <summary>So far below the ring the words beside it reach, at rest and, their sentence apart, with an amount.</summary>
        const float Asked = 36, Told = 42;

        /// <summary>The ruler is true to the ground where a step there is at least this tall; from afar the mountains are too low to read off and it stands enlarged.</summary>
        const float TrueFrom = 40, FarBelow = 28;

        /// <summary>
        /// Seen from right above a height has no length, and close to a slope the camera is often lifted there: the ruler leans
        /// back no further than this (the cosine of the camera's pitch).
        /// </summary>
        const float Lean = 0.5f;

        /// <summary>The distances (<see cref="Across"/>) between which the ruler fades out with the lands.</summary>
        const float FadeFrom = 13f, FadeTo = 16f;

        /// <summary>The camera's distance as a 16:9 screen would have it (<see cref="FrontierRoot.Across"/>).</summary>
        internal static float Across => FrontierRoot.Across;

        /// <summary>True while the camera looks at the lands. Turned to the clock's other times there is no sea to move.</summary>
        static bool OverLands => Mathf.Abs(FrontierRoot.Focus.x - 0.4f) < 9 && Mathf.Abs(FrontierRoot.Focus.z - 0.1f) < 6.5f;

        const float Radius = 13;

        /// <summary>Amount the sea climbs to once by itself, the first time the frontier opens.</summary>
        const double IntroDollars = 10_000;

        static readonly Color Water = new Color(0.76f, 0.81f, 0.88f), Shore = new Color(0.95f, 0.97f, 1f);

        sealed class Mark
        {
            public double Dollars;
            public float Steps, Alpha, Y;
            public bool Want, Major;
            public TextMeshProUGUI Text;
        }

        /// <summary>A word on the ruler's right: someone at their height, a stratum, a number of followers.</summary>
        sealed class Word
        {
            public TextMeshProUGUI Text;

            /// <summary>Its height in steps, or the stratum it names (from, to).</summary>
            public float Steps, From = float.NaN, To;

            /// <summary>The zone whose middle adult this is (-1: none).</summary>
            public int Zone = -1;

            public bool Dot;

            /// <summary>A number of followers.</summary>
            public bool Followers => !Dot && float.IsNaN(From);

            /// <summary>It is known of today only and goes in other years.</summary>
            public bool Now;

            /// <summary>True for a stratum whose words have no air around them: they wait.</summary>
            public bool Crowded;

            public float Alpha, Y, Half, Quiet = 1;
        }

        GraphRoot root;
        Canvas canvas;
        CanvasGroup group, said, asking;
        RectTransform canvasRect, column, block, ringRect, hot;
        RulerInk ink;
        Image scrim, shade, ringImage, core, glow;
        readonly Image[] ripples = new Image[2];
        readonly List<Mark> marks = new List<Mark>();
        readonly List<Word> words = new List<Word>();
        Word self;
        TextMeshProUGUI amount, sentence, hint, ask, truth;
        Button rest;
        TextMeshProUGUI restText, tens, real;
        Slot slot = Wide;
        bool loaded, tall;
        float floor;

        // the vertical through the focus on the canvas: height above the focus to pixels
        float alpha, exact, lift, footing, depth, up, across, middle, scale;

        // the ring
        bool dragging, pressed, moved, used, goalUsed;
        float grab, press, ringY, ringAlpha;
        bool asksGoal;
        double shownAmount = -1;
        string goalLine;
        int sharesShown = -1;
        Pick you;
        float youSteps;

        static bool introduced;
        static bool forced;
        float intro = -1, settled;
        bool mine;

        public override void Init(GraphRoot graphRoot)
        {
            root = graphRoot;
            FrontierShots.Setting("intro", v =>
            {
                forced = v == "1";
                settled = 0;
                intro = 1;
            });
            FrontierShots.Setting("used", v => used = v == "1");
        }

        public override void OnLoaded(GraphRoot graphRoot)
        {
            if (!FrontierRoot.Ready) return;
            Build();
            Relay();
            FrontierState.SeaChanged += OnSea;
            FrontierState.LensChanged += OnLens;
            loaded = true;
        }

        void OnDestroy()
        {
            FrontierState.SeaChanged -= OnSea;
            FrontierState.LensChanged -= OnLens;
        }

        void OnLens(Lens lens)
        {
            Ebb(lens == Lens.People);
            Relay();
        }

        /// <summary>The sea tells who owns more: when another question is asked, or one goes back to the clock, it falls. Where people stand it is back at the viewer's feet, once they have a place.</summary>
        void Ebb(bool people)
        {
            wished = float.NaN;
            if (intro > 0)
            {
                introduced = true;
                settled = 100;
            }

            intro = 0;
            FrontierState.Sea = people && FrontierState.You != null ? youSteps : 0;
        }

        /// <summary>The viewer was over the lands a frame ago.</summary>
        bool wasHere;

        void OnSea(float s)
        {
            if (mine) return;
            intro = 0;
            wished = float.NaN;
        }

        // ------------------------------------------------------------------ building

        void Build()
        {
            canvas = UiFactory.CreateCanvas("Frontier ruler", SortingOrder, transform);
            canvasRect = (RectTransform)canvas.transform;
            group = canvas.gameObject.AddComponent<CanvasGroup>();

            scrim = Picture(canvasRect, "Scrim", RulerInk.SideSprite, new Color(0.012f, 0.013f, 0.018f, 1));
            shade = Picture(canvasRect, "Shade", RulerInk.SoftSprite, new Color(0.012f, 0.013f, 0.018f, 1));

            column = UiFactory.Rect(canvasRect, "Column");
            block = UiFactory.Rect(canvasRect, "Ring words");
            LabelSystem.KeepClear(column);
            LabelSystem.KeepClear(block);

            // the thread takes the pointer: a click on a mark sends the sea there, a drag on it moves the ring
            hot = Hot(canvasRect, "Thread", OnPress, OnMove, OnRelease);

            ink = UiFactory.Rect(canvasRect, "Ink").gameObject.AddComponent<RulerInk>();
            ink.rectTransform.Fill();
            ink.raycastTarget = false;
            ink.Draw = DrawThread;

            FrontierLand land = FrontierRoot.Land;
            Person(land, "typical African", "AFR");
            Person(land, "typical Indian", "IND");
            Person(land, "typical American", "USA");
            Word rich = Add("richest person", GraphStyle.Text, 0);
            rich.Dot = rich.Now = true;
            rich.Steps = FrontierLaw.Money(land.Summit.Count > 0 ? land.Summit[0].bn * 1e9 : 8e11);
            Stratum("live on\nwhat they earn", GraphStyle.Text, 0, FrontierLaw.HighGround);
            Stratum("live on\nwhat they own", FrontierLaw.Gilt, FrontierLaw.HighGround, FrontierLaw.Air);
            Stratum("the air: owners,\ncompanies,\nthe famous", FrontierLaw.Attention, FrontierLaw.Air, 9);
            words[words.Count - 1].Now = true;
            Word some = Add("1 million\nfollowers", FrontierLaw.Attention, FrontierLaw.Followers(1e6)), most = Add("1 billion\nfollowers", FrontierLaw.Attention, FrontierLaw.Followers(1e9));
            some.Quiet = most.Quiet = 0.5f;
            some.Now = most.Now = true;

            self = Add("you", Color.white, 0);
            self.Dot = true;

            // on a canvas of its own: it moves every frame, the words beside it do not
            RectTransform moving = UiFactory.Rect(canvasRect, "Ring canvas");
            moving.Fill();
            moving.gameObject.AddComponent<Canvas>();
            moving.gameObject.AddComponent<GraphicRaycaster>();
            glow = Picture(moving, "Glow", RulerInk.SoftSprite, Water);
            for (int i = 0; i < ripples.Length; i++) ripples[i] = Picture(moving, "Ripple", RulerInk.RingSprite, Water);
            ringRect = Hot(moving, "Ring", OnGrab, OnMove, OnRelease);
            ringImage = Picture(ringRect, "Circle", RulerInk.RingSprite, Water);
            core = Picture(ringRect, "Core", RulerInk.DiscSprite, Water);

            // groups fade these: a sign the font lacks ("≈") is drawn by a child that does not follow its text's own alpha
            said = Group("Said");
            asking = Group("Asking");
            amount = HudKit.Line(said.transform, "Amount", "", 21, Color.white, FontStyles.Normal, TextAlignmentOptions.Left);
            sentence = UiFactory.Text(said.transform, "Sentence", "", HudKit.SizeBody, GraphStyle.Text, TextAlignmentOptions.TopLeft);
            hint = HudKit.Line(asking.transform, "Hint", "Drag the sea", 19, Color.white, FontStyles.Normal, TextAlignmentOptions.Left);
            ask = UiFactory.Text(asking.transform, "Ask", "Where do you stand?", HudKit.SizeBody, GraphStyle.Text, TextAlignmentOptions.TopLeft);
            rest = HudKit.Button(canvasRect, "Rest", "let it fall", HudKit.SizeSmall, LetGo);
            restText = rest.GetComponentInChildren<TextMeshProUGUI>();

            tens = Choice("steps of ten", false);
            real = Choice("true height", true);
            truth = UiFactory.Text(canvasRect, "Truth", "At true height,\neveryone you know\nlies flat.", HudKit.SizeBody, Color.white, TextAlignmentOptions.Left);
        }

        CanvasGroup Group(string name)
        {
            RectTransform rt = UiFactory.Rect(canvasRect, name);
            rt.Fill();
            CanvasGroup g = rt.gameObject.AddComponent<CanvasGroup>();
            g.blocksRaycasts = g.interactable = false;
            return g;
        }

        void Person(FrontierLand land, string text, string zone)
        {
            Word w = Add(text, GraphStyle.Text, 0);
            w.Zone = land.ZoneOf(zone);
            w.Dot = true;
        }

        void Stratum(string text, Color color, float from, float to)
        {
            Word w = Add(text, color, 0.5f * (from + to));
            w.From = from;
            w.To = to;
            w.Quiet = 0.85f;
        }

        Word Add(string text, Color color, float steps)
        {
            TextMeshProUGUI t = HudKit.Line(canvasRect, text, text, HudKit.SizeSmall, color, FontStyles.Normal, TextAlignmentOptions.Left);
            t.lineSpacing = -12;
            Word w = new Word { Text = t, Steps = steps, Y = float.NaN, Half = 0.5f * HudKit.FitText(t).y };
            t.canvasRenderer.SetAlpha(0);
            words.Add(w);
            return w;
        }

        TextMeshProUGUI Choice(string text, bool value)
        {
            RectTransform area = Hot(canvasRect, text, null, null, _ =>
            {
                if (FrontierState.TrueHeight == value) return;
                FrontierState.TrueHeight = value;
                FrontierSky.Stoop(value);
            });
            TextMeshProUGUI t = HudKit.Line(area, "Label", text, HudKit.SizeSmall, Color.white, FontStyles.Normal, TextAlignmentOptions.Left);
            t.rectTransform.Fill();
            return t;
        }

        static Image Picture(Transform parent, string name, Sprite sprite, Color color)
        {
            Image i = UiFactory.Rect(parent, name).gameObject.AddComponent<Image>();
            i.sprite = sprite;
            i.color = color;
            i.raycastTarget = false;
            return i;
        }

        static RectTransform Hot(Transform parent, string name, Action<PointerEventData> down, Action<PointerEventData> drag, Action<PointerEventData> up)
        {
            RectTransform rt = UiFactory.Rect(parent, name);
            Image i = rt.gameObject.AddComponent<Image>();
            i.color = Color.clear;
            RulerTouch t = rt.gameObject.AddComponent<RulerTouch>();
            t.Down = down;
            t.Drag = drag;
            t.Up = up;
            return rt;
        }

        /// <summary>Places what never moves, for the screen's shape.</summary>
        void Relay()
        {
            tall = ScreenLayout.IsPortrait;
            slot = tall ? Tall : Wide;
            floor = Floor;
            if (tall)
            {
                // on a longer screen the foot of the ruler goes down with the page's: its ring stays off the lands, which stand as on a shorter one
                float more = Mathf.Max(0, canvasRect.rect.height - PhoneHigh);
                slot.Bottom += more;
                slot.Base += more;
                // the amounts stand left of the thread: it stands far enough in that the widest is 24 px from the edge
                slot.Line = Mathf.Max(slot.Line, HudKit.PortraitMargin + HudKit.Measure(tens, "$100 million").x + 13);
            }

            slot.Bottom = Mathf.Min(slot.Bottom, floor - Asked);
            float x = slot.Line;
            Put(scrim.rectTransform, 0, slot.Top - 110, x + (tall ? 30 : 200), slot.Bottom - slot.Top + 190);
            // a tall screen has no words on the thread's right, but for those that say how many follow
            Put(column, 20, slot.Top - 40, x + (!tall ? 104 : FrontierState.Lens == Lens.Attention ? 48 : -10), slot.Bottom - slot.Top + 40);
            // it takes no more of a tall screen than a thumb needs: the lands begin right beside it
            Put(hot, 20, slot.Top, tall ? x - 6 : x + 6, slot.Bottom - slot.Top + 12);
            float w = HudKit.Measure(tens, tens.text).x;
            Put((RectTransform)tens.transform.parent, 24, slot.Top - 40, w + 6, 26);
            Put((RectTransform)real.transform.parent, 24 + w + 12, slot.Top - 40, HudKit.Measure(real, real.text).x + 6, 26);
            foreach (Word s in words) s.Y = float.NaN;
        }

        static void Put(RectTransform rt, float x, float y, float w, float h) => HudKit.PlaceTopLeft(rt, x, y, new Vector2(w, h));

        static void Centre(RectTransform rt, float x, float y, float size) =>
            rt.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(x, -y), new Vector2(size, size));

        /// <summary>A text with its left or right middle at a point.</summary>
        static void Put(TextMeshProUGUI t, float x, float y, bool right = false)
        {
            RectTransform rt = t.rectTransform;
            Vector2 at = new Vector2(x, -y), pivot = new Vector2(right ? 1 : 0, 0.5f);
            // a text that stays costs its canvas nothing
            if (rt.pivot == pivot && rt.anchorMin == Vector2.up && (rt.anchoredPosition - at).sqrMagnitude < 1e-3f) return;
            rt.anchorMin = rt.anchorMax = Vector2.up;
            rt.pivot = pivot;
            rt.anchoredPosition = at;
        }

        static void Fade(TextMeshProUGUI t, float a)
        {
            // all the way to nothing: on this dark ground the faintest rest of a word still shows
            if (a < 0.004f) a = 0;
            float was = t.canvasRenderer.GetAlpha();
            if (Mathf.Abs(was - a) > 0.002f || a == 0 && was > 0) t.canvasRenderer.SetAlpha(a);
        }

        // ------------------------------------------------------------------ the scale

        /// <summary>
        /// The share of the way from the camera to its target that is in sight, and as it is eased to: 1, or less where a nearer
        /// slope stands in between. The scale stands where the viewer's eye meets the ground, not behind it.
        /// </summary>
        float open = 1;

        /// <summary>That share, not eased: where the middle of the picture meets the ground.</summary>
        internal static float InSight { get; private set; } = 1;

        int looked = -1;

        /// <summary>The eye and what it looks at, from the rig itself: the root's own are a frame old when the camera has just jumped.</summary>
        void Sight(out Vector3 eye, out Vector3 focus)
        {
            eye = FrontierRoot.ToFrontier(root.Rig.Cam.transform.position);
            focus = FrontierRoot.ToFrontier(root.Rig.Pose.Target);
        }

        void LookAhead(float dt)
        {
            int stand = root.Rig.Version + FrontierRoot.Version;
            if (stand != looked)
            {
                looked = stand;
                Sight(out Vector3 eye, out Vector3 focus);
                InSight = root.Rig.Pose.Distance < 1 ? Open(FrontierRoot.Land, eye, focus) : 1;
            }

            open = Mathf.Lerp(open, InSight, 1 - Mathf.Exp(-8 * dt));
        }

        static float Open(FrontierLand land, Vector3 eye, Vector3 focus)
        {
            // the target's own slope, in the last eighth, is not in its way; nor is what rises a few pixels into it
            const int strides = 32, last = 28;
            float step = FrontierLaw.StepHeight * land.Lift, spare = 0.012f * (focus - eye).magnitude;
            for (int k = 2; k <= last; k++)
            {
                if (!Blocked(land, Vector3.Lerp(eye, focus, (float)k / strides), step, spare)) continue;
                float lo = (float)(k - 1) / strides, hi = (float)k / strides;
                for (int i = 0; i < 6; i++)
                {
                    float mid = 0.5f * (lo + hi);
                    if (Blocked(land, Vector3.Lerp(eye, focus, mid), step, 0)) hi = mid;
                    else lo = mid;
                }

                return hi;
            }

            return 1;
        }

        static bool Blocked(FrontierLand land, Vector3 p, float step, float spare) => FrontierLaw.Shown(GroundUnder(land, p)) * step > p.y + spare;

        /// <summary>The height of the ground under a place, in steps; below 0 where there is none.</summary>
        static float GroundUnder(FrontierLand land, Vector3 p)
        {
            int tile = land.TileAt(new Vector2(p.x, p.z), out Vector2 m, out _);
            return tile < 0 ? -1 : land.StepsDrawn(land.Tiles[tile].Zone, FrontierLaw.GroundRank(land.Rank(tile, m).x));
        }

        /// <summary>Reads the camera: how heights over the place it looks at fall on the canvas.</summary>
        void Measure()
        {
            Camera cam = root.Rig.Cam;
            Transform t = cam.transform;
            FrontierLand land = FrontierRoot.Land;
            Vector3 focus = Vector3.Lerp(t.position, root.Rig.Pose.Target, open);
            Vector3 at = t.InverseTransformPoint(focus), rise = t.InverseTransformDirection(FrontierRoot.Transform.up);
            float unit = Mathf.Max(UiFactory.CanvasScale, 1e-4f);
            footing = FrontierRoot.ToFrontier(focus).y;
            lift = FrontierLaw.StepHeight * land.Lift;
            scale = FrontierRoot.PixelsAtOne / unit;
            depth = at.z;
            middle = 0.5f * UiFactory.CanvasSize.y - scale * at.y / Mathf.Max(at.z, 1e-5f);
            up = rise.y;
            across = rise.z;
            if (up < Lean)
            {
                up = Lean;
                across = Mathf.Sign(across) * Mathf.Sqrt(1 - Lean * Lean);
            }

            float step = scale * lift * up / Mathf.Max(depth, 1e-5f);
            // a headset's panels hang in front of the world, not on it
            exact = Xr.XrSession.Active ? 0 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Log(FarBelow), Mathf.Log(TrueFrom), Mathf.Log(Mathf.Max(step, 1e-3f))));
        }

        /// <summary>How far down the canvas a height stands.</summary>
        float At(float steps)
        {
            float shown = FrontierLaw.Shown(steps), far = slot.Base - slot.Step * shown;
            if (exact <= 0) return far;
            float rise = shown * lift - footing, z = depth + rise * across;
            float near = z < 0.06f * depth ? -1e5f : middle - scale * rise * up / z;
            return exact >= 1 ? near : Mathf.Lerp(far, near, exact);
        }

        /// <summary>The height that stands so far down the canvas.</summary>
        float StepsAt(float y)
        {
            float lo = 0, hi = FrontierLaw.Top;
            for (int i = 0; i < 28; i++)
            {
                float mid = 0.5f * (lo + hi);
                if (At(mid) > y) lo = mid;
                else hi = mid;
            }

            return 0.5f * (lo + hi);
        }

        // ------------------------------------------------------------------ the marks

        static readonly double[] First = { 1e6, 1e9, 1e12, 1e4, 1e3, 1e5 };
        static readonly double[][] Between =
        {
            new double[] { 1 }, new double[] { 5 }, new double[] { 2 }, new double[] { 3 }, new double[] { 7 },
            new double[] { 1.5, 4, 6, 8 }, new[] { 2.5, 9 }, new[] { 1.2, 1.8 }
        };

        readonly List<float> taken = new List<float>();

        /// <summary>Chooses the marks in sight: round amounts, as many as stand well apart.</summary>
        void ChooseMarks()
        {
            foreach (Mark m in marks) m.Want = false;
            taken.Clear();
            float low = StepsAt(slot.Bottom), high = StepsAt(slot.Top);
            double from = FrontierLaw.Dollars(low), to = FrontierLaw.Dollars(high);
            float perStep = (slot.Bottom - slot.Top) / Mathf.Max(high - low, 1e-5f);
            if (high - low < 0.5f && FrontierRoot.True < 0.5f)
            {
                // for a moment of a flight no height at all may lie between the ruler's ends: nothing to count through
                if (to - from <= 1e-6 * to) return;
                // so close that the amounts in sight are nearly even: every so many dollars
                if (!(to - from > 1e-7 * Math.Max(1, Math.Abs(to)))) return; // for a moment of a flight nothing lies between them
                double wide = (to - from) / 7, p = Math.Pow(10, Math.Floor(Math.Log10(Math.Max(wide, 1e-6))));
                double every = wide / p < 1.5 ? p : wide / p < 3.5 ? 2 * p : wide / p < 7.5 ? 5 * p : 10 * p;
                double first = Math.Ceiling(from / every);
                for (int i = 0; i < 16 && (first + i) * every <= to; i++) Take((first + i) * every, 26, (first + i) % 5 == 0);
                return;
            }

            if (FrontierRoot.True > 0.5f)
            {
                // at true height even a billion lies on the ground
                Take(1e12, 24, true);
                Take(1e9, 24, true);
                for (int n = 2; n <= 5; n++) Take(n * 1e12, 54, false);
                return;
            }

            foreach (double d in First) Take(d, 24, true);

            if (perStep < 80) return;
            int least = Math.Max(2, (int)Math.Floor(Math.Log10(Math.Max(from, 100)))), most = (int)Math.Ceiling(Math.Log10(Math.Max(to, 1000)));
            for (int l = 0; l < Between.Length; l++)
            {
                foreach (double k in Between[l])
                {
                    for (int n = least; n <= most; n++) Take(k * Math.Pow(10, n), l == 0 ? 40 : 54, l == 0);
                }
            }
        }

        void Take(double dollars, float gap, bool major)
        {
            float steps = FrontierLaw.Money(dollars), y = At(steps);
            if (y < slot.Top - 4 || y > slot.Bottom + 4) return;
            foreach (float t in taken)
            {
                if (Mathf.Abs(t - y) < gap) return;
            }

            Mark free = null;
            foreach (Mark m in marks)
            {
                if (Math.Abs(m.Dollars - dollars) < 1e-6 * dollars)
                {
                    m.Want = true;
                    m.Major = major;
                    taken.Add(y);
                    return;
                }

                if (free == null && !m.Want && m.Alpha <= 0) free = m;
            }

            if (free == null)
            {
                if (marks.Count >= 40) return;
                free = new Mark { Text = HudKit.Line(canvasRect, "Mark", "", HudKit.SizeSmall, GraphStyle.Text, FontStyles.Normal, TextAlignmentOptions.Right) };
                free.Text.transform.SetSiblingIndex(ink.transform.GetSiblingIndex() + 1);
                marks.Add(free);
            }

            free.Dollars = dollars;
            free.Steps = steps;
            free.Want = true;
            free.Major = major;
            free.Alpha = 0;
            free.Text.text = Say(dollars);
            free.Text.canvasRenderer.SetAlpha(0);
            taken.Add(y);
        }

        /// <summary>"$10,000", "$1 million", "$2.5 billion".</summary>
        public static string Say(double dollars, int digits = 6)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            if (dollars > 0 && digits < 6)
            {
                double p = Math.Pow(10, Math.Floor(Math.Log10(dollars)) + 1 - digits);
                dollars = Math.Round(dollars / p) * p;
            }

            if (dollars >= 0.9999e12) return "$" + (dollars / 1e12).ToString("0.####", c) + " trillion";
            if (dollars >= 0.9999e9) return "$" + (dollars / 1e9).ToString("0.####", c) + " billion";
            if (dollars >= 0.9999e6) return "$" + (dollars / 1e6).ToString("0.####", c) + " million";
            return "$" + Math.Round(dollars).ToString("N0", c);
        }

        // ------------------------------------------------------------------ the pointer

        float Canvas(PointerEventData e)
        {
            RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRect, e.position, e.pressEventCamera, out Vector2 p);
            return 0.5f * canvasRect.rect.height - p.y;
        }

        void OnGrab(PointerEventData e)
        {
            intro = 0;
            pressed = dragging = true;
            moved = false;
            press = Canvas(e);
            grab = press - ringY;
        }

        void OnPress(PointerEventData e)
        {
            pressed = true;
            dragging = moved = false;
            press = Canvas(e);
            grab = 0;
        }

        void OnMove(PointerEventData e)
        {
            float y = Canvas(e);
            if (!moved && Mathf.Abs(y - press) < 4) return;
            moved = dragging = true;
            intro = 0;
            if (you != null) goalUsed = true;
            else used = true;
            Pull(Snap(y - grab));
        }

        void OnRelease(PointerEventData e)
        {
            if (pressed && !moved && !dragging)
            {
                Mark near = Nearest(press, 13);
                used |= you == null;
                goalUsed |= you != null;
                Pull(near != null ? near.Dollars : Snap(press));
            }

            pressed = dragging = moved = false;
        }

        Mark Nearest(float y, float reach)
        {
            Mark best = null;
            foreach (Mark m in marks)
            {
                if (!m.Want || Mathf.Abs(m.Y - y) >= reach) continue;
                reach = Mathf.Abs(m.Y - y);
                best = m;
            }

            return best;
        }

        /// <summary>The amount under a height of the canvas, rounded to what the eye can tell apart there; round marks hold it a little.</summary>
        double Snap(float y)
        {
            Mark near = Nearest(y, 4);
            if (near != null) return near.Dollars;
            float s = StepsAt(y);
            double d = FrontierLaw.Dollars(s);
            if (d < 100) return 0;
            float perStep = (At(s) - At(s + 0.01f)) * 100;
            int digits = 2 + Mathf.Clamp(Mathf.RoundToInt(Mathf.Log10(Mathf.Max(perStep, 1) / 60)), 0, 3);
            double p = Math.Pow(10, Math.Floor(Math.Log10(d)) + 1 - digits);
            return Math.Round(d / p) * p;
        }

        /// <summary>Sends the water (or the goal's shore) to an amount.</summary>
        void Pull(double dollars)
        {
            float s = FrontierLaw.Money(dollars);
            if (you != null)
            {
                FrontierState.Goal = s;
                return;
            }

            // close up a pull moves the water by a step at most from the ground the viewer looks at
            if (Near(out float here, out float most)) s = s > most ? Even(most) : Mathf.Max(s, Even(here - 1));
            wished = float.NaN;
            FrontierState.Sea = s;
        }

        /// <summary>The nearest amount of two digits at or under a height.</summary>
        static float Even(float steps)
        {
            double d = FrontierLaw.Dollars(steps);
            if (d < 1) return 0;
            double p = Math.Pow(10, Math.Floor(Math.Log10(d)) - 1);
            return FrontierLaw.Money(Math.Floor(d / p) * p);
        }

        /// <summary>Close to the ground: its height where the viewer looks, and the height the water keeps under, so it never closes over them.</summary>
        bool Near(out float here, out float most)
        {
            here = 0;
            most = FrontierLaw.Top;
            if (FrontierRoot.Distance >= 1 || exact < 0.99f || FrontierRoot.True > 0.01f) return false;
            Sight(out Vector3 eye, out Vector3 focus);
            here = Mathf.Max(0, GroundUnder(FrontierRoot.Land, Vector3.Lerp(eye, focus, open)));
            most = Mathf.Max(0.05f, Mathf.Min(here + 1, here + 0.7f * (eye.y / lift - here)));
            return true;
        }

        /// <summary>The height the water had before it gave way to a camera that came down under it (NaN: it has not).</summary>
        float wished = float.NaN;

        /// <summary>Water that stands over the place the viewer comes down to gives way, and is back when they leave.</summary>
        void GiveWay()
        {
            if (dragging || you != null) return;
            bool near = Near(out _, out float most);
            float sea = FrontierState.Sea;
            if (near && sea > most + 0.01f)
            {
                if (float.IsNaN(wished)) wished = sea;
                Fall(Even(most));
            }
            else if (!float.IsNaN(wished))
            {
                float back = near ? Mathf.Min(wished, Even(most)) : wished;
                if (back > sea + 0.01f) Fall(back);
                if (back >= wished) wished = float.NaN;
            }
        }

        void Fall(float steps)
        {
            mine = true;
            FrontierState.Sea = steps;
            mine = false;
        }


        void LetGo()
        {
            wished = float.NaN;
            if (you != null) FrontierState.Goal = 0;
            else FrontierState.Sea = 0;
        }

        // ------------------------------------------------------------------ every frame

        void LateUpdate()
        {
            if (!loaded || root == null || !FrontierRoot.Ready) return;
            if (wasHere != FrontierRoot.Here)
            {
                wasHere = FrontierRoot.Here;
                if (!wasHere || FrontierState.You != null) Ebb(wasHere && FrontierState.Lens == Lens.People);
            }

            float d = FrontierRoot.Distance, dt = GraphTime.Delta;
            float want = !FrontierRoot.Here || FrontierCardPanel.Covers ? 0 : FrontierRoot.Presence * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FadeFrom, FadeTo, Across)));
            alpha = Mathf.MoveTowards(alpha, want, 3 * dt);
            bool on = alpha > 0.002f && !FrontierShots.Bared && !FrontierShots.CleanHud;
            if (canvas.enabled != on)
            {
                canvas.enabled = on;
                column.gameObject.SetActive(on);
                if (!on) block.gameObject.SetActive(false);
                looked = -1;
                InSight = 1;
            }

            if (!on) return;
            if (tall != ScreenLayout.IsPortrait || floor != Floor) Relay();
            group.alpha = alpha;
            group.blocksRaycasts = alpha > 0.5f;
            Introduce(dt);
            Follow();
            LookAhead(dt);
            Measure();
            GiveWay();
            SeaShares.Ask(FrontierLaw.Dollars(FrontierRoot.Sea));
            ChooseMarks();
            PlaceMarks(dt);
            PlaceRing(dt);
            PlaceWords(dt);
            PlaceSwitch(dt);
            float close = 1 - Mathf.InverseLerp(2, 6, d);
            // where every light is one person, as dots or as heads, the amounts would stand on bright things: the dark comes deeper and
            // reaches farther, as behind the foot
            among = Mathf.MoveTowards(among, FrontierRoot.HeadsStand || FrontierRoot.PeoplePerLight <= 1 ? 1 : 0, 3 * dt);
            scrim.color = Alpha(scrim.color, Mathf.Lerp(Mathf.Lerp(0.5f, 0.82f, close), 0.98f, among));
            float reach = (slot.Line + (tall ? 30 : 200)) * (1 + 0.6f * among);
            if (Mathf.Abs(scrim.rectTransform.sizeDelta.x - reach) > 0.5f) scrim.rectTransform.sizeDelta = new Vector2(reach, scrim.rectTransform.sizeDelta.y);
            float sum = At(0) + 1.7f * At(3) + 0.61f * At(6) + 0.37f * At(9) + 3.1f * At(FrontierRoot.Sea) + 977 * FrontierRoot.True + 0.9f * ringY + 0.53f * Ceiling + (you != null ? 555 : 0);
            foreach (Mark m in marks) sum += m.Alpha * (m.Y + (m.Major ? 1300 : 900));
            foreach (Word w in words) sum += w.Alpha > 0 && !float.IsNaN(w.Y) ? w.Alpha * (w.Y + 700) : 0;
            if (Mathf.Abs(sum - drawn) < 0.02f) return;
            drawn = sum;
            ink.SetVerticesDirty();
        }

        /// <summary>How far the dark behind the scale has come for the single lights, 0 to 1.</summary>
        float among;

        /// <summary>What the thread was last drawn from, as one number.</summary>
        float drawn = float.NaN;

        /// <summary>The first time the frontier opens, the water climbs once by itself and sinks back: the hand sees what it can do.</summary>
        void Introduce(float dt)
        {
            if (introduced && !forced) return;
            if (FrontierRoot.Presence < 0.99f || !OverLands || Across > FadeFrom || FrontierState.Lens != Lens.People) return;
            if (!forced && SmokeChecks.ShotsDir != null)
            {
                introduced = true;
                return;
            }

            if (forced && settled > 90) settled = 0;
            settled += dt;
            if (settled < 1.4f) return;
            if (intro < 0) intro = 1;
            float t = settled - 1.4f, top = FrontierLaw.Money(IntroDollars);
            const float rise = 2.6f, hold = 2.2f, fall = 2.2f;
            float s = t < rise ? Mathf.SmoothStep(0, top, t / rise) : t < rise + hold ? top : Mathf.SmoothStep(top, 0, (t - rise - hold) / fall);
            // the state takes no step smaller than a tenth of this: the last one goes all the way down
            if (s < 1e-3f) s = 0;
            if (intro > 0) Fall(s);
            if (intro > 0 && t < rise + hold + fall) return;
            introduced = true;
            forced = false;
            intro = 0;
            settled = 100;
        }

        /// <summary>The viewer's own place came or went: the sea rests at their height and the ring asks where they want to stand.</summary>
        void Follow()
        {
            Pick now = FrontierState.You;
            // the pick may stay while the amount changes, and may change while the amount stays: the amount decides
            float steps = now == null ? 0 : now.Data is FrontierPerson p ? Mathf.Max(0, FrontierLaw.Money(p.Wealth)) : float.IsNaN(now.Steps) ? 0 : now.Steps;
            bool same = now == null == (you == null) && Mathf.Abs(steps - youSteps) < 1e-3f;
            you = now;
            if (same) return;
            shownAmount = -1;
            youSteps = steps;
            if (you != null) FrontierState.Sea = youSteps;
        }

        void PlaceMarks(float dt)
        {
            float sea = FrontierRoot.Sea;
            foreach (Mark m in marks)
            {
                m.Alpha = Mathf.MoveTowards(m.Alpha, m.Want ? 1 : 0, 6 * dt);
                m.Y = At(m.Steps);
                Put(m.Text, slot.Line - 13, m.Y, true);
                // what lies under the water steps back
                float dry = (m.Steps < sea - 0.02f ? 0.55f : 1) * Mathf.Max(FrontierRoot.True, Mathf.Clamp01((Mathf.Abs(m.Y - ringY) - 7) / 9));
                Fade(m.Text, m.Alpha * Edge(m.Y) * dry * (m.Major ? 0.95f : Mathf.Lerp(0.55f, 0.9f, among)));
            }
        }

        /// <summary>1 inside the slot, fading out over its ends.</summary>
        float Edge(float y) => Mathf.Clamp01((y - Ceiling + 12) / 24) * Mathf.Clamp01((slot.Bottom + 14 - y) / 24);

        /// <summary>On a phone the walk's row stands over the ruler's upper end, the lower the longer the sentence: what lies under it waits.</summary>
        float Ceiling => tall && FrontierWalk.Running ? Mathf.Max(slot.Top, FrontierWalk.RowAt.y + 50) : slot.Top;

        readonly List<Word> order = new List<Word>();

        /// <summary>The least room over and under a stratum's words, in canvas units.</summary>
        const float Air = 5;

        void PlaceWords(float dt)
        {
            FrontierLand land = FrontierRoot.Land;
            bool people = FrontierState.Lens == Lens.People, attention = FrontierState.Lens == Lens.Attention;
            float slide = 1 - Mathf.Exp(-10 * dt), flat = FrontierRoot.True;
            order.Clear();
            foreach (Word w in words)
            {
                if (w.Zone >= 0) w.Steps = land.Steps(w.Zone, 0.30103f);
                else if (w == self) w.Steps = youSteps;
                float y = At(w.Steps);
                if (!float.IsNaN(w.From))
                {
                    // a stratum's words stand in the middle of what is in sight of it
                    float top = Mathf.Max(At(w.To), slot.Top + 8), bottom = Mathf.Min(At(w.From), slot.Bottom - 8);
                    y = bottom - top < 2.4f * w.Half ? float.NaN : 0.5f * (top + bottom);
                }

                // (a tall screen has room on this side only for what the question is about: how many follow)
                bool seen = !float.IsNaN(y) && y > slot.Top - 2 && y < slot.Bottom + 2 && (!tall || attention && w.Followers) && (w != self || you != null && FrontierState.Goal > 0);
                w.Y = !seen ? float.NaN : y;
                w.Crowded = false;
                if (seen) order.Add(w);
            }

            if (you != null && !float.IsNaN(self.Y) && self.Y + self.Half > blockTop - 3 && self.Y - self.Half < blockBottom + 3) self.Y = blockBottom + self.Half + 4;
            // from the ground up; few and nearly in order already, so by hand and without a comparer's garbage
            for (int i = 1; i < order.Count; i++)
            {
                Word w = order[i];
                int k = i;
                for (; k > 0 && order[k - 1].Y < w.Y; k--) order[k] = order[k - 1];
                order[k] = w;
            }

            // a stratum's words stand only where there is air around them
            for (int i = order.Count - 1; i >= 0; i--)
            {
                Word w = order[i];
                if (float.IsNaN(w.From)) continue;
                float below = i > 0 ? order[i - 1].Y - order[i - 1].Half - w.Y - w.Half : Air, above = i + 1 < order.Count ? w.Y - w.Half - order[i + 1].Y - order[i + 1].Half : Air;
                if (below >= Air && above >= Air) continue;
                w.Crowded = true;
                order.RemoveAt(i);
            }

            // names that would touch step apart a little; the lights on the thread stay at their true heights
            for (int k = 0; k < 8; k++)
            {
                for (int i = 1; i < order.Count; i++)
                {
                    Word below = order[i - 1], above = order[i];
                    float over = below.Half + above.Half + 1 - (below.Y - above.Y);
                    if (over <= 0) continue;
                    below.Y += 0.5f * over;
                    above.Y -= 0.5f * over;
                }
            }

            foreach (Word w in words)
            {
                bool stratum = !float.IsNaN(w.From), followers = w.Followers;
                float want = float.IsNaN(w.Y) || w.Crowded ? 0 : w.Quiet;
                if (followers) want *= attention ? 2 : people ? 1 : 0.4f;
                else if (attention) want *= 0.4f;
                else if (!people) want *= stratum ? 0 : 0.5f;
                if (stratum || followers) want *= 1 - flat;
                // these are read where the lands end: a world that has stepped aside for a card lies under them
                if (w.Now) want *= Mathf.InverseLerp(0.2f, 0.8f, FrontierSky.Today) * (1 - Mathf.InverseLerp(60, 120, FrontierCardPanel.Stepped));
                // the ring's own words come first
                if (want > 0 && w != self && w.Y + w.Half > blockTop - 3 && w.Y - w.Half < blockBottom + 3) want = 0;
                w.Alpha = Mathf.MoveTowards(w.Alpha, Mathf.Min(1, want), 5 * dt);
                if (float.IsNaN(w.Y))
                {
                    Fade(w.Text, 0);
                    w.Alpha = 0;
                    continue;
                }

                float at = w.Text.rectTransform.anchoredPosition.y;
                Put(w.Text, slot.Line + 15, w.Alpha <= 0.05f || !stratum ? w.Y : Mathf.Lerp(-at, w.Y, slide));
                // one of more lines is gone before its first reaches the switch
                Fade(w.Text, w.Alpha * Edge(Mathf.Min(w.Y, w.Y - w.Half + 10)) * 0.9f);
            }
        }

        float blockTop = 1e6f, blockBottom = 1e6f;

        void PlaceRing(float dt)
        {
            bool goal = you != null;
            float level = goal ? FrontierState.Goal > 0 ? FrontierState.Goal : youSteps : dragging ? FrontierState.Sea : FrontierRoot.Sea;
            float y = Mathf.Clamp(At(level), slot.Top + 8, slot.Bottom - 2);
            ringY = y;
            float x = slot.Line, now = GraphTime.Now;
            Color c = goal ? Shore : Water;
            bool fresh = goal ? !goalUsed : !used;
            // it breathes until someone has used it, then only a little
            float breath = 0.5f + 0.5f * Mathf.Sin(now * 2.1f), size = Radius * 2 / 0.86f * (1 + (fresh ? 0.10f : 0.03f) * breath) * (dragging ? 1.12f : 1);
            Put(ringRect, x - 27, y - 27, 54, 54);
            InMiddle(ringImage.rectTransform, size);
            InMiddle(core.rectTransform, 11);
            ringImage.color = c;
            core.color = c;
            Centre(glow.rectTransform, x, y, dragging ? 130 : 96);
            glow.color = Alpha(c, dragging ? 0.42f : 0.20f + (fresh ? 0.12f * breath : 0));
            for (int i = 0; i < ripples.Length; i++)
            {
                float t = Mathf.Repeat(now / 3.4f + 0.5f * i, 1);
                Centre(ripples[i].rectTransform, x, y, size * Mathf.Lerp(1, 3.1f, t));
                ripples[i].color = Alpha(c, (fresh ? 0.42f : 0.10f) * (1 - t) * (1 - t) * Mathf.Clamp01(t * 8));
            }

            // the words beside it
            float asked = goal ? FrontierState.Goal : level;
            bool resting = goal ? FrontierState.Goal <= 0 : level < 0.02f && FrontierState.Sea < 0.02f;
            double d = Dollars(asked);
            if (!resting && (Math.Abs(d - shownAmount) > 1e-9 * d || sharesShown != SeaShares.Version || goalLine != FrontierState.GoalLine))
            {
                shownAmount = d;
                sharesShown = SeaShares.Version;
                goalLine = FrontierState.GoalLine;
                amount.text = Say(d);
                sentence.text = goal ? goalLine ?? "" : SeaShares.Sentence();
                sentence.rectTransform.sizeDelta = HudKit.Measure(sentence, sentence.text, 176);
                HudKit.FitText(amount);
            }

            if (goal != asksGoal)
            {
                asksGoal = goal;
                hint.text = goal ? "Where do you\nwant to stand?" : "Drag the sea";
                ask.text = goal ? "Pull the ring up" : "Where do you stand?";
                restText.text = goal ? "let it go" : "let it fall";
            }

            float tx = x + 28;
            float a = Mathf.MoveTowards(ringAlpha, resting ? 0 : 1, 5 * dt);
            ringAlpha = a;
            float invite = resting && fresh && FrontierState.Lens is Lens.People or Lens.Money ? (1 - a) * (1 - FrontierRoot.True) : 0;
            // low down they stand a little higher than the ring, so that they end above the legend
            float tallness = sentence.rectTransform.sizeDelta.y;
            y -= Mathf.Max(0, y + Mathf.Lerp(Asked, Told + tallness, a) - floor);
            Put(amount, tx, y - 1);
            Put(hint, tx, y - (goal ? 11 : 1));
            sentence.rectTransform.pivot = ask.rectTransform.pivot = new Vector2(0, 1);
            sentence.rectTransform.anchorMin = sentence.rectTransform.anchorMax = ask.rectTransform.anchorMin = ask.rectTransform.anchorMax = new Vector2(0, 1);
            sentence.rectTransform.anchoredPosition = ask.rectTransform.anchoredPosition = new Vector2(tx, -(y + 13));
            said.alpha = a;
            asking.alpha = invite;
            RectTransform button = (RectTransform)rest.transform;
            Put(button, tx - 4, y + 18 + tallness, 78, 22);
            bool offer = !resting && !dragging && (goal || intro <= 0);
            if (rest.gameObject.activeSelf != offer) rest.gameObject.SetActive(offer);

            bool words = a > 0.05f || invite > 0.05f;
            blockTop = words ? y - (goal && invite > 0.05f ? 36 : 15) : 1e6f;
            blockBottom = words ? y + 16 + (a > 0.05f ? tallness + (offer ? 26 : 0) : 20) : 1e6f;
            if (block.gameObject.activeSelf != words) block.gameObject.SetActive(words);
            if (words) Put(block, tx - 6, blockTop, 186, blockBottom - blockTop);
            shade.color = Alpha(shade.color, words ? 0.9f * Mathf.Max(a, invite) : 0);
            shade.rectTransform.Place(new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(tx + 78, -(y + 18)), new Vector2(330, 190));
        }

        /// <summary>The amount of a height, without the noise of turning it there and back.</summary>
        internal static double Dollars(float steps)
        {
            double d = FrontierLaw.Dollars(steps);
            if (d <= 0) return 0;
            double p = Math.Pow(10, Math.Floor(Math.Log10(d)) - 3), four = Math.Round(d / p) * p;
            // a pull stops at two digits where they can be told apart; what glides in between shows no more than that
            double q = Math.Pow(10, Math.Floor(Math.Log10(d)) - 1), two = Math.Round(d / q) * q;
            return Math.Abs(two - d) < 2e-3 * d || Mathf.Abs(FrontierState.Sea - FrontierRoot.Sea) > 1e-3f ? two : four;
        }

        static void InMiddle(RectTransform rt, float size) =>
            rt.Place(new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(size, size));

        void PlaceSwitch(float dt)
        {
            float t = FrontierRoot.True;
            Fade(tens, FrontierWalk.Running ? 0 : Mathf.Lerp(0.95f, 0.4f, t));
            Fade(real, FrontierWalk.Running ? 0 : Mathf.Lerp(0.4f, 0.95f, t));
            Fade(truth, t * t);
            if (t > 0) Put(truth, slot.Line + 15, Mathf.Min(At(0), slot.Bottom) - 56);
        }

        static Color Alpha(Color c, float a)
        {
            c.a = a;
            return c;
        }

        // ------------------------------------------------------------------ the thread

        const int Beads = 44;

        /// <summary>The thread by height: plain where people live on what they earn, gold from a million dollars on, where they live on what they own, single lights in the air.</summary>
        static Color Tint(float steps)
        {
            Color plain = new Color(0.52f, 0.56f, 0.64f), gold = FrontierLaw.Capital, air = FrontierLaw.Attention;
            Color c = Color.Lerp(plain, gold, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FrontierLaw.HighGround, FrontierLaw.HighGround + 0.05f, steps)));
            return Color.Lerp(c, air, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4.6f, 6f, steps)));
        }

        void DrawThread(RulerInk pen)
        {
            float x = slot.Line, low = At(0), end = Mathf.Min(low, slot.Bottom + 10);
            float sea = Mathf.Clamp(At(FrontierRoot.Sea), slot.Top, slot.Bottom + 10);
            // the water in the ruler: as high as the water in the world
            if (FrontierRoot.Sea > 0.02f && end > sea)
            {
                pen.Line(x, sea, x, end, 22, new Color(0.20f, 0.25f, 0.34f, 0.60f), new Color(0.12f, 0.15f, 0.22f, 0.12f));
            }

            if (low > slot.Top)
            {
                float gap = (end - slot.Top) / Beads;
                float s0 = StepsAt(end);
                for (int i = 0; i < Beads; i++)
                {
                    float y0 = end - gap * i, y1 = y0 - gap, s1 = StepsAt(y1);
                    float line = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(4.4f, 5.6f, s1));
                    if (FrontierRoot.True > 0.5f) line = 1;
                    Color a = Tint(s0), b = Tint(s1);
                    a.a = 0.85f * line * Edge(y0);
                    b.a = 0.85f * line * Edge(y1);
                    if (line > 0.01f) pen.Line(x, y0, x, y1, 3.4f, a, b);
                    if (line < 0.99f && s1 < 9.35f) pen.Dot(x, 0.5f * (y0 + y1), 1.5f, Alpha(b, 0.75f * (1 - line) * Edge(y1)));
                    s0 = s1;
                }
            }

            foreach (Mark m in marks)
            {
                if (m.Alpha <= 0) continue;
                Color c = Color.Lerp(Tint(m.Steps), Color.white, 0.45f);
                c.a = m.Alpha * Edge(m.Y);
                if (m.Major) pen.Dot(x, m.Y, 8, Alpha(c, 0.22f * c.a));
                pen.Dot(x, m.Y, m.Major ? 3.1f : 2f, c);
            }

            foreach (Word w in words)
            {
                if (!w.Dot || w.Alpha <= 0 || float.IsNaN(w.Y)) continue;
                float y = At(w.Steps), a = Mathf.Min(1, 1.4f * w.Alpha) * Edge(y);
                Color c = Color.Lerp(Tint(w.Steps), Color.white, 0.6f);
                pen.Dot(x, y, 2.4f, Alpha(c, a));
                pen.Line(x + 4, y, x + 13, w.Y, 2f, Alpha(c, 0.42f * a), Alpha(c, 0.42f * a));
            }

            // where the water stands
            float shore = Edge(ringY);
            Color s = Water;
            float sy = Mathf.Clamp(At(FrontierRoot.Sea), slot.Top, slot.Bottom);
            pen.Line(x - 30, sy, x, sy, 3, Alpha(s, 0), Alpha(s, 0.8f * shore));
            pen.Line(x, sy, x + 30, sy, 3, Alpha(s, 0.8f * shore), Alpha(s, 0));
        }
    }

    /// <summary>Soft lines and dots of light on a canvas, in one mesh.</summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public sealed class RulerInk : MaskableGraphic
    {
        /// <summary>Draws when the mesh is asked for, with <see cref="Line"/> and <see cref="Dot"/>; heights run down from the top.</summary>
        public Action<RulerInk> Draw;

        VertexHelper mesh;
        float top, left;

        public override Texture mainTexture => SoftSprite.texture;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            Rect r = rectTransform.rect;
            top = r.yMax;
            left = r.xMin;
            mesh = vh;
            Draw?.Invoke(this);
            mesh = null;
        }

        /// <summary>A line as wide as its soft edge, from one colour to the other.</summary>
        public void Line(float x0, float y0, float x1, float y1, float width, Color a, Color b)
        {
            Vector2 p = new Vector2(left + x0, top - y0), q = new Vector2(left + x1, top - y1), d = q - p;
            if (d.sqrMagnitude < 1e-6f) return;
            Vector2 n = new Vector2(-d.y, d.x).normalized * width;
            int i = mesh.currentVertCount;
            mesh.AddVert(p - n, a, new Vector4(0, 0.5f));
            mesh.AddVert(p + n, a, new Vector4(1, 0.5f));
            mesh.AddVert(q + n, b, new Vector4(1, 0.5f));
            mesh.AddVert(q - n, b, new Vector4(0, 0.5f));
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }

        /// <summary>A round light.</summary>
        public void Dot(float x, float y, float radius, Color c)
        {
            float r = radius * 1.7f;
            Vector2 p = new Vector2(left + x, top - y);
            int i = mesh.currentVertCount;
            mesh.AddVert(p + new Vector2(-r, -r), c, new Vector4(0, 0));
            mesh.AddVert(p + new Vector2(-r, r), c, new Vector4(0, 1));
            mesh.AddVert(p + new Vector2(r, r), c, new Vector4(1, 1));
            mesh.AddVert(p + new Vector2(r, -r), c, new Vector4(1, 0));
            mesh.AddTriangle(i, i + 1, i + 2);
            mesh.AddTriangle(i, i + 2, i + 3);
        }

        // ------------------------------------------------------------------ pictures, made once

        static Sprite soft, ring, dot, side;

        /// <summary>A light that fades from its middle.</summary>
        public static Sprite SoftSprite => soft ? soft : soft = Make("RulerSoft", 64, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01(1 - r) * Mathf.Exp(-3.2f * r * r) * 1.02f;
        });

        /// <summary>A thin circle.</summary>
        public static Sprite RingSprite => ring ? ring : ring = Make("RulerRing", 128, (x, y) =>
        {
            float r = Mathf.Sqrt(x * x + y * y);
            return Mathf.Clamp01(1.5f - Mathf.Abs(r - 0.86f) * 22) + 0.10f * Mathf.Clamp01((0.86f - r) * 20);
        });

        /// <summary>A full disc.</summary>
        public static Sprite DiscSprite => dot ? dot : dot = Make("RulerDot", 64, (x, y) => Mathf.Clamp01((0.8f - Mathf.Sqrt(x * x + y * y)) * 7));

        /// <summary>A shade, whole on the left, that thins out to the right and toward its ends.</summary>
        public static Sprite SideSprite => side ? side : side = Make("RulerSide", 64, (x, y) =>
            Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - x) / 1.2f)) * Mathf.SmoothStep(0, 1, Mathf.Clamp01((1 - Mathf.Abs(y)) * 4)));

        static Sprite Make(string name, int size, Func<float, float, float> alpha)
        {
            Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = name, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            Color32[] px = new Color32[size * size];
            for (int j = 0; j < size; j++)
            {
                for (int i = 0; i < size; i++)
                {
                    float a = alpha((i + 0.5f) / size * 2 - 1, (j + 0.5f) / size * 2 - 1);
                    px[j * size + i] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(255 * Mathf.Clamp01(a)));
                }
            }

            t.SetPixels32(px);
            t.Apply(true, true);
            return Sprite.Create(t, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100, 0, SpriteMeshType.FullRect);
        }
    }

    /// <summary>A part of the ruler that takes the pointer (mouse, finger or a headset's hand), so the camera does not.</summary>
    public sealed class RulerTouch : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        public Action<PointerEventData> Down, Drag, Up;

        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;

        public void OnPointerDown(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Down?.Invoke(e);
        }

        public void OnDrag(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Drag?.Invoke(e);
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Up?.Invoke(e);
        }
    }
}
