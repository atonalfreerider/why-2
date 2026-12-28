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
        Vector2 pressAt, askedAt;
        bool pressValid;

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
                Glance = 9, Hidden = true, OnClick = OpenView
            };
            ctx.Labels.Add(label);

            current = this;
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
            DropSheets();
            eight?.Drop();
            Shine(0);
            DropLight();
            Hud.Say(null);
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

            string shape = tall ? "tall" : "wide", name = stand == Stand.Cosmos ? "round-cosmos" : "round-" + shape;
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
                    strand = Strand(data.Of(name).star[2], bang);
                    round = new RootsSheet(data, data.Of(name), null, book, letters, stage, strand) { Grown = 1e6f, Rest = alpha < 0.02f ? 1 : 0 };
                }
            }

            if (stand != Stand.Rules) return;
            if (whole != null && whole.Layout.name != Whole)
            {
                whole.Drop();
                whole = null;
            }

            if (whole == null) whole = new RootsSheet(data, data.Of(Whole), Kinds(shape), book, letters, stage, null);
        }

        /// <summary>The layout of the whole drawing: the tour, which speaks from a card, has one of its own beside that card.</summary>
        static string Whole => GraphRoot.Instance.TourActive ? ScreenLayout.IsPortrait ? "tour-tall" : "tour-wide" : ScreenLayout.IsPortrait ? "rules-tall" : "rules-wide";

        /// <summary>The kinds round the small E8, where the whole drawing takes its equations from; made for that alone where it was not seen.</summary>
        RootsSheet Kinds(string shape)
        {
            if (round != null && round.Layout.name == "round-" + shape) return round;
            round?.Drop();
            return round = new RootsSheet(data, data.Of("round-" + shape), null, book, letters, stage, null) { Grown = 1e6f };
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
        Vector2[] Strand(float radius, Vector2 bang)
        {
            // from its topmost point, clear of the equations' lines, and into the Big Bang from below, to the right of that name
            Vector2 a = data.Points[data.Outer(Vector2.up)] * radius;
            Vector2 b = a + new Vector2(bang.x * 0.12f, (bang.y - a.y) * 0.62f), c = bang + new Vector2(Mathf.Max(bang.x * 0.09f, 28), (a.y - bang.y) * 0.78f);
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
                // its place counts from the lower left of the screen; where the Big Bang stands there, the view's own camera says
                RootsData.Layout l = data.Of(to == Stand.Cosmos ? "round-cosmos" : tall ? "round-tall" : "round-wide");
                Vector3 eye = Quaternion.Inverse(facing) * (RootsFrame.BigBang(preset.Warp()) - pose.Target) + Vector3.forward * pose.Distance;
                Vector2 screen = new Vector2(ScreenLayout.Width, ScreenLayout.Height) / UiFactory.CanvasScale;
                float u = 2 * Mathf.Max(eye.z, 0.1f) * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / screen.y;
                Vector2 star = new Vector2(l.star[0], l.star[1]), at = screen * 0.5f + (Vector2)eye / u;
                // (on an upright screen it hangs so far under the Big Bang, for it shares the room between that and the button "Why are you here?", which
                // both move with the picture; but not down to the key)
                if (tall) star.y = Mathf.Max(at.y - UnderBang, 210);
                bang = at - star;
                aim = new Place { At = -bang * u, Radius = l.star[2] * u, Unit = u };
            }

            MakeSheets(bang);
        }

        const float UnderBang = 107;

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
            // while a tour or the opening runs, nothing of this shows by itself; the tour's stop at "The rules" asks for it
            bool away = root.TourActive && stand != Stand.Rules || GraphReveal.On || GraphScene.Current != GraphScene.Why;
            float dt = GraphTime.Delta, share = rig.Flying ? rig.FlightShare : 1;
            // in the present the rules have no place: the money's scale stands there
            float want = away || stand == Stand.None || FrontierRoot.Here && !rig.Flying ? 0 : 1;
            // leaving "The rules" they go along for half the way, so that the flight does not pass through a black screen
            if (!away && fromRules && stand == Stand.None && rig.Flying && share < 0.5f) want = alpha;
            if (!rig.Flying || share >= 0.5f) fromRules = false;
            if (alpha <= 0 && want > 0 && stand != Stand.Rules) AimHere(root.CurrentPreset, rig.Goal);
            alpha = Mathf.MoveTowards(alpha, want, dt * (want < alpha ? 2.4f : 1.2f));
            if (!rig.Flying) leading = false;
            // (a flight that a hand broke off goes on softly from where it is)
            place = leading ? Place.Move(from, aim, Smooth(share)) : (place.At - aim.At).sqrMagnitude < 1e-6f ? aim : Place.Move(place, aim, 1 - Mathf.Exp(-6 * dt));

            bool visible = alpha > 0.004f;
            bool here = stand == Stand.Rules && !away;
            Hud.Say(look >= 0 && here ? data.questions[look].text : null);
            Steer(rig, here && !root.TourActive && !Xr.XrSession.Active);
            Silence(ctx, here);
            Shine(Mathf.MoveTowards(shine, here ? 1 : 0, dt * 1.6f));
            // closed, with no law shown: nothing works
            if (!visible && !put && stand == Stand.None && LawDesk.Shown == null && words.Still && wordIn == 0 && !lightR.enabled && over == null) return;

            if (wordIn > 0 && --wordIn == 0) Look(wordLook, 0);
            BesideTheTour(root, rig);
            Keys(root, rig);
            Grow(rig, share, dt);
            Put(ctx, rig.Cam, visible);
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
                    round.Show = 1;
                    round.Written = whole != null && whole.Show > 0 && whole.Go > 0 ? 0 : 1;
                    // (its strand ends in the Big Bang only where it stands: it comes when E8 has come to rest)
                    round.Rest = Mathf.MoveTowards(round.Rest, !leading || share > 0.9f ? 1 : 0, dt * 3);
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

            bool named = (stand == Stand.Everything || stand == Stand.Cosmos) && alpha > 0.5f && !leading;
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

        /// <summary>How far down the title reaches on an upright screen, with two lines under the name (canvas units).</summary>
        internal const float TitleFoot = 88;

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
            float from_ = kind != null && l.eqs.TryGetValue(RootsData.KindKey + kind, out float[] at) ? Mathf.Clamp(top - at[1] - 130 * l.zoom, 0, high) : 0;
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
                // a law's card closes first
                if (LawDesk.Shown != null) LawDesk.Show(null);
                else if (look >= 0 || hand) Look(-1, 1.3f);
            }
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
                lo = Vector2.Min(lo, i.Box.min);
                hi = Vector2.Max(hi, i.Box.max);
            }

            return Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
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

        /// <summary>The equation at a place of a sheet: right on it or on its name, else the nearest within so much, or a bare twig.</summary>
        static RootItem Under(RootsSheet s, Vector2 p, float reach)
        {
            RootItem best = null;
            float least = reach;
            foreach (RootItem i in s.Items)
            {
                float d = i.Written ? Mathf.Min(Away(i.Box, p), i.Name.width > 0 ? Away(i.Name, p) : 1e9f) : Mathf.Max(reach * 0.35f, Vector2.Distance(p, i.At));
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
            RootItem at = null;
            bool star = false;
            int question = -1;
            if (s != null && pointedByWord != null && !small) at = s.Of(pointedByWord.id);
            if (s == null || !PointerInput.Available)
            {
                if (at == null) Unpoint();
                else over = at;
                pressValid = false;
                return;
            }

            Vector2 screen = PointerInput.Position;
            bool released = PointerInput.ReleasedThisFrame, pressed = PointerInput.PressedThisFrame;
            // at a press and its release the interface is asked afresh: its own answer is from the last movement, and after a card was closed
            // by key it would still say that the card is under the pointer
            bool ui = Hud.SheetUp || ((released || pressed) && !PointerInput.IsXr ? OverUiNow(screen) : HudKit.PointerOverUi());
            if (at == null && !ui && !rig.Flying && !InKey(screen / UiFactory.CanvasScale) && OnSheet(s, rig.Cam, screen, out Vector2 p))
            {
                float reach = 9 * LabelSystem.UiScale * s.Layout.star[2] / (place.Radius * pixels);
                at = Under(s, p, reach);
                foreach ((Rect box, int q) in s.Asked)
                {
                    if (Away(box, p) < reach) question = q;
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

            if (at?.Form != null && !small) question = at.Question;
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
                // (the word "The rules" has its own click)
                if (root.Labels.Hovered == null && (at != null || star)) OpenView();
                return;
            }

            if (at?.Law != null) LawDesk.Show(at.Law);
            else if (look < 0 && question >= 0) Look(question, 1.3f, at?.Form?.id);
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
