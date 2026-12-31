using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
using Why.Axis;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The rules under the Big Bang (Data/laws/shapes.json and the book of laws): one white E8, one branch out of it for each question the laws
    /// answer, along each branch the equations of its kinds, and on twigs the equations of its laws. It stands whole in the view "The rules", with a
    /// near look at each question, small in "Everything" with the fifteen kinds round it, smaller still in "Cosmos", and nowhere else. A pointer on
    /// an equation tells its law; a click shows it on the desk (<see cref="LawDesk"/>), and while a law is shown its light runs from its equation
    /// through E8 into the Big Bang and along our line to the moment it began to rule.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed partial class RootsLayer : GraphLayer
    {
        /// <summary>After the book (LawsLayer) and after whatever else sets the camera or silences names each frame.</summary>
        public override int Order => 63;
        public override string[] Needs => Nothing;

        /// <summary>
        /// Driven by Genesis during the God's-Eye unfold: shows E8 glowing in HDR bloom with its surrounding equations
        /// softly visible even while the rest of the graph is still hidden behind the Big Bang. All zero by default.
        /// </summary>
        public static float GenesisShowcase { get; set; }
        public static float GenesisBloom { get; set; }
        public static float GenesisEquations { get; set; }
        public static float GenesisCenter { get; set; }

        static readonly int E8HdrId = Shader.PropertyToID("_WhyE8Hdr");

        public override IEnumerable<string> RequiredTexts => new[] { RootsData.Path };

        /// <summary>Where the rules stand: not at all, small at the lower left, small under the Big Bang, or whole.</summary>
        enum Stand { None, Everything, Cosmos, Rules }

        /// <summary>Where E8 stands: from the Big Bang to its middle, as the eye sees right and up, its radius, and one canvas unit, all in the world.</summary>
        struct Place
        {
            public Vector2 At;
            public float Radius, Unit;

            public static Place Move(Place a, Place b, float k) => new Place
            {
                At = Vector2.Lerp(a.At, b.At, k), Radius = Mathf.Exp(Mathf.Lerp(Mathf.Log(a.Radius), Mathf.Log(b.Radius), k)),
                Unit = Mathf.Exp(Mathf.Lerp(Mathf.Log(a.Unit), Mathf.Log(b.Unit), k))
            };
        }

        RootsData data;
        LawBook book;
        bool built;

        Transform stage;
        Shader starShader;
        RootsStar eight;
        RootLetters letters;

        /// <summary>The kinds round the small E8, the whole drawing, and one near look for each question: each is made when it is first seen, for the
        /// shape the screen has.</summary>
        RootsSheet round, whole;

        RootsSheet[] near;
        bool madeTall;
        Vector2 roundBang;
        Vector2[] strand;

        Stand stand;
        Place place, aim, from;
        float alpha;

        /// <summary>The near look that is open: a question's number, -1 the whole. The one that is folding back into the whole, or -1.</summary>
        int look = -1, folding = -1;

        /// <summary>A flight carries the drawing from one place to the next.</summary>
        bool leading, fromRules;

        /// <summary>The small rules have lost their room, for a hand came nearer: they are away until they have it again.</summary>
        bool crowded;

        /// <summary>The view one came from into "The rules", and its name: Escape and the word under the title lead back there.</summary>
        string before, beforeName;
        Action stepBack;

        /// <summary>The kind whose equation was clicked: the light runs to it once the near look stands.</summary>
        string called;

        ViewWatch watch;

        int lookVersion;

        RootsWords words;
        LabelSpec label;
        bool silencing;

        /// <summary>What the pointer is over: an equation, E8, a question's branch or word (or, small, the whole).</summary>
        RootItem over;

        bool overStar;
        int hot = -1, wasHot = -1;
        float dark, stepped;
        Law pointedByWord;
        Vector2 pressAt, askedAt, waitsAt;
        bool pressValid, waits;

        public override void Prepare(GraphContext ctx) => data = RootsData.Load(ctx.Text(RootsData.Path));

        public override void Upload(GraphContext ctx)
        {
            book = LawDesk.Book;
            if (data == null || book == null) return;
            Shader star = Shader.Find("Why/LwRootStar"), light = Shader.Find("Why/LwRootLight");
            if (star == null || light == null || Shader.Find("Why/LwRootStroke") == null || Shader.Find("Why/LwRootSign") == null) return;
            stage = new GameObject("Rules").transform;
            stage.SetParent(transform, false);
            near = new RootsSheet[data.questions.Length];
            starShader = star;
            BuildLight(new Material(light));
            words = new RootsWords(transform);
            label = new LabelSpec
            {
                Text = "The rules", Priority = 45, SizePx = 16, Color = GraphStyle.Text, Fixed = true, Align = TextAlignmentOptions.Center,
                Glance = FirstGlance.Rank("The rules"), Hidden = true, OnClick = OpenView
            };
            ctx.Labels.Add(label);

            current = this;
            stepBack = StepBack;
            LawDesk.ShownChanged += OnShown;
            LawDesk.CanGo = CanGo;
            LawDesk.Go = Go;
            FrontierShots.Setting("root", SetRoot);
            FrontierShots.Setting("rule", SetRule);
            FrontierShots.Setting("shown", SetShown);
            body = Body;
            keep = Keep;
            built = true;
        }

        void OnDestroy()
        {
            LawDesk.ShownChanged -= OnShown;
            if (silencing) LabelSystem.Silenced = null;
            Shader.SetGlobalVector(KeptById, default);
            Shader.SetGlobalFloat(E8HdrId, 0f);
            GenesisShowcase = GenesisBloom = GenesisEquations = GenesisCenter = 0f;
            DropSheets();
            eight?.Drop();
            Shine(0);
            DropLight();
            Hud.Say(this, null);
        }

        /// <summary>Where the white star stands in the world just now, and its radius; false where there is none.</summary>
        public static bool StarNow(out Vector3 at, out float radius)
        {
            (at, radius) = (default, 0);
            if (current == null || !current.built || current.stage == null) return false;
            at = current.stage.TransformPoint(current.place.At);
            radius = current.place.Radius;
            return radius > 0;
        }

        static void OpenView()
        {
            GraphRoot root = GraphRoot.Instance;
            if (root != null) root.Focus(RootsFrame.View);
        }

        // ------------------------------------------------------------------ the words of a list of pictures

        void SetRoot(string v)
        {
            wordLook = Array.FindIndex(data.questions, x => x.id == v);
            wordIn = 3;
        }

        int wordLook, wordIn;

        /// <summary>The pointer rests on a law's equation (none: on nothing).</summary>
        void SetRule(string v)
        {
            pointedByWord = book.Of(v);
            LawDesk.Point(pointedByWord);
        }

        void SetShown(string v) => LawDesk.Show(book.Of(v));

        // ------------------------------------------------------------------ the sheets

        /// <summary>Makes what the open view shows and has not been made yet; a turned screen makes all anew.</summary>
        void MakeSheets(Vector2 bang)
        {
            bool tall = ScreenLayout.IsPortrait;
            if (madeTall != tall)
            {
                DropSheets();
                madeTall = tall;
            }

            if (letters == null) letters = new RootLetters(transform);
            eight ??= new RootsStar(data, starShader, stage);

            string name = stand == Stand.Cosmos ? "round-cosmos" : Round;
            if (stand == Stand.Cosmos || stand == Stand.Everything)
            {
                if (round != null && (round.Layout.name != name || (roundBang - bang).sqrMagnitude > 0.25f))
                {
                    round.Drop();
                    round = null;
                }

                if (round == null)
                {
                    roundBang = bang;
                    strand = Strand(data.Of(name).star[2], bang, stand == Stand.Cosmos);
                    round = new RootsSheet(data, data.Of(name), null, book, letters, stage, strand) { Grown = 1e6f, Rest = alpha < 0.02f ? 1 : 0 };
                }
            }

            if (stand != Stand.Rules) return;
            if (whole != null && whole.Layout.name != Whole)
            {
                whole.Drop();
                whole = null;
            }

            if (whole == null) whole = new RootsSheet(data, data.Of(Whole), Kinds(), book, letters, stage, null);
        }

        /// <summary>The layout of the small rules in "Everything": a squarish screen has less room between them and the land.</summary>
        static string Round => ScreenLayout.IsPortrait ? "round-tall" : ScreenLayout.Aspect < 1.58f ? "round-square" : "round-wide";

        /// <summary>The layout of the whole drawing: the tour, which speaks from a card, has one of its own beside that card.</summary>
        static string Whole => GraphRoot.Instance.TourActive ? ScreenLayout.IsPortrait ? "tour-tall" : "tour-wide" : ScreenLayout.IsPortrait ? "rules-tall" : "rules-wide";

        /// <summary>The kinds round the small E8, where the whole drawing takes its equations from; made for that alone where it was not seen.</summary>
        RootsSheet Kinds()
        {
            if (round != null && round.Layout.name == Round) return round;
            round?.Drop();
            roundBang = Vector2.one * 1e6f; // (it has no strand: "Everything" makes its own)
            return round = new RootsSheet(data, data.Of(Round), null, book, letters, stage, null) { Grown = 1e6f };
        }

        RootsSheet Near(int q)
        {
            RootsData.Layout layout = data.Of((madeTall ? "near-tall-" : "near-wide-") + data.questions[q].id);
            return near[q] ??= new RootsSheet(data, layout, whole, book, letters, stage, null);
        }

        void DropSheets()
        {
            round?.Drop();
            whole?.Drop();
            round = whole = null;
            for (int q = 0; near != null && q < near.Length; q++)
            {
                near[q]?.Drop();
                near[q] = null;
            }

            over = null;
            folding = -1;
        }

        /// <summary>The one white strand from the small E8 up into the Big Bang, both counted from the middle of E8.</summary>
        Vector2[] Strand(float radius, Vector2 bang, bool cosmos)
        {
            // from its topmost point, clear of the equations' lines, then low, so that the names of the largest things stand over it, and into the Big Bang nearly
            // straight from below, to the left of that name. In "Cosmos" from its shoulder and up on the right: the dark to its left belongs to the first equations
            Vector2 a = data.Points[data.Outer(cosmos ? new Vector2(0.72f, 0.69f) : Vector2.up)] * radius, way = bang - a;
            Vector2 b = a + (cosmos ? new Vector2(way.x * 0.45f, way.y * 0.2f) : new Vector2(way.x * 0.15f, way.y * 0.45f));
            Vector2 c = bang - (cosmos ? new Vector2(way.x * 0.02f, way.y * 0.75f) : new Vector2(way.x * 0.05f, way.y * 0.8f));
            Vector2[] p = new Vector2[33];
            for (int i = 0; i < p.Length; i++)
            {
                float t = i / (p.Length - 1f), s = 1 - t;
                p[i] = s * s * s * a + 3 * s * s * t * b + 3 * s * t * t * c + t * t * t * bang;
            }

            return p;
        }

        /// <summary>The sheet that stands: what the pointer and the lights go by; null while none does.</summary>
        RootsSheet Standing()
        {
            if (stand == Stand.None || alpha < 0.5f) return null;
            RootsSheet s = stand != Stand.Rules ? round : look >= 0 ? near[look] : whole;
            return s != null && s.Show > 0.5f && s.Go >= 1 && s.Written > 0.5f && s.Grown > s.Reach && folding < 0 ? s : null;
        }

        // ------------------------------------------------------------------ the views

        public override void OnFocus(ViewPreset preset)
        {
            if (!built || preset == null) return;
            GraphRoot root = GraphRoot.Instance;
            // the screen was turned or resized (the view is taken anew): the near look stays open and is laid out for the new shape
            int again = preset.Id == RootsFrame.View && look >= 0 && ScreenLayout.Version != lookVersion ? look : -1;
            Stand was = stand;
            bool nothing = alpha < 0.02f;
            look = folding = -1;
            if (whole != null) whole.Hide = -1;
            fromRules = was == Stand.Rules;
            if (preset.Id != RootsFrame.View)
            {
                before = preset.Id;
                beforeName = preset.Title;
            }

            from = place;
            leading = true;
            tourSet = false;
            hand = false;
            Aim(preset);
            // out of nothing it stands where it belongs at once, and only its light comes
            if (nothing || !root.Rig.Flying) place = from = aim;
            bool carried = root.Rig.Flying && !nothing;
            if (stand == Stand.Rules && whole != null && was != Stand.Rules)
            {
                // the equations round the small E8 fly to the ends of their branches; from elsewhere all grows out of E8
                bool kinds = carried && was == Stand.Everything && round != null;
                (whole.Came, whole.Go, whole.Rest, whole.Show, whole.Grown, whole.Since, whole.Hide) = (kinds, kinds ? 0 : 1, 1, 1, 0, -1, -1);
                if (kinds) round.Written = 0;
            }
            else if (was == Stand.Rules && stand == Stand.Everything && carried && whole != null)
            {
                (whole.Came, whole.Go, whole.Hide) = (true, 1, -1);
                (round.Written, round.Rest) = (0, 0);
            }

            if (stand != Stand.Rules && stand != Stand.None && round.Rest <= 0 && !carried) round.Rest = 1;
            if (again < 0 || stand != Stand.Rules) return;
            if (near[again] == null || near[again].Grown <= 0) Look(again, 0);
            else
            {
                (look, lookVersion) = (again, ScreenLayout.Version);
                root.Rig.FlyTo(NearPose(preset.Pose()), 0);
            }
        }

        void Aim(ViewPreset preset) => Aim(preset, preset.Pose());

        void Aim(ViewPreset preset, CameraPose pose)
        {
            bool tall = ScreenLayout.IsPortrait;
            Stand to = preset.Id == "overview" ? Stand.Everything : preset.Id == "cosmos" ? Stand.Cosmos : preset.Id == RootsFrame.View ? Stand.Rules : Stand.None;
            // an upright or a squarish screen has no room for it left of the first blade: the time line names "The rules" there
            if (to == Stand.Cosmos && GraphRoot.Instance.Rig.Cam.aspect < 1.5f) to = Stand.None;
            stand = to;
            if (to == Stand.None) return;
            Vector2 bang = default;
            laid = pose;
            facing = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            if (to == Stand.Rules)
            {
                RootsData.Layout l = data.Of(Whole);
                float u = RootsFrame.Unit(tall);
                aim = new Place { At = l.Centre * u, Radius = l.star[2] * u, Unit = u };
            }
            else
            {
                RootsData.Layout l = data.Of(to == Stand.Cosmos ? "round-cosmos" : Round);
                Small(l, preset.Warp(), pose, out Vector2 star, out bang, out float u);
                aim = new Place { At = -bang * u, Radius = l.star[2] * u, Unit = u };
            }

            crowded = false;
            MakeSheets(bang);
        }

        /// <summary>Where the small rules stand on the screen (canvas units from the lower left), where the Big Bang from the middle of E8, and one canvas unit in the world
        /// there: their own place counts from the lower left of the screen; where the Big Bang stands there, the view's own camera says.</summary>
        static void Small(RootsData.Layout l, in WarpState warp, in CameraPose pose, out Vector2 star, out Vector2 bang, out float unit)
        {
            Vector3 eye = Quaternion.Inverse(Quaternion.Euler(pose.Pitch, pose.Yaw, 0)) * (RootsFrame.BigBang(warp) - pose.Target) + Vector3.forward * pose.Distance;
            Vector2 screen = UiFactory.CanvasSize;
            unit = 2 * Mathf.Max(eye.z, 0.1f) * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / screen.y;
            star = new Vector2(l.star[0], l.star[1]);
            Vector2 at = screen * 0.5f + (Vector2)eye / unit;
            // (on an upright screen they hang so far under the Big Bang, below the last blade, for they share the room between that and the button "Why are you here?",
            // which both move with the picture; but not down to the key)
            if (ScreenLayout.IsPortrait) star.y = Mathf.Max(at.y - UnderBang, 210);
            bang = at - star;
        }

        const float UnderBang = 185;

        /// <summary>How far round E8 and its equations the picture keeps clear of them (canvas units).</summary>
        const float Air = 12;

        /// <summary>What the small rules of a view keep of its screen (pixels from the lower left): E8 with its name, the equations to both sides, and the way of the strand to
        /// the Big Bang. Nothing in a view without them.</summary>
        public static void Keeps(ViewPreset view, in WarpState warp, in CameraPose pose, List<Rect> boxes, List<Vector2[]> ways)
        {
            RootsLayer r = current;
            bool cosmos = view.Id == "cosmos";
            if (r == null || !r.built || !cosmos && view.Id != "overview" || cosmos && ScreenLayout.Aspect < 1.5f) return;
            RootsData.Layout l = r.data.Of(cosmos ? "round-cosmos" : Round);
            Small(l, warp, pose, out Vector2 star, out Vector2 bang, out float _);
            float k = UiFactory.CanvasScale, radius = l.star[2];
            Keep(new Rect(-1, -1 - NameUnder / radius, 2, 2 + NameUnder / radius));
            foreach (Rect equation in RootsSheet.Equations(l, r.book)) Keep(equation);
            Vector2[] strand = r.Strand(radius, bang, cosmos);
            for (int i = 0; i < strand.Length; i++) strand[i] = (star + strand[i]) * k;
            ways.Add(strand);

            void Keep(Rect at) => boxes.Add(Rect.MinMaxRect((star.x + at.xMin * radius - Air) * k, (star.y + at.yMin * radius - Air) * k, (star.x + at.xMax * radius + Air) * k, (star.y + at.yMax * radius + Air) * k));
        }

        int landSeen = -1;
        bool landThere;
        float landOver;

        /// <summary>How much of the small rules lies over the map of the present as the camera stands (0 to 100): turned far enough, the land would cover half of their
        /// equations.</summary>
        float OverLand(CameraRig rig)
        {
            bool there = Frontier.FrontierRoot.Ready && Frontier.FrontierRoot.Presence >= 0.5f;
            if (rig == null || !there || rig.Version == landSeen && there == landThere) return there ? landOver : 0;
            landSeen = rig.Version;
            landThere = true;
            int on = 0, all = 0;
            for (int i = 0; i < 3; i++)
            {
                Rect r = OnScreen(rig.Cam, i);
                if (r.width <= 0) continue;
                for (int k = 0; k < 20; k++, all++)
                    if (FirstGlance.OnLand(rig, rig.Cam.ScreenPointToRay(UiFactory.CanvasScale * new Vector2(Mathf.Lerp(r.xMin, r.xMax, (k % 5 + 0.5f) / 5), Mathf.Lerp(r.yMin, r.yMax, (k / 5 + 0.5f) / 4))))) on++;
            }

            return landOver = all > 0 ? 100f * on / all : 0;
        }

        /// <summary>How far the small rules run over an edge of the screen, the key, the line of time or the map (canvas units); below zero they have room.</summary>
        float Past(Camera cam)
        {
            float most = stand == Stand.Everything && GraphRoot.Instance != null ? OverLand(GraphRoot.Instance.Rig) - 0.01f : -1000;
            Vector2 size = UiFactory.CanvasSize;
            for (int i = 0; i < 3; i++)
            {
                Rect r = OnScreen(cam, i);
                if (r.width <= 0) continue;
                most = Mathf.Max(most, Mathf.Max(Mathf.Max(-r.xMin, r.xMax - size.x), Mathf.Max(r.yMax - size.y, key.z - r.yMin)));
                if (r.xMin < key.y) most = Mathf.Max(most, key.x - r.yMin);
            }

            return most;
        }

        /// <summary>The small E8 (0) and the equations to its left and right (1, 2) on the screen as it is now (canvas units from the lower left).</summary>
        Rect OnScreen(Camera cam, int part)
        {
            Rect r = part == 0 ? new Rect(-1, -1, 2, 2) : round.Beside[part - 1];
            if (r.width <= 0) return default;
            float k = 1 / UiFactory.CanvasScale;
            Vector2 a = k * cam.WorldToScreenPoint(stage.TransformPoint(place.At + r.min * place.Radius)), b = k * cam.WorldToScreenPoint(stage.TransformPoint(place.At + r.max * place.Radius));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        static readonly int KeptId = Shader.PropertyToID("_WhySpaceKept"), KeptById = Shader.PropertyToID("_WhySpaceKeptBy");

        /// <summary>How far over them and beside them the blades of space come back (canvas units), and how round the corner of that room is (a share of these).</summary>
        const float DuskOver = 150, DuskBeside = 190, DuskRound = 0.75f;

        Vector4 keptRoom, keptBy;

        /// <summary>No blade of space runs behind the small rules: they stand on black. Beside them the blades hang on down, for they have no end.</summary>
        void Darken(Camera cam)
        {
            Vector4 room = keptRoom, by = default;
            if (alpha > 0 && stand == Stand.Everything && round != null && !Xr.XrSession.Active)
            {
                Rect all = OnScreen(cam, 0);
                for (int i = 1; i < 3; i++)
                {
                    Rect r = OnScreen(cam, i);
                    if (r.width > 0) all = Rect.MinMaxRect(Mathf.Min(all.xMin, r.xMin), Mathf.Min(all.yMin, r.yMin), Mathf.Max(all.xMax, r.xMax), Mathf.Max(all.yMax, r.yMax));
                }

                Vector2 size = UiFactory.CanvasSize;
                // its other three corners lie off the screen
                all = Rect.MinMaxRect(Mathf.Min(0, all.xMin) - DuskBeside, Mathf.Min(0, all.yMin) - DuskOver, all.xMax, all.yMax);
                room = new Vector4(all.center.x / size.x, all.center.y / size.y, 0.5f * all.width / size.x, 0.5f * all.height / size.y);
                by = new Vector4(DuskBeside / size.y, DuskOver / size.y, alpha, DuskRound);
            }

            if (room == keptRoom && by == keptBy) return;
            Shader.SetGlobalVector(KeptId, keptRoom = room);
            Shader.SetGlobalVector(KeptById, keptBy = by);
        }

        /// <summary>How much of the blades shows at a point of the screen (pixels from the lower left) beside that room: 1 far from it (Kept in Why/SpaceBlade).</summary>
        public static float Open(Vector2 screen)
        {
            if (current == null || current.keptBy.z <= 0) return 1;
            Vector4 room = current.keptRoom, by = current.keptBy;
            Vector2 off = new Vector2(Mathf.Max((Mathf.Abs(screen.x / Screen.width - room.x) - room.z) * Screen.width / Screen.height / Mathf.Max(by.x, 1e-4f) + by.w, 0),
                Mathf.Max((Mathf.Abs(screen.y / Screen.height - room.y) - room.w) / Mathf.Max(by.y, 1e-4f) + by.w, 0));
            float back = Mathf.SmoothStep(0, 1, off.magnitude - by.w);
            return Mathf.Lerp(1, back * back, by.z);
        }

        /// <summary>How far under E8 its name reaches (canvas units).</summary>
        const float NameUnder = 34;

        /// <summary>
        /// The small rules come out of nothing while the camera is not where the view has it (a tour was left halfway): they take their
        /// place on the screen as it is now, if the Big Bang stands there above and to the right of them.
        /// </summary>
        void AimHere(ViewPreset preset, CameraPose goal)
        {
            if ((goal.Target - laid.Target).magnitude < goal.Distance * 0.01f && Mathf.Abs(goal.Distance - laid.Distance) < goal.Distance * 0.01f
                && Mathf.Abs(goal.Pitch - laid.Pitch) < 0.5f && Mathf.Abs(Mathf.DeltaAngle(goal.Yaw, laid.Yaw)) < 0.5f) return;
            CameraPose was = laid;
            Aim(preset, goal);
            Vector2 up = -aim.At / aim.Radius, half = new Vector2(ScreenLayout.Width, ScreenLayout.Height) / UiFactory.CanvasScale * aim.Unit / aim.Radius;
            if (up.x < 1 || up.y < 1.3f || up.x > half.x - 1.5f || up.y > half.y - 1.5f) Aim(preset, was);
            place = from = aim;
        }

        // ------------------------------------------------------------------ each frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!built) return;
            GraphRoot root = GraphRoot.Instance;
            // (a window that was drawn larger or smaller has other places for all of it)
            if (watch.Again() is ViewPreset resized)
            {
                OnFocus(resized);
                if (resized.Id == RootsFrame.View && look < 0 && !hand && !root.TourActive && !rig.Flying) rig.FlyTo(resized.Pose(), 0);
            }

            // while a tour or the opening runs, nothing of this shows by itself; the tour's stop at "The rules" asks for it
            bool showcase = GenesisShowcase > 0.004f && GraphScene.Current == GraphScene.Why;
            Shader.SetGlobalFloat(E8HdrId, showcase ? Mathf.Max(0f, GenesisBloom) : 0f);
            bool away = root.TourActive && stand != Stand.Rules || (GraphReveal.On && !showcase) || GraphScene.Current != GraphScene.Why;
            float dt = GraphTime.Delta, share = rig.Flying ? rig.FlightShare : 1;
            if (showcase && stand != Stand.Everything) Aim(ViewPresets.Get("overview"), ViewPresets.Get("overview").Pose());
            // in the present the rules have no place: the money's scale stands there
            float want = away || stand == Stand.None || FrontierRoot.Here && !rig.Flying ? 0 : showcase ? Mathf.Clamp01(GenesisShowcase) : 1;
            // leaving "The rules" they go along for half the way, so that the flight does not pass through a black screen
            if (!away && fromRules && stand == Stand.None && rig.Flying && share < 0.5f) want = alpha;
            // under the graph of causes it stands as far as the stair, whose lowest laws stand on it
            want *= Mathf.Clamp01(2.4f - 2.4f * CauseGraph.CgState.Blend);
            if (!rig.Flying || share >= 0.5f) fromRules = false;
            if (alpha <= 0 && want > 0 && stand != Stand.Rules && !crowded && !showcase) AimHere(root.CurrentPreset, rig.Goal);
            // once a hand has come so near that they run over an edge or the key, they go, and come back with their room
            if (round != null && (stand == Stand.Everything || stand == Stand.Cosmos) && !showcase)
            {
                if (!leading) crowded = Past(rig.Cam) > (crowded ? 4 : 14);
                if (crowded) want = 0;
            }

            alpha = showcase ? want : Mathf.MoveTowards(alpha, want, dt * (want < alpha ? 2.4f : 1.2f));
            if (!rig.Flying) leading = false;
            // (a flight that a hand broke off goes on softly from where it is)
            if (showcase)
            {
                float c01 = Mathf.Clamp01(GenesisCenter);
                float rCenter = ScreenLayout.IsPortrait ? 0.30f : 0.34f;
                // Center E8 gracefully over the Big Bang so the laws sprout cleanly outward around it
                Place centered = new Place { At = new Vector2(-rCenter * 0.92f, 0f), Radius = rCenter, Unit = aim.Unit * Mathf.Lerp(0.30f, 1.05f, Mathf.Clamp01(GenesisEquations)) };
                place = Place.Move(aim, centered, c01);
            }
            else
            {
                place = leading ? Place.Move(from, aim, Smooth(share)) : (place.At - aim.At).sqrMagnitude < 1e-6f ? aim : Place.Move(place, aim, 1 - Mathf.Exp(-6 * dt));
            }

            bool visible = alpha > 0.004f;
            bool here = stand == Stand.Rules && !away;
            // (what leads back stands under the name, as Escape does: from one question to all, from all to the view one came from)
            if (!here || root.TourActive) Hud.Say(this, null);
            else if (look >= 0) Hud.Say(this, data.questions[look].text, "The rules", stepBack);
            else Hud.Say(this, null, hand ? "The rules" : beforeName, stepBack);
            Steer(rig, here && !root.TourActive && !Xr.XrSession.Active);
            Silence(ctx, here);
            Shine(Mathf.MoveTowards(shine, here ? 1 : 0, dt * 1.6f));
            Darken(rig.Cam);
            // closed, with no law shown: nothing works
            if (!visible && !put && stand == Stand.None && LawDesk.Shown == null && words.Still && wordIn == 0 && !lightR.enabled && over == null) return;

            if (wordIn > 0 && --wordIn == 0) Look(wordLook, 0);
            BesideTheTour(root, rig);
            Keys(root, rig);
            Grow(rig, share, dt);
            Put(ctx, rig.Cam, visible);
            TickFirst(rig, away, dt);
            Pointer(root, rig, visible);
            TickLight(rig, away, dt);
            words.Tick(this, rig, here || visible);
        }

        /// <summary>Which sheet shows how much of itself, how far its root has grown and how far its equations have flown.</summary>
        void Grow(CameraRig rig, float share, float dt)
        {
            float glide = Smooth(share);
            if (round != null)
            {
                if (stand == Stand.Rules)
                {
                    // its equations fly on in the whole drawing, or go with the rest
                    round.Written = whole.Came ? 0 : Mathf.MoveTowards(round.Written, 0, dt * 4);
                    round.Rest = Mathf.MoveTowards(round.Rest, 0, dt * 4);
                    if (round.Rest <= 0) round.Show = 0;
                }
                else if (stand != Stand.None)
                {
                    round.Show = GenesisShowcase > 0.004f ? Mathf.Clamp01(GenesisEquations) : 1;
                    round.Written = whole != null && whole.Show > 0 && whole.Go > 0 ? 0 : 1;
                    // (its strand ends in the Big Bang only where it stands: it comes when E8 has come to rest)
                    round.Rest = GenesisShowcase > 0.004f ? Mathf.Clamp01(GenesisEquations) : Mathf.MoveTowards(round.Rest, !leading || share > 0.9f ? 1 : 0, dt * 3);
                }
                else if (alpha <= 0) round.Show = 0;
            }

            if (whole != null)
            {
                if (stand == Stand.Rules)
                {
                    // the equations fly home from round the small E8
                    whole.Go = share < 1 ? Mathf.Max(whole.Go, glide) : Mathf.MoveTowards(whole.Go, 1, dt * 2);
                    whole.Show = Mathf.MoveTowards(whole.Show, look >= 0 ? 0 : folding >= 0 && share < 0.3f ? whole.Show : 1, dt * 2.6f);
                    whole.Rest = Mathf.MoveTowards(whole.Rest, 1, dt * 3);
                    if (look < 0 && share > 0.42f) Rise(whole, 1.9f, dt);
                }
                else if (stand == Stand.Everything && whole.Came && whole.Go > 0 && whole.Show > 0)
                {
                    whole.Go = share < 1 ? Mathf.Min(whole.Go, 1 - glide) : Mathf.MoveTowards(whole.Go, 0, dt * 2);
                    whole.Rest = Mathf.MoveTowards(whole.Rest, 0, dt * 4);
                    whole.Show = Mathf.MoveTowards(whole.Show, 1, dt * 3);
                    if (whole.Go <= 0) whole.Show = 0;
                }
                else if (stand != Stand.None || alpha <= 0) whole.Show = 0;
            }

            for (int q = 0; q < near.Length; q++)
            {
                RootsSheet s = near[q];
                if (s == null || s.Show <= 0 && q != look) continue;
                if (q == look)
                {
                    s.Show = s.Came ? 1 : Mathf.MoveTowards(s.Show, 1, dt * 3);
                    s.Go = share < 1 ? Mathf.Max(s.Go, glide) : Mathf.MoveTowards(s.Go, 1, dt * 2);
                    s.Rest = Mathf.MoveTowards(s.Rest, 1, dt * 4);
                    if (share > 0.35f) Rise(s, 1.7f, dt);
                }
                else if (q == folding)
                {
                    s.Go = share < 1 ? Mathf.Min(s.Go, 1 - glide) : Mathf.MoveTowards(s.Go, 0, dt * 2);
                    s.Rest = Mathf.MoveTowards(s.Rest, 0, dt * 4);
                    if (s.Go > 0) continue;
                    s.Show = 0;
                    folding = -1;
                    whole.Hide = -1;
                }
                // (out of the rules altogether it goes with all the rest)
                else if (stand != Stand.None) s.Show = Mathf.MoveTowards(s.Show, 0, dt * 4);
                else if (alpha <= 0) s.Show = 0;
            }
        }

        /// <summary>The root grows out of E8, quickly at first.</summary>
        static void Rise(RootsSheet s, float takes, float dt)
        {
            s.Since = Mathf.Max(0, s.Since) + dt;
            float t = Mathf.Clamp01(s.Since / takes);
            s.Grown = t >= 1 ? 1e6f : (1 - (1 - t) * (1 - t)) * (s.Reach + 130);
        }

        /// <summary>How far E8 has turned, in steps from one point of a ring to the next; between two steps it is as it was.</summary>
        float turned;

        float pixels;
        Vector3 labelAt;

        /// <summary>Something of it was drawn at the last look: once more, and it is put away.</summary>
        bool put;

        /// <summary>The drawing follows the Big Bang through every warp and faces the eye.</summary>
        void Put(GraphContext ctx, Camera cam, bool visible)
        {
            put = visible;
            KeepRoom();
            // (in a headset it stands still: only the view turns it)
            stage.SetPositionAndRotation(RootsFrame.BigBang(GraphWarp.Current), Xr.XrSession.Active ? facing : cam.transform.rotation);
            float deep = Mathf.Max(0.01f, stage.InverseTransformPoint(cam.transform.position).z * -1);
            // pixels to a unit of the world, there
            pixels = cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * deep);
            eight?.Tick(cam, place.At, place.Radius, pixels, -12 * Smooth(turned), visible ? alpha : 0, overStar ? 0.12f : 0);
            // the others go back while the pointer is on one question; all go back a little while a law is shown, and its way stands out
            const int None = 99;
            int bright = stepped > 0 ? None : hot >= 0 ? hot : wasHot;
            float dim = Mathf.Min(Mathf.Lerp(1, 0.42f, dark), Mathf.Lerp(1, 0.6f, stepped));
            Tick(round);
            Tick(whole);
            foreach (RootsSheet s in near) Tick(s);

            void Tick(RootsSheet s)
            {
                if (s == null) return;
                // every sheet hangs on E8, wherever that is just now
                float size = place.Radius / s.Layout.star[2];
                Vector2 at = place.At - s.Layout.Centre * size;
                s.Tick(at, size, size * pixels, alpha, bright, dim);
            }

            bool named = (stand == Stand.Everything || stand == Stand.Cosmos) && alpha > 0.5f && !leading && GenesisShowcase <= 0.004f;
            if (label.Hidden == named)
            {
                label.Hidden = !named;
                ctx.Labels.MarkDirty();
            }

            for (int k = 0; k < 3; k++)
            {
                Rect r = named ? k == 0 ? new Rect(-0.8f, -0.8f, 1.6f, 1.6f) : round.Beside[k - 1] : default;
                if (r.width > 0)
                {
                    Vector2 a = cam.WorldToScreenPoint(stage.TransformPoint(place.At + r.min * place.Radius)), b = cam.WorldToScreenPoint(stage.TransformPoint(place.At + r.max * place.Radius));
                    r = Rect.MinMaxRect(a.x, a.y, b.x, b.y);
                }

                words.Keep(k, r);
            }

            if (!named) return;
            Vector3 under = stage.TransformPoint(place.At - new Vector2(0, place.Radius + (madeTall ? 11 : 24) * place.Unit));
            if ((under - labelAt).sqrMagnitude < 1e-6f) return;
            labelAt = label.Data = under;
            ctx.Labels.MarkDirty();
        }

        static readonly int KeyId = Shader.PropertyToID("_LwRootKey"), ScreenId = Shader.PropertyToID("_LwRootScreen");

        /// <summary>What the words of the app keep of the screen, in canvas units: top of the key and its right edge (an upright screen gives it the whole
        /// breadth), top of the line of time; on an upright screen, where the drawing is longer than the screen, the foot of the title too. The drawing goes dark there (LwRootRoom.hlsl) and does not answer a pointer.</summary>
        Vector4 key;

        Vector2 canvas;

        /// <summary>How far down the title reaches on an upright screen, with two lines under the name and the way back (canvas units).</summary>
        internal const float TitleFoot = 114;

        void KeepRoom()
        {
            float top = Director.PanelPlacement.LegendTop;
            bool tall = ScreenLayout.IsPortrait;
            Vector2 size = UiFactory.CanvasSize;
            Vector4 now = Xr.XrSession.Active || top <= 0 ? new Vector4(-100, 0, -100, 1e5f)
                : new Vector4(top, tall ? 1e5f : Director.PanelPlacement.LegendRight, 62, tall && !GraphRoot.Instance.TourActive ? size.y - TitleFoot : 1e5f);
            if (now == key && size == canvas) return;
            Shader.SetGlobalVector(KeyId, key = now);
            Shader.SetGlobalVector(ScreenId, canvas = size);
        }

        Quaternion facing = Quaternion.identity;

        /// <summary>The camera the small rules were laid out for.</summary>
        CameraPose laid;

        /// <summary>From a place of a sheet to the world.</summary>
        Vector3 World(RootsSheet s, Vector2 p) => stage.TransformPoint(place.At + (p - s.Layout.Centre) * (place.Radius / s.Layout.star[2]));

        /// <summary>From a place on the screen to the sheet.</summary>
        bool OnSheet(RootsSheet s, Camera cam, Vector2 screen, out Vector2 p)
        {
            p = default;
            Ray ray = cam.ScreenPointToRay(screen);
            if (!new Plane(stage.forward, stage.position).Raycast(ray, out float t)) return false;
            Vector2 at = stage.InverseTransformPoint(ray.GetPoint(t));
            p = s.Layout.Centre + (at - place.At) * (s.Layout.star[2] / place.Radius);
            return true;
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * t * (t * (t * 6 - 15) + 10);
        }

        /// <summary>How far the view of white letters on black is open: letters as white as the app's words would glow and blur into each other, so
        /// only what is brighter than they are glows there.</summary>
        float shine, glows;

        void Shine(float to)
        {
            if (to == shine) return;
            Bloom bloom = GraphRoot.Instance != null ? GraphRoot.Instance.Bloom : null;
            if (shine == 0 && bloom != null) glows = bloom.threshold.value;
            shine = to;
            if (bloom != null) bloom.threshold.Override(Mathf.Lerp(glows, 3, shine));
        }

        static readonly Func<LabelSpec, bool> All = _ => true;

        /// <summary>In "The rules" the view has its own few names: none of the clock's stands there.</summary>
        void Silence(GraphContext ctx, bool on)
        {
            if (on)
            {
                if (!silencing) ctx.Labels.MarkDirty();
                LabelSystem.Silenced = All;
                silencing = true;
            }
            else if (silencing)
            {
                silencing = false;
                if (LabelSystem.Silenced == All) LabelSystem.Silenced = null;
                ctx.Labels.MarkDirty();
            }
        }

        // ------------------------------------------------------------------ near looks

        internal int Looking => look;

        /// <summary>Opens the near look at one question, or the whole (-1); at one of its kinds where the page is longer than the screen.</summary>
        internal void Look(int question, float seconds, string kind = null)
        {
            GraphRoot root = GraphRoot.Instance;
            if (root == null || !built) return;
            if (root.CurrentPreset == null || root.CurrentPreset.Id != RootsFrame.View)
            {
                root.Focus(RootsFrame.View, seconds);
                if (question < 0) return;
            }

            if (whole == null) return;
            hand = false;
            hot = wasHot = -1;
            dark = 0;
            lookVersion = ScreenLayout.Version;
            if (question != look)
            {
                if (question >= 0)
                {
                    RootsSheet s = Near(question);
                    bool stands = look < 0 && whole.Show > 0.5f && whole.Go >= 1;
                    // (one that is folding back just now unfolds again from where it is)
                    if (folding != question) (s.Came, s.Go, s.Show, s.Grown, s.Since, s.Rest) = (stands, stands ? 0 : 1, stands ? 1 : 0, 0, -1, 1);
                    whole.Hide = stands || folding == question ? question : -1;
                    folding = -1;
                }
                else
                {
                    folding = look;
                    near[look].Came = true;
                    whole.Hide = look;
                    // the whole stood there before: it need not grow anew
                    whole.Since = 0;
                    whole.Grown = 1e6f;
                    whole.Go = 1;
                }
            }

            look = question;
            called = question >= 0 ? kind : null;
            from = place;
            root.Rig.FlyTo(NearPose(root.CurrentPreset.Pose(), kind), seconds);
            if (seconds > 0) return;
            foreach (RootsSheet s in near)
            {
                if (s == null) continue;
                s.Go = s == Mine ? 1 : 0;
            }
        }

        RootsSheet Mine => look >= 0 ? near[look] : whole;

        /// <summary>The camera before the near look that is open, or before the whole.</summary>
        CameraPose NearPose(CameraPose all, string kind = null)
        {
            if (look < 0) return all;
            RootsData.Layout l = near[look].Layout;
            all.Distance *= l.zoom;
            all.Target = RootsFrame.At(Middle(l, kind), madeTall);
            return all;
        }

        /// <summary>The place in the middle of the screen when a near look opens: a page longer than the screen begins at its top, or at one of its
        /// kinds.</summary>
        Vector2 Middle(RootsData.Layout l, string kind)
        {
            Vector2 screen = Screen_ * l.zoom;
            float high = Mathf.Max(0, l.size[1] - screen.y), top = l.corner[1];
            float from_ = kind != null && l.eqs.TryGetValue(RootsData.KindKey + kind, out float[] at) ? Mathf.Clamp(top - at[1] - 155 * l.zoom, 0, high) : 0;
            // (a screen higher than the page, or than the one it was made for, has it in its middle)
            float spare = Mathf.Max(0, screen.y - l.size[1]) * 0.5f;
            return new Vector2(l.corner[0] + l.size[0] * 0.5f, top + spare - from_ - screen.y * 0.5f);
        }

        /// <summary>The screen in canvas units of the layouts.</summary>
        static Vector2 Screen_ => ScreenLayout.IsPortrait
            ? new Vector2(RootsFrame.Tall.x, RootsFrame.Tall.x / Mathf.Clamp(ScreenLayout.Aspect, 0.4f, 1))
            : new Vector2(RootsFrame.Wide.y * Mathf.Max(ScreenLayout.Aspect, 1), RootsFrame.Wide.y) * Mathf.Max(1, 16f / 9 / Mathf.Max(1, ScreenLayout.Aspect));

        // ------------------------------------------------------------------ the hand

        Func<Ray, Vector3?> body;
        Func<CameraPose, CameraPose, CameraPose> keep;
        bool steering, hand;

        /// <summary>One flat drawing: a drag pulls it along, the wheel goes to what is under the cursor, nothing turns it.</summary>
        void Steer(CameraRig rig, bool on)
        {
            if (on)
            {
                (rig.Body, rig.Keep, rig.BodyTurns, rig.Lowest, rig.BodyMinDistance) = (body, keep, true, -89, 1.2f);
                steering = true;
                return;
            }

            if (!steering) return;
            steering = false;
            if (rig.Body == body) (rig.Body, rig.Keep, rig.Lowest, rig.BodyMinDistance) = (null, null, 5, 0.3f);
        }

        Vector3? Body(Ray ray) => new Plane(stage.forward, stage.position).Raycast(ray, out float t) ? ray.GetPoint(t) : (Vector3?)null;

        CameraPose Keep(CameraPose was, CameraPose now)
        {
            CameraRig rig = GraphRoot.Instance.Rig;
            Transform eye = rig.Cam.transform;
            // a drag, which would turn the view, pulls the drawing along
            Vector2 way = new Vector2(Mathf.DeltaAngle(was.Yaw, now.Yaw), was.Pitch - now.Pitch) / Mathf.Max(rig.OrbitSensitivity, 1e-3f);
            (now.Yaw, now.Pitch) = (was.Yaw, was.Pitch);
            now.Target -= (eye.right * way.x + eye.up * way.y) * (2 * now.Distance * Mathf.Tan(rig.Cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(Screen.height, 1));
            now.Distance = Mathf.Min(now.Distance, GraphRoot.Instance.CurrentPreset.Pose().Distance);
            // the middle of the screen stays on the sheet
            RootsSheet sheet = Mine;
            if (sheet == null) return now;
            RootsData.Layout l = sheet.Layout;
            Vector2 screen = Screen_ * (now.Distance / GraphRoot.Instance.CurrentPreset.Pose().Distance);
            Vector3 at = Quaternion.Inverse(Quaternion.Euler(RootsFrame.Pitch, RootsFrame.Yaw, 0)) * (now.Target - RootsFrame.BigBang(RootsFrame.Warp())) / RootsFrame.Unit(madeTall);
            float left = l.corner[0], right = left + l.size[0], top = l.corner[1], foot = top - l.size[1];
            Vector2 held = new Vector2(Within(at.x, left, right, screen.x), Within(at.y, foot, top, screen.y));
            now.Target = RootsFrame.At(held, madeTall);
            hand = pulled = true;
            return now;
        }

        /// <summary>The middle of the screen between two edges of a sheet: where the screen is larger, in the middle; else no farther than a third of
        /// the screen past an edge.</summary>
        static float Within(float x, float a, float b, float screen)
        {
            float room = Mathf.Max(0, (b - a - screen) * 0.5f) + screen * 0.33f, middle = (a + b) * 0.5f;
            return Mathf.Clamp(x, middle - room, middle + room);
        }

        void Keys(GraphRoot root, CameraRig rig)
        {
            // (with a sheet open the keys are the sheet's: Esc closes it and nothing behind it)
            if (stand != Stand.Rules || root.TourActive || HudKit.TypingInField() || Hud.SheetUp) return;
            Keyboard kb = Keyboard.current;
            if (kb == null) return;
            int n = data.questions.Length;
            if (kb.rightArrowKey.wasPressedThisFrame) Look(look < 0 ? 0 : (look + 1) % n, 1.3f);
            else if (kb.leftArrowKey.wasPressedThisFrame) Look(look < 0 ? n - 1 : (look + n - 1) % n, 1.3f);
            else if (kb.downArrowKey.wasPressedThisFrame && (look >= 0 || hand)) Look(-1, 1.3f);
            else if (kb.escapeKey.wasPressedThisFrame)
            {
                // a law's card closes first, then the near look; then it leads back to where one came from
                if (LawDesk.Shown != null) LawDesk.Show(null);
                else StepBack();
            }
        }

        void StepBack()
        {
            if (look >= 0 || hand) Look(-1, 1.3f);
            else if (before != null) GraphRoot.Instance.Focus(before);
        }

        // ------------------------------------------------------------------ room for a card

        bool tourSet, aside, pulled;
        CameraPose asideFrom;

        /// <summary>The card of a law that is shown must not lie on its equation: the drawing moves only as far as it must, and back when the card is
        /// closed, unless a hand has moved it since.</summary>
        void MakeRoom(CameraRig rig)
        {
            LawCard card = LawCard.Current;
            // (on an upright screen the card takes nearly all of it and shows the equation itself: nothing to make room for)
            bool open = stand == Stand.Rules && LawDesk.Shown != null && card != null && card.Open && !ScreenLayout.IsPortrait;
            if (!open)
            {
                roomFor = null;
                if (!aside) return;
                aside = false;
                if (!pulled && stand == Stand.Rules && !rig.Flying) rig.FlyTo(asideFrom, 0.7f);
                return;
            }

            if (roomFor == LawDesk.Shown || rig.Flying) return;
            RootsSheet s = Standing();
            if (s == null) return;
            roomFor = LawDesk.Shown;
            RootItem i = s.Of(LawDesk.Shown.id);
            if (i == null) return;
            Rect box = OnScreen(s, i, rig.Cam), over_ = card.OnScreen;
            float air = 24 * ScreenLayout.UiScale;
            if (!box.Overlaps(new Rect(over_.x - air, over_.y - air, over_.width + 2 * air, over_.height + 2 * air))) return;
            Vector2 way = new Vector2(over_.xMin - 3 * air - box.xMax, 0);
            if (!aside) asideFrom = rig.Pose;
            aside = true;
            pulled = false;
            CameraPose to = rig.Pose;
            to.Target -= rig.Cam.transform.rotation * way / pixels;
            rig.FlyTo(to, 0.7f);
        }

        Law roomFor;

        Rect OnScreen(RootsSheet s, RootItem i, Camera cam)
        {
            Vector2 a = cam.WorldToScreenPoint(World(s, i.Box.min)), b = cam.WorldToScreenPoint(World(s, i.Box.max));
            return Rect.MinMaxRect(a.x, a.y, b.x, b.y);
        }

        /// <summary>The tour's stop at "The rules" speaks from a card: the drawing stands in the room beside it, on a tall screen above it, a little
        /// smaller where it must.</summary>
        void BesideTheTour(GraphRoot root, CameraRig rig)
        {
            MakeRoom(rig);
            if (stand != Stand.Rules || root.CurrentPreset == null || root.CurrentPreset.Id != RootsFrame.View) return;
            Director.DirectorMode tour = Director.DirectorMode.Current;
            if (!root.TourActive)
            {
                // the tour was left here: the whole stands in the middle again, with all it has room for
                if (whole == null || whole.Layout.name == Whole) return;
                tourSet = false;
                (from, leading) = (place, true);
                Aim(root.CurrentPreset);
                (whole.Came, whole.Go, whole.Rest, whole.Show, whole.Grown, whole.Since) = (false, 1, 1, 1, 0, -1);
                rig.FlyTo(root.CurrentPreset.Pose(), 0.8f);
                return;
            }

            if (tourSet || look >= 0 || tour == null || tour.CurrentStepId != "rules" || !tour.TryGetCardRect(out Rect card)) return;
            tourSet = true;
            bool tall = ScreenLayout.IsPortrait;
            CameraPose pose = root.CurrentPreset.Pose();
            Vector2 screen = new Vector2(ScreenLayout.Width, ScreenLayout.Height) / UiFactory.CanvasScale;
            Rect free = tall ? Rect.MinMaxRect(0, card.yMax + 8, screen.x, screen.y - 90) : Rect.MinMaxRect(card.xMax + 16, 100, screen.x - 8, screen.y - 100);
            // the box of what is drawn, in the layout's units from the Big Bang
            Rect drawn = Drawn(whole);
            float now = screen.y / Screen_.y, fits = Mathf.Min(now, Mathf.Min(free.width / drawn.width, free.height / drawn.height));
            pose.Distance *= now / fits;
            pose.Target = RootsFrame.At(drawn.center - (free.center - screen * 0.5f) / fits, tall);
            rig.FlyTo(pose, Mathf.Max(1.2f, rig.Flying ? rig.FlightSeconds * (1 - rig.FlightShare) : 0));
        }

        static Rect Drawn(RootsSheet s)
        {
            Vector3 star = new Vector3(s.Layout.star[0], s.Layout.star[1], s.Layout.star[2]);
            Vector2 lo = (Vector2)star - Vector2.one * star.z, hi = (Vector2)star + Vector2.one * star.z;
            foreach (RootItem i in s.Items)
            {
                With(i.Box);
                if (i.Name.width > 0) With(i.Name);
            }

            foreach ((Rect box, int _, string _) in s.Asked) With(box);
            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);

            void With(Rect box)
            {
                lo = Vector2.Min(lo, box.min);
                hi = Vector2.Max(hi, box.max);
            }
        }

        // ------------------------------------------------------------------ the pointer

        void Unpoint()
        {
            if (over?.Law != null) LawDesk.Unpoint(over.Law);
            over = null;
            overStar = false;
            Heat(-1);
        }

        /// <summary>What the pointer is over and can be clicked stands out: the others go back a little.</summary>
        void Heat(int to)
        {
            if (hot == to) return;
            if (hot >= 0) wasHot = hot;
            hot = to;
            if (stand == Stand.Rules || label == null) return;
            label.Color = hot >= 0 ? Color.white : GraphStyle.Text;
            GraphRoot.Instance.Labels.MarkDirty();
        }

        internal RootItem Over => over;

        internal bool OverStar => overStar;

        /// <summary>The equation at a place of a sheet: right on it or on its name, else the nearest within so much.</summary>
        static RootItem Under(RootsSheet s, Vector2 p, float reach)
        {
            RootItem best = null;
            float least = reach;
            foreach (RootItem i in s.Items)
            {
                if (!i.Written) continue;
                float d = Mathf.Min(Away(i.Box, p), i.Name.width > 0 ? Away(i.Name, p) : 1e9f);
                if (d >= least) continue;
                least = d;
                best = i;
            }

            return best;
        }

        static float Away(Rect r, Vector2 p) => new Vector2(Mathf.Max(0, Mathf.Max(r.xMin - p.x, p.x - r.xMax)), Mathf.Max(0, Mathf.Max(r.yMin - p.y, p.y - r.yMax))).magnitude;

        void Pointer(GraphRoot root, CameraRig rig, bool visible)
        {
            dark = Mathf.MoveTowards(dark, hot >= 0 && stand == Stand.Rules ? 1 : 0, GraphTime.Delta * 5);
            stepped = Mathf.MoveTowards(stepped, LawDesk.Shown != null && stand == Stand.Rules && !root.TourActive ? 1 : 0, GraphTime.Delta * 3);
            RootsSheet s = visible && !root.TourActive ? Standing() : null;
            bool small = stand != Stand.Rules;
            // what a flight brings under a pointer that has not moved since is not what it points at
            Vector2 screen = PointerInput.Position;
            bool released = PointerInput.ReleasedThisFrame, pressed = PointerInput.PressedThisFrame;
            if (rig.Flying) (waits, waitsAt) = (true, screen);
            else if (pressed || (screen - waitsAt).sqrMagnitude > 16 * LabelSystem.UiScale * LabelSystem.UiScale) waits = false;
            RootItem at = null;
            bool star = false;
            int question = -1;
            string kind = null;
            if (s != null && pointedByWord != null && !small) at = s.Of(pointedByWord.id);
            if (s == null || !PointerInput.Available)
            {
                if (at == null) Unpoint();
                else over = at;
                pressValid = false;
                return;
            }

            // at a press and its release the interface is asked afresh: its own answer is from the last movement, and after a card was closed
            // by key it would still say that the card is under the pointer
            bool ui = Hud.SheetUp || ((released || pressed) && !PointerInput.IsXr ? OverUiNow(screen) : HudKit.PointerOverUi());
            if (at == null && !ui && !waits && !InKey(screen / UiFactory.CanvasScale) && OnSheet(s, rig.Cam, screen, out Vector2 p))
            {
                float reach = 9 * LabelSystem.UiScale * s.Layout.star[2] / (place.Radius * pixels);
                at = Under(s, p, reach);
                foreach ((Rect box, int q, string of) in s.Asked)
                {
                    if (Away(box, p) < reach) (question, kind) = (q, of);
                }

                if (at == null && question < 0)
                {
                    star = Vector2.Distance(p, s.Layout.Centre) < s.Layout.star[2] * 1.02f;
                    if (!star && !small)
                    {
                        foreach ((Vector2[] line, int q) in s.Limbs)
                        {
                            if (q >= 0 && Near(line, p, reach)) question = q;
                        }
                    }
                }
            }

            if (at?.Form != null && !small) (question, kind) = (at.Question, at.Form.id);
            if (small && root.Labels.Hovered != null && root.Labels.Hovered != label) (at, star) = (null, false);
            Heat(small ? at != null || star || root.Labels.Hovered == label ? 0 : -1 : look < 0 && LawDesk.Shown == null ? question : -1);

            Law was = over?.Law, now = at?.Law;
            if (was != now)
            {
                if (was != null) LawDesk.Unpoint(was);
                if (now != null) LawDesk.Point(now);
            }

            over = at;
            overStar = star;

            if (pressed)
            {
                pressAt = screen;
                pressValid = !ui;
            }

            if (!released || !pressValid) return;
            pressValid = false;
            if (rig.DraggedGround || (screen - pressAt).sqrMagnitude > 36 * LabelSystem.UiScale * LabelSystem.UiScale) return;
            if (small)
            {
                // (the word "The rules" has its own click; an equation opens with its question, and the light goes to it)
                if (root.Labels.Hovered == null && at?.Form != null) Look(at.Question, 1.6f, at.Form.id);
                else if (root.Labels.Hovered == null && star) OpenView();
                return;
            }

            if (at?.Law != null) LawDesk.Show(at.Law);
            else if (look < 0 && question >= 0) Look(question, 1.3f, kind);
            else if (LawDesk.Shown != null) LawDesk.Show(null);
        }

        bool InKey(Vector2 at) => at.y < key.z || at.y > key.w || at.y < key.x && at.x < key.y;

        static bool Near(Vector2[] line, Vector2 p, float reach)
        {
            for (int i = 1; i < line.Length; i++)
            {
                Vector2 way = line[i] - line[i - 1];
                float along = Mathf.Clamp01(Vector2.Dot(p - line[i - 1], way) / Mathf.Max(way.sqrMagnitude, 1e-4f));
                if ((line[i - 1] + way * along - p).sqrMagnitude < reach * reach) return true;
            }

            return false;
        }

        PointerEventData asked;
        readonly List<RaycastResult> hits = new List<RaycastResult>(8);

        bool OverUiNow(Vector2 at)
        {
            EventSystem events = EventSystem.current;
            if (events == null) return false;
            if (asked == null) asked = new PointerEventData(events);
            asked.position = at;
            hits.Clear();
            events.RaycastAll(asked, hits);
            return hits.Count > 0;
        }

        /// <summary>Where the pointer's card stands by: the pointer, or for a word of a list the equation itself.</summary>
        internal Vector2 CardAt(Camera cam)
        {
            RootsSheet s = pointedByWord != null && over != null ? Standing() : null;
            return s != null ? (Vector2)cam.WorldToScreenPoint(World(s, new Vector2(over.Box.center.x, over.Box.yMin))) : PointerInput.Position;
        }

        // ------------------------------------------------------------------ for others

        static RootsLayer current;

        /// <summary>The pointer is on the small rules: what lies behind them does not answer.</summary>
        public static bool Pointed => current != null && current.stand != Stand.Rules && (current.over != null || current.overStar);

        /// <summary>How far to the right a name must move (pixels) so that the small E8, its equations and its strand, in "Everything" and
        /// "Cosmos", stay so far to its left; 0 where they do already.</summary>
        public static float ClearOfWood(Camera cam, Rect name, float gap)
        {
            RootsLayer r = current;
            // (during the tour nothing of it is drawn: there is nothing to keep off)
            if (r == null || !r.built || r.round == null || r.strand == null || r.stand != Stand.Cosmos && r.stand != Stand.Everything || GraphRoot.Instance.TourActive) return 0;
            float need = 0;
            Vector2[] strand = r.strand;
            for (int i = 1; i < strand.Length; i++)
            {
                Vector2 a = cam.WorldToScreenPoint(r.World(r.round, strand[i - 1])), b = cam.WorldToScreenPoint(r.World(r.round, strand[i]));
                for (int k = 0; k <= 2; k++)
                {
                    Vector2 s = Vector2.Lerp(a, b, k * 0.5f);
                    if (s.y > name.yMin - 2 && s.y < name.yMax + 2 && s.x < name.xMax + need && s.x > name.xMin - name.width) need = Mathf.Max(need, s.x + 2 + gap - name.xMin);
                }
            }

            return need;
        }
    }
}
