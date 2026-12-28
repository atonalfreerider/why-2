using System;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Why.Axis;
using Why.Frontier;
using Why.UI;

namespace Why.Laws
{
    /// <summary>
    /// The roots under the Big Bang (Data/laws/shapes.json and the book of laws): five limbs, one for each question the laws answer, each forking
    /// into the kinds of law, each kind a figure whose plates are its laws. They stand small and quiet in "Everything", their upper parts in
    /// "Cosmos", whole in the view "The rules" with five nearer looks, and nowhere else. A pointer on a plate tells its law; a click shows it on
    /// the desk (<see cref="LawDesk"/>), and while a law is shown its light runs from its plate into the Big Bang and along our line to the moment
    /// it began to rule.
    /// </summary>
    [GraphScenes(GraphScene.Why)]
    public sealed partial class RootsLayer : GraphLayer
    {
        /// <summary>After the book (LawsLayer) and after whatever else sets the camera or silences names each frame.</summary>
        public override int Order => 63;
        public override string[] Needs => Nothing;

        public override IEnumerable<string> RequiredTexts => new[] { RootsData.Path };

        /// <summary>Where the roots stand: not at all, small under the clock, their upper parts, or whole.</summary>
        enum Stand { None, Everything, Cosmos, Rules }

        struct Lay
        {
            public float Alpha, Scale, Back, Lean, Drop, Sx, Sy, Light, Wide, FadeFrom, FadeTo, Side, Figures, Above;

            /// <summary>Between these depths under the beginning the fan goes over to the side.</summary>
            public float KneeFrom, KneeTo;

            public static Lay Move(Lay a, Lay b, float k)
            {
                a.Alpha = Mathf.Lerp(a.Alpha, b.Alpha, k);
                a.Scale = Mathf.Lerp(a.Scale, b.Scale, k);
                a.Lean = Mathf.Lerp(a.Lean, b.Lean, k);
                a.Sy = Mathf.Lerp(a.Sy, b.Sy, k);
                a.Light = Mathf.Lerp(a.Light, b.Light, k);
                a.Wide = Mathf.Lerp(a.Wide, b.Wide, k);
                a.FadeFrom = Mathf.Lerp(a.FadeFrom, b.FadeFrom, k);
                a.FadeTo = Mathf.Lerp(a.FadeTo, b.FadeTo, k);
                a.Sx = Mathf.Lerp(a.Sx, b.Sx, k);
                a.Back = Mathf.Lerp(a.Back, b.Back, k);
                a.Drop = Mathf.Lerp(a.Drop, b.Drop, k);
                a.Side = Mathf.Lerp(a.Side, b.Side, k);
                a.Figures = Mathf.Lerp(a.Figures, b.Figures, k);
                a.Above = Mathf.Lerp(a.Above, b.Above, k);
                a.KneeFrom = Mathf.Lerp(a.KneeFrom, b.KneeFrom, k);
                a.KneeTo = Mathf.Lerp(a.KneeTo, b.KneeTo, k);
                return a;
            }
        }

        const int Rows = 5, LimbMost = 32;

        static readonly int PartsId = Shader.PropertyToID("_LwParts"), LayId = Shader.PropertyToID("_LwLay"), FadeId = Shader.PropertyToID("_LwFade"),
            DropId = Shader.PropertyToID("_LwDrop"), LimbId = Shader.PropertyToID("_LwLimb"), GlintId = Shader.PropertyToID("_LwGlint"), WideId = Shader.PropertyToID("_LwWide"),
            KneeId = Shader.PropertyToID("_LwKnee"), LimbToId = Shader.PropertyToID("_LwLimbTo"), LimbAtId = Shader.PropertyToID("_LwLimbAt");

        RootsData data;
        RootsBuild build;
        LawBook book;
        bool phone, built;

        Transform stage;
        MeshRenderer figuresR, limbsR;
        Material figureM, limbM;
        Texture2D parts;
        readonly Vector4[] limbs = new Vector4[LimbMost];

        Stand stand;
        Lay lay, aim;
        Quaternion facing = Quaternion.identity, facingAim = Quaternion.identity;

        /// <summary>How fully the view "The rules" stands: its names come with it.</summary>
        float full;

        /// <summary>The near look that is open: a question's number, -1 the whole fan.</summary>
        int look = -1;

        /// <summary>How fully each figure is there: in a near look those of other questions go.</summary>
        float[] near;

        /// <summary>A near look sets its question's figures side by side, each as large as the others, with room under it for its name and formula:
        /// how far each figure has gone to that place (0 to 1), by how much it goes, how large it becomes there, and where its words stand
        /// from its middle.</summary>
        float[] gone, goSize, swell;

        Vector3[] goBy, shift, wordsAt;

        /// <summary>Each figure's pieces at rest, from its middle: what a near look makes room for.</summary>
        Rect[] rest;

        readonly Vector4[] limbTo = new Vector4[LimbMost], limbAt = new Vector4[LimbMost];

        /// <summary>The fan as it stood when the view changed: a flight leads from it to the new one.</summary>
        Lay from;

        bool leading, fromRules, refly;
        int lookVersion, lookTurn;
        /// <summary>Where the figures of a near look and their words are on the way to their places.</summary>
        Vector3[] goByNow, wordsNow;
        float[] goSizeNow;
        /// <summary>The angle between the fan and the eye at take-off, and how far the flight under way had come in the frame before.</summary>
        Quaternion turnedBy = Quaternion.identity;
        float flownShare = 2;

        /// <summary>What the pointer is over and can be clicked: a question's root (0 to 4), the whole small fan (5), or nothing (-1).</summary>
        int hot = -1;

        RootsWords words;
        LabelSpec label;
        bool silencing;

        /// <summary>The plate under the pointer, or the dashes of another universe (-1: none).</summary>
        RootPart over;

        int overOther = -1;
        Law pointedByWord;
        Vector2 pressAt;
        bool pressValid;

        public override void Prepare(GraphContext ctx)
        {
            data = RootsData.Load(ctx.Text(RootsData.Path));
            if (data != null) build = new RootsBuild(data, phone);
        }

        void Awake() => phone = SystemInfo.deviceType == DeviceType.Handheld;

        public override void Upload(GraphContext ctx)
        {
            book = LawDesk.Book;
            if (data == null || book == null) return;
            Shader figure = Shader.Find("Why/LwRoot"), limb = Shader.Find("Why/LwRootLimb"), light = Shader.Find("Why/LwRootLight");
            if (figure == null || limb == null || light == null) return;
            figureM = new Material(figure);
            limbM = new Material(limb);
            parts = new Texture2D(RootsBuild.MostParts, Rows, TextureFormat.RGBAFloat, false, true) { name = "LwRootParts", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            figureM.SetTexture(PartsId, parts);

            stage = new GameObject("Roots").transform;
            stage.SetParent(transform, false);
            figuresR = Add("RootFigures", build.Figures.ToMesh("RootFigures", false), figureM);
            limbsR = Add("RootLimbs", build.Limbs.ToMesh("RootLimbs", true), limbM);
            BuildLight(new Material(light));
            BuildMotion();

            int count = data.forms.Length;
            near = new float[count];
            for (int i = 0; i < near.Length; i++) near[i] = 1;
            gone = new float[count];
            goSize = new float[count];
            swell = new float[count];
            goBy = new Vector3[count];
            shift = new Vector3[count];
            wordsAt = new Vector3[count];
            goByNow = new Vector3[count];
            goSizeNow = new float[count];
            wordsNow = new Vector3[count];
            rest = new Rect[count];
            for (int i = 0; i < count; i++)
            {
                goSize[i] = swell[i] = 1;
                rest[i] = RestBox(i);
            }

            words = new RootsWords(transform, data, book);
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
            built = true;
        }

        MeshRenderer Add(string name, Mesh mesh, Material material)
        {
            MeshRenderer r = AddMesh(name, mesh, material);
            r.transform.SetParent(stage, false);
            r.enabled = false;
            return r;
        }

        void OnDestroy()
        {
            LawDesk.ShownChanged -= OnShown;
            if (silencing) LabelSystem.Silenced = null;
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

        /// <summary>The pointer rests on a law's plate (none: on nothing).</summary>
        void SetRule(string v)
        {
            pointedByWord = book.Of(v);
            LawDesk.Point(pointedByWord);
        }

        void SetShown(string v) => LawDesk.Show(book.Of(v));

        // ------------------------------------------------------------------ the views

        public override void OnFocus(ViewPreset preset)
        {
            if (!built || preset == null) return;
            fitted = false;
            // the screen was turned or resized (the view is taken anew): the near look stays open and is laid out for the new shape
            if (preset.Id == RootsFrame.View && look >= 0 && ScreenLayout.Version != lookVersion) refly = true;
            else look = -1;
            // the names of the picture that was are gone at once
            words.Hush();
            fromRules = stand == Stand.Rules;
            from = lay;
            leading = true;
            Aim(preset);
            // a view taken without a flight: the fan stands as the view wants it at once
            if (!GraphRoot.Instance.Rig.Flying)
            {
                float alpha = lay.Alpha;
                lay = aim;
                lay.Alpha = alpha;
                facing = facingAim;
            }
        }

        void Aim(ViewPreset preset)
        {
            Stand to = preset.Id == "overview" ? Stand.Everything : preset.Id == "cosmos" ? Stand.Cosmos : preset.Id == RootsFrame.View ? Stand.Rules : Stand.None;
            bool portrait = ScreenLayout.IsPortrait;
            Lay next = lay;
            switch (to)
            {
                case Stand.Everything:
                    // the trunk goes straight down out of the Big Bang, clear of the lowest blade, and spreads to the left only below it, into the
                    // free black; on a tall screen it hangs where it is, small
                    next = portrait
                        ? new Lay { Scale = 0.34f, Lean = -0.9f, Drop = 6.4f, Sx = 0.62f, Sy = 0.85f, KneeFrom = 0.3f, KneeTo = 1.8f }
                        : new Lay { Scale = 0.50f, Lean = -13f, Drop = 3.5f, Sx = 0.68f, Sy = 1.35f, KneeFrom = 0.55f, KneeTo = 1.9f };
                    next.Alpha = 1;
                    next.Light = 0.66f;
                    next.Wide = 1.3f;
                    next.FadeFrom = 40;
                    next.FadeTo = 50;
                    next.Figures = 1;
                    next.Back = 1.3f;
                    break;
                case Stand.Cosmos:
                    // an upright or a squarish screen has no room for them left of the first blade: the time line names "The rules" there
                    next = new Lay
                    {
                        Alpha = GraphRoot.Instance.Rig.Cam.aspect < 1.5f ? 0 : 1, Scale = 0.52f, Lean = -5.6f, Drop = 2.0f, Sx = 0.42f, Sy = 1.35f,
                        Light = 0.62f, Wide = 1.1f, FadeFrom = 0.9f, FadeTo = 2.6f, Side = 0.5f, Back = 1.3f, KneeTo = 1.3f
                    };
                    break;
                case Stand.Rules:
                    next = new Lay { Alpha = 1, Scale = 1, Lean = 0, Sx = 1, Sy = RootsFrame.Stretch(portrait), Light = 1, Wide = 1, FadeFrom = 40, FadeTo = 50, Figures = 1, Above = 1, Back = 1, KneeTo = 1.3f };
                    break;
                default:
                    next.Alpha = 0;
                    break;
            }

            if (to != Stand.None)
            {
                CameraPose pose = preset.Pose();
                facingAim = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            }

            // coming out of nothing it stands where it belongs at once, and only its light comes
            if (to != Stand.None && lay.Alpha < 0.02f)
            {
                float alpha = lay.Alpha;
                lay = next;
                lay.Alpha = alpha;
                facing = facingAim;
            }

            stand = to;
            aim = next;
        }

        // ------------------------------------------------------------------ each frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!built) return;
            eye = rig.Cam;
            GraphRoot root = GraphRoot.Instance;
            // while a tour or the opening runs, nothing of this shows by itself; the tour's stop at "The rules" asks for it
            bool away = root.TourActive && stand != Stand.Rules || GraphReveal.On || GraphScene.Current != GraphScene.Why;
            float dt = GraphTime.Delta, k = 1 - Mathf.Exp(-4.2f * dt);
            Lay want = aim;
            // in the present the roots have no place: the money's scale stands there
            if (away || FrontierRoot.Here && !rig.Flying) want.Alpha = 0;
            // leaving "The rules" the fan goes along for half the way, so that the flight does not pass through a black screen
            else if (fromRules && stand == Stand.None && rig.Flying && rig.FlightShare < 0.5f) want.Alpha = from.Alpha;
            // (that half is over for good: a flight that takes its place begins at no share again and must not light the fan anew)
            if (!rig.Flying || rig.FlightShare >= 0.5f) fromRules = false;
            if (leading && rig.Flying)
            {
                // the shape of the fan goes with the flight, not by a clock of its own
                float alpha = lay.Alpha;
                lay = Lay.Move(from, want, Smooth(rig.FlightShare));
                lay.Alpha = Mathf.MoveTowards(alpha, want.Alpha, dt * (want.Alpha < alpha ? 2.4f : 0.8f));
            }
            else
            {
                // a flight that has arrived leaves nothing to creep after: what crept moved the names once more, after they had their places.
                // (one that a hand broke off goes on softly from where it is)
                if (leading && !rig.Flying && Same(rig.Pose, rig.Home))
                {
                    float alpha = lay.Alpha;
                    lay = want;
                    lay.Alpha = alpha;
                }

                leading = false;
                lay = Lay.Move(lay, want, k);
                lay.Alpha = Mathf.MoveTowards(lay.Alpha, want.Alpha, dt * 0.8f);
            }

            // in flight it faces the eye, never seen from its edge; its aim is the very direction at the end of the flight. A fan that was
            // seen at an angle (turned by hand) comes round to the eye in the first half of the flight, not in one frame
            if (rig.Flying && rig.FlightShare < flownShare)
                turnedBy = lay.Alpha < 0.02f ? Quaternion.identity : facing * Quaternion.Inverse(rig.Cam.transform.rotation);
            flownShare = rig.Flying ? rig.FlightShare : 2;
            facing = rig.Flying ? Quaternion.Slerp(turnedBy, Quaternion.identity, Smooth(rig.FlightShare * 2)) * rig.Cam.transform.rotation
                : Quaternion.Slerp(facing, facingAim, k);
            full = Mathf.MoveTowards(full, stand == Stand.Rules && !away && !(rig.Flying && rig.FlightShare < 0.55f && look < 0) ? 1 : 0, dt * 2.5f);

            bool visible = lay.Alpha > 0.004f;
            if (figuresR.enabled != visible) figuresR.enabled = limbsR.enabled = visible;
            Hud.Say(look >= 0 && stand == Stand.Rules && !away ? data.questions[look].text : null);
            // closed, with no law shown: nothing works
            if (!visible && stand == Stand.None && LawDesk.Shown == null && words.Still && wordIn == 0)
            {
                if (!lightR.enabled && over == null && !silencing && !turned) return;
            }

            if (wordIn > 0 && --wordIn == 0) Look(wordLook, 0);
            // (a turned screen is left to OnFocus, which comes later in this frame and keeps the near look)
            bool resized = ScreenLayout.Version != lookVersion && ScreenLayout.OrientationVersion == lookTurn;
            // a law's card opens or closes: the near look makes room for it, or takes it back (the room changes with the screen's size
            // too, which the line above has judged). One who has moved the view by hand keeps it, and the cells stay where they are
            bool card = ScreenLayout.Version == lookVersion && Mathf.Abs(FreeRight() - lookFree) > 1 && Stands(rig);
            if (look >= 0 && stand == Stand.Rules && (refly || resized || card) && !away)
            {
                refly = false;
                Look(look, 0.6f);
            }

            BesideTheTour(root, rig);
            Silence(ctx, stand == Stand.Rules && !away);
            Spread(dt);
            Place(ctx, rig.Cam);
            Keys(root, rig);

            if (visible)
            {
                for (int f = 0; f < near.Length; f++)
                    near[f] = Mathf.MoveTowards(near[f], look < 0 || data.forms[f].question == look ? 1 : 0, dt * 2);
                nearer = Mathf.MoveTowards(nearer, look < 0 ? 0 : 1, dt * 2);
                Pointer(root, rig);
                Move((float)(FlowClock.Seconds % 100000), dt);
                WriteParts();
            }
            else if (over != null || overOther >= 0 || hot >= 0) Unpoint();

            TickLight(rig, away);
            words.Tick(this, rig, dt);
            bool turns = stand == Stand.Rules && !away && !root.TourActive && !Xr.XrSession.Active;
            if (turns) rig.Turns = new Vector2(-4, 40);
            else if (turned) rig.Turns = null;
            turned = turns;
        }

        Camera eye;

        /// <summary>How fully a near look stands.</summary>
        float nearer;

        /// <summary>The figures of an open question go side by side, the others go home; the limbs that end in them go with them.</summary>
        void Spread(float dt)
        {
            float glide = 1 - Mathf.Exp(-7 * dt);
            for (int f = 0; f < gone.Length; f++)
            {
                // a figure that stands out already glides to a new place (a law's card opened or closed); one still at home takes it at once
                bool home = gone[f] <= 0;
                goByNow[f] = home || (goBy[f] - goByNow[f]).sqrMagnitude < 1e-4f ? goBy[f] : Vector3.Lerp(goByNow[f], goBy[f], glide);
                goSizeNow[f] = home || Mathf.Abs(goSize[f] - goSizeNow[f]) < 5e-3f ? goSize[f] : Mathf.Lerp(goSizeNow[f], goSize[f], glide);
                wordsNow[f] = home || (wordsAt[f] - wordsNow[f]).sqrMagnitude < 1e-4f ? wordsAt[f] : Vector3.Lerp(wordsNow[f], wordsAt[f], glide);
                gone[f] = Mathf.MoveTowards(gone[f], look >= 0 && data.forms[f].question == look ? 1 : 0, dt / 1.1f);
                float k = Smooth(gone[f]);
                shift[f] = goByNow[f] * k;
                swell[f] = Mathf.Lerp(1, goSizeNow[f], k);
            }

            for (int l = 0; l < build.LimbFigure.Length; l++)
            {
                int f = build.LimbFigure[l];
                if (f < 0) continue;
                Vector3 c = data.forms[f].At, to = Placed(c) + shift[f];
                limbTo[l] = new Vector4(to.x, to.y, to.z, 0);
                limbAt[l] = new Vector4(c.x, c.y, c.z, swell[f]);
            }

            limbM.SetVectorArray(LimbToId, limbTo);
            limbM.SetVectorArray(LimbAtId, limbAt);
        }

        /// <summary>Whether figures are still on their way to or from a near look.</summary>
        internal bool Spreading
        {
            get
            {
                for (int f = 0; f < gone.Length; f++)
                {
                    if (gone[f] != (look >= 0 && data.forms[f].question == look ? 1 : 0)) return true;
                    if (gone[f] > 0 && (goByNow[f] != goBy[f] || goSizeNow[f] != goSize[f] || wordsNow[f] != wordsAt[f])) return true;
                }

                return false;
            }
        }

        bool turned;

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

        Vector3 labelAt;

        /// <summary>The roots follow the Big Bang through every warp.</summary>
        void Place(GraphContext ctx, Camera cam)
        {
            // small beside the clock it stands behind the graph's names, which are tested against depth: the same picture to the eye, only
            // farther off
            Vector3 from_ = cam.transform.position;
            // (in a headset it stands on the Big Bang itself: farther off it would slide with every movement of the head)
            float back = Xr.XrSession.Active ? 1 : Mathf.Max(1, lay.Back);
            stage.SetPositionAndRotation(from_ + (RootsFrame.BigBang(GraphWarp.Current) - from_) * back, facing);
            stage.localScale = Vector3.one * (lay.Scale * back);
            Shader.SetGlobalVector(LayId, new Vector4(lay.Sx, lay.Sy, lay.Lean, lay.Side));
            Shader.SetGlobalVector(FadeId, new Vector4(lay.Alpha, lay.FadeFrom, lay.FadeTo, lay.Light));
            Shader.SetGlobalFloat(DropId, lay.Drop);
            Shader.SetGlobalFloat(WideId, lay.Wide);
            Shader.SetGlobalVector(KneeId, new Vector4(lay.KneeFrom, Mathf.Max(lay.KneeTo, lay.KneeFrom + 0.1f), 0, 0));

            bool named = (stand == Stand.Everything || stand == Stand.Cosmos) && lay.Alpha > 0.5f;
            if (label.Hidden == named)
            {
                label.Hidden = !named;
                ctx.Labels.MarkDirty();
            }

            if (!named) return;
            // under the fan; on a tall screen, where a button stands there, beside it
            bool tall = ScreenLayout.IsPortrait;
            Vector3 under = stand == Stand.Cosmos ? new Vector3(lay.Lean * 0.8f, -(3.4f * lay.Sy + lay.Drop), 0)
                : tall ? new Vector3(lay.Lean - 6.3f * lay.Sx - 2.1f, -3.4f * lay.Sy - lay.Drop, 0)
                : new Vector3(lay.Lean, -6.45f * lay.Sy - lay.Drop, 0);
            Vector3 at = stage.TransformPoint(under);
            if ((at - labelAt).sqrMagnitude < 1e-6f) return;
            labelAt = label.Data = at;
            ctx.Labels.MarkDirty();
        }

        /// <summary>A place of the fan in the world, where it stands under the shape of the screen (the shader's LwPlace).</summary>
        internal Vector3 Placed(Vector3 c)
        {
            float s = Mathf.InverseLerp(lay.KneeFrom, Mathf.Max(lay.KneeTo, lay.KneeFrom + 0.1f), -c.y);
            float d = Mathf.Clamp01(-c.y / 1.1f);
            return new Vector3(c.x * lay.Sx + lay.Lean * s * s * (3 - 2 * s), c.y * lay.Sy - lay.Drop * d * d * (3 - 2 * d), c.z);
        }

        internal Vector3 World(Vector3 placed) => stage.TransformPoint(placed);

        /// <summary>The middle of a figure in the fan's own units, and half its size.</summary>
        internal Vector3 FigureAt(int f) => Placed(data.forms[f].At) + shift[f];

        internal float FigureHalf(int f) => data.forms[f].size * swell[f];

        /// <summary>Where the top middle of a figure's words stands in a near look, in the fan's units.</summary>
        internal Vector3 WordsAt(int f) => FigureAt(f) + wordsNow[f];

        internal int LimbCount => build.Lines.Length;

        /// <summary>Whose root a limb is.</summary>
        internal int QuestionOf(int l)
        {
            int f = build.LimbFigure[l];
            return f >= 0 ? data.forms[f].question : Array.IndexOf(build.MainLimb, l);
        }

        internal int Points(int l) => build.Lines[l].Length;

        /// <summary>A point of a limb as it stands, in the fan's units (the shader's place of it).</summary>
        internal Vector3 LimbPoint(int l, int i)
        {
            Vector3 c = build.Lines[l][i], p = Placed(c);
            float goes = build.Goes[l][i];
            if (goes <= 0) return p;
            int f = build.LimbFigure[l];
            return Vector3.Lerp(p, FigureAt(f) + (c - data.forms[f].At) * swell[f], goes);
        }

        /// <summary>Half a limb's breadth this far out, in the fan's units.</summary>
        internal float LimbThick(int l, float share) => Mathf.Lerp(build.Thick[l][0], build.Thick[l][1], share) * lay.Wide;

        /// <summary>Where a main limb divides.</summary>
        internal Vector3 Fork(int q) => LimbPoint(build.MainLimb[q], build.Lines[build.MainLimb[q]].Length - 2);

        /// <summary>The place on the screen (pixels) that a figure's pieces take up, its fallen laws on the ground beneath with them or not.</summary>
        internal Rect FigureBox(Camera cam, int f)
        {
            float unit = stage.localScale.x * cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            Vector2 lo = Vector2.one * 1e9f, hi = -lo;
            foreach (RootPart p in build.Parts)
            {
                // a fallen law lies on the ground under its figure: not part of its outline
                if (p.Figure != f || p.Plate != null && p.Plate.grade == "fell" || p.Name == "runner" || p.Name == "glider") continue;
                Vector3 s = cam.WorldToScreenPoint(World(Standing(p)));
                if (s.z <= 0) continue;
                Vector2 r = Vector2.one * p.Half * swell[f] * unit / s.z;
                lo = Vector2.Min(lo, (Vector2)s - r);
                hi = Vector2.Max(hi, (Vector2)s + r);
            }

            return hi.x < lo.x ? default : Rect.MinMaxRect(lo.x, lo.y, hi.x, hi.y);
        }

        internal float Full => full;

        internal int Looking => look;

        internal Transform Fan => stage;

        internal float Scale => stage.localScale.x;

        // ------------------------------------------------------------------ near looks

        /// <summary>Opens the near look at one question's figures, or the whole fan (-1).</summary>
        internal void Look(int question, float seconds)
        {
            GraphRoot root = GraphRoot.Instance;
            if (root == null || !built) return;
            if (root.CurrentPreset == null || root.CurrentPreset.Id != RootsFrame.View)
            {
                root.Focus(RootsFrame.View, seconds);
                if (question < 0) return;
            }

            // (a flight taken up anew goes on from the shape the fan has, not from where the last one began)
            from = lay;
            look = question;
            lookVersion = ScreenLayout.Version;
            lookTurn = ScreenLayout.OrientationVersion;
            lookPose = question < 0 ? root.CurrentPreset.Pose() : NearPose(question, root.CurrentPreset.Pose());
            root.Rig.FlyTo(lookPose, seconds);
        }

        /// <summary>Whether the view still stands where the near look put it, or is on its way there.</summary>
        bool Stands(CameraRig rig) => Same(rig.Flying ? rig.Home : rig.Pose, lookPose);

        /// <summary>Whether two poses show the same picture.</summary>
        internal static bool Same(CameraPose at, CameraPose to)
        {
            float near = 0.01f * to.Distance;
            return (at.Target - to.Target).magnitude < near && Mathf.Abs(at.Distance - to.Distance) < near &&
                Quaternion.Angle(Quaternion.Euler(at.Pitch, at.Yaw, 0), Quaternion.Euler(to.Pitch, to.Yaw, 0)) < 0.5f;
        }

        /// <summary>A figure's pieces at rest, the fallen on the ground with them, counted from its middle as they lean.</summary>
        Rect RestBox(int f)
        {
            RootsData.Form form = data.forms[f];
            Vector2 lo = Vector2.one * 1e9f, hi = -lo;
            foreach (RootPart p in build.Parts)
            {
                if (p.Figure != f || p.Name == "runner" || p.Name == "glider") continue;
                Vector3 r = RootsBuild.Leaning(form, p.Pivot) - form.At;
                Vector2 half = Vector2.one * p.Half;
                lo = Vector2.Min(lo, (Vector2)r - half);
                hi = Vector2.Max(hi, (Vector2)r + half);
            }

            // room for what moves
            float more = form.size * 0.08f;
            return Rect.MinMaxRect(lo.x - more, lo.y - more, hi.x + more, hi.y + more);
        }

        /// <summary>
        /// The camera close before the figures of one question, each brought to the same size. On a wide screen they are set side by side,
        /// with name and formula right under each. On a tall one they stand one above the other over the whole height, the words beside
        /// them; four step aside in turn, so that each is still large. Their limbs come down to them from where the root divides.
        /// </summary>
        CameraPose NearPose(int q, CameraPose whole)
        {
            float scale = words.Scale;
            float wide = eye.pixelWidth / scale, high = eye.pixelHeight / scale;
            // the cells are laid out left of an open law's card, and the root divides over their middle
            float free = lookFree = FreeRight();
            // the same judge as for the whole fan: on a nearly square window both take the same shape
            bool portrait = ScreenLayout.IsPortrait;
            List<int> mine = new List<int>(4);
            for (int f = 0; f < data.forms.Length; f++)
            {
                if (data.forms[f].question == q) mine.Add(f);
            }

            mine.Sort((a, b) => data.forms[a].At.x.CompareTo(data.forms[b].At.x));
            int n = mine.Count;
            // the heading takes the top of the screen; the key and the time bar its foot
            float top = portrait ? 92 : 104, foot = portrait ? 172 : 148, side = portrait ? 8 : 20, between = 10;
            float reach = high - top - foot;
            // upright: how far every second figure steps aside (in figures), and so how near under each other they may stand
            float aside = portrait && n > 3 ? 0.55f : 0, under = Mathf.Sqrt(1 - aside * aside);
            float room, pitch = 0, column = 0, cellWide = (free - 2 * side) / n, text = 0;
            if (portrait)
            {
                // the figures at the left, at least so much for the words at their right
                const float Words = 196;
                room = Mathf.Min((free - 2 * side - between - Words) / (1 + aside), (reach - 12 * (n - 1)) / (1 + (n - 1) * under), 270);
                room = Mathf.Max(80, room);
                pitch = n > 1 ? Mathf.Min((reach - room) / (n - 1), room * under + 70) : 0;
                column = side + room * (1 + aside) + between;
                foreach (int f in mine) words.Block(f, true, free - side - column);
            }
            else
            {
                foreach (int f in mine) text = Mathf.Max(text, words.Block(f, false, cellWide - 20).y);
                room = Mathf.Max(80, Mathf.Min(cellWide - 30, reach - text - 34, 470));
            }

            // (every figure is brought to fit a square of two units; so many canvas units are one of the fan's)
            float unit = room / 2;
            float sy = RootsFrame.Stretch(portrait);
            float highest = 0;
            foreach (int f in mine)
            {
                goSize[f] = 2 / Mathf.Max(rest[f].width, rest[f].height);
                highest = Mathf.Max(highest, rest[f].height * goSize[f] * unit);
            }

            // the top of them all, and where the root divides a little over it
            float head = portrait ? high - top - Mathf.Max(0, reach - (n - 1) * pitch - room) * 0.5f
                : high - top - Mathf.Max(0, reach - (highest + 16 + text)) * 0.5f;
            float forkAt = portrait ? side + room * (1 + aside) * 0.5f : free * 0.5f;
            Vector3 fork = build.Lines[build.MainLimb[q]][build.Lines[build.MainLimb[q]].Length - 2];
            Vector3 anchor = new Vector3(fork.x + (wide * 0.5f - forkAt) / unit, fork.y * sy - 0.45f - (head - high * 0.5f) / unit, -0.4f);
            for (int i = 0; i < n; i++)
            {
                int f = mine[i];
                Vector2 cell = portrait ? new Vector2(side + room * 0.5f + i % 2 * aside * room, head - room * 0.5f - i * pitch)
                    : new Vector2(free * 0.5f + (i - (n - 1) * 0.5f) * cellWide, head - highest * 0.5f);
                Vector3 middle = anchor + (Vector3)((cell - new Vector2(wide, high) * 0.5f) / unit);
                Vector3 origin = middle - (Vector3)(rest[f].center * goSize[f]);
                Vector3 at = data.forms[f].At;
                goBy[f] = origin - new Vector3(at.x, at.y * sy, at.z);
                // (the words hang from the middle of their upper edge)
                Vector2 word = portrait ? words.Block(f, true, free - side - column) : Vector2.zero;
                Vector2 from = portrait ? new Vector2(column + word.x * 0.5f - cell.x, word.y * 0.5f) : new Vector2(0, -(highest * 0.5f + 16));
                wordsAt[f] = (Vector3)(rest[f].center * goSize[f] + from / unit);
            }

            float distance = high / (2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) * unit);
            whole.Target = RootsFrame.BigBang(RootsFrame.Warp()) + Quaternion.Euler(RootsFrame.Pitch, RootsFrame.Yaw, 0) * anchor;
            whole.Distance = distance;
            return whole;
        }

        // ------------------------------------------------------------------ room for a card

        /// <summary>How far the near look was laid out to the right, and the pose it flew to.</summary>
        float lookFree;
        CameraPose lookPose;

        /// <summary>Whether the fan was set beside the card of the tour's stop.</summary>
        bool fitted;

        /// <summary>How far to the right the fan's near look may use the screen (canvas units): up to the card of an open law, which
        /// stands at the lower right of a wide screen.</summary>
        internal float FreeRight()
        {
            float scale = words.Scale, wide = eye.pixelWidth / scale;
            LawCard card = LawCard.Current;
            if (ScreenLayout.IsPortrait || LawDesk.Shown == null || card == null || !card.Open) return wide;
            float left = card.OnScreen.xMin / scale - 8;
            return left > wide * 0.5f ? left : wide;
        }

        /// <summary>The tour's stop at "The rules" speaks from a card: at the left of a wide screen, where the fan moves into the room beside it,
        /// and at the foot of a tall one, where the fan moves up into the room above it. A little smaller where it must.</summary>
        void BesideTheTour(GraphRoot root, CameraRig rig)
        {
            if (stand != Stand.Rules || root.CurrentPreset == null || root.CurrentPreset.Id != RootsFrame.View) return;
            Director.DirectorMode tour = Director.DirectorMode.Current;
            if (!root.TourActive)
            {
                // the tour was left here: the whole stands in the middle again
                if (!fitted) return;
                fitted = false;
                from = lay;
                rig.FlyTo(root.CurrentPreset.Pose(), 0.8f);
                return;
            }

            if (fitted || look >= 0 || tour == null || tour.CurrentStepId != "rules" || !tour.TryGetCardRect(out Rect card)) return;
            fitted = true;
            CameraPose whole = root.CurrentPreset.Pose();
            float scale = words.Scale, wide = eye.pixelWidth / scale, high = eye.pixelHeight / scale;
            // canvas units for one of the fan's as the view is taken, and half the breadth of the whole fan
            float unit = high / (2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) * whole.Distance);
            if (ScreenLayout.IsPortrait) AboveTheCard(ref whole, card.yMax, high, unit);
            else
            {
                float half = 0;
                foreach (RootsData.Form form in data.forms) half = Mathf.Max(half, Mathf.Abs(form.At.x) + form.size);
                float left = card.xMax + 24, right = wide - 24, fits = Mathf.Min(unit, (right - left) / (2 * half));
                whole.Distance *= unit / fits;
                whole.Target -= Quaternion.Euler(whole.Pitch, whole.Yaw, 0) * Vector3.right * (((left + right) * 0.5f - wide * 0.5f) / fits);
            }

            from = lay;
            rig.FlyTo(whole, Mathf.Max(1.2f, rig.Flying ? rig.FlightSeconds * (1 - rig.FlightShare) : 0));
        }

        /// <summary>The whole fan, from what can follow down to the lowest of its figures, between the top of the screen and a card's upper edge.</summary>
        void AboveTheCard(ref CameraPose whole, float cardTop, float high, float unit)
        {
            float sy = RootsFrame.Stretch(true), top = 0, foot = 0;
            foreach (RootPart p in build.Parts)
            {
                if (p.Figure < 0) top = Mathf.Max(top, p.Pivot.y * sy + p.Half);
            }

            for (int f = 0; f < data.forms.Length; f++) foot = Mathf.Min(foot, data.forms[f].At.y * sy + rest[f].yMin);
            float from_ = cardTop + 16, to = high - 80, fits = Mathf.Min(unit, (to - from_) / (top - foot));
            Vector3 up = Quaternion.Euler(whole.Pitch, whole.Yaw, 0) * Vector3.up;
            // how far above the Big Bang the middle of the picture stands, before and after
            float was = Vector3.Dot(whole.Target - RootsFrame.BigBang(RootsFrame.Warp()), up);
            float now = (top + foot) * 0.5f - ((from_ + to) * 0.5f - high * 0.5f) / fits;
            whole.Distance *= unit / fits;
            whole.Target += up * (now - was);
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
            else if (kb.downArrowKey.wasPressedThisFrame && look >= 0) Look(-1, 1.3f);
            else if (kb.escapeKey.wasPressedThisFrame)
            {
                // a law's card closes first
                if (LawDesk.Shown != null) LawDesk.Show(null);
                else if (look >= 0) Look(-1, 1.3f);
                // the whole picture moved by hand: back to all of it
                else if (!rig.Flying && !Same(rig.Pose, rig.Home)) root.Focus(RootsFrame.View, 1.3f);
            }
        }

        // ------------------------------------------------------------------ the pointer

        void Unpoint()
        {
            if (over != null) LawDesk.Unpoint(book.Of(over.Law));
            over = null;
            overOther = -1;
            SetHot(-1);
        }

        /// <summary>What the pointer is over and can be clicked lights up, and its name with it.</summary>
        void SetHot(int to)
        {
            if (hot == to) return;
            bool whole = hot == Whole || to == Whole;
            hot = to;
            if (!whole) return;
            label.Color = hot == Whole ? Color.white : GraphStyle.Text;
            GraphRoot.Instance.Labels.MarkDirty();
        }

        internal const int Whole = 5;

        internal int Hot => hot;

        /// <summary>What a place on the screen is over: a plate (the nearest the eye), else the dashes of another universe.</summary>
        void Under(Camera cam, Vector2 at, out RootPart plate, out int other, out int figure)
        {
            plate = null;
            other = figure = -1;
            float best = float.MaxValue, unit = stage.localScale.x * cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            float least = 9 * LabelSystem.UiScale;
            foreach (RootPart p in build.Parts)
            {
                bool dash = p.Name.StartsWith("other", StringComparison.Ordinal);
                if (p.Plate == null && !dash) continue;
                // what the view does not draw takes no pointer: the small fan leaves out figures or the other universes
                if ((p.Figure >= 0 ? lay.Figures : lay.Above) < 0.05f) continue;
                if (look >= 0 && (p.Figure < 0 || data.forms[p.Figure].question != look)) continue;
                Vector3 s = cam.WorldToScreenPoint(World(Standing(p)));
                if (s.z <= 0) continue;
                float large = p.Figure >= 0 ? swell[p.Figure] : 1;
                float reach = Mathf.Max(p.Half * large * unit / s.z, dash ? least * 1.4f : least), away = ((Vector2)s - at).magnitude;
                if (away > reach) continue;
                // the nearest the middle of the pointer, the nearer to the eye where two are as near
                float score = away / reach + s.z * 0.02f / Mathf.Max(lay.Scale, 0.1f);
                if (score >= best) continue;
                best = score;
                plate = dash ? null : p;
                other = dash ? p.Name[p.Name.Length - 1] - '0' : -1;
            }

            for (int f = 0; f < data.forms.Length; f++)
            {
                if (lay.Figures < 0.05f || look >= 0 && data.forms[f].question != look) continue;
                Vector3 s = cam.WorldToScreenPoint(World(FigureAt(f)));
                if (s.z > 0 && ((Vector2)s - at).magnitude < FigureHalf(f) * unit / s.z) figure = f;
            }
        }

        /// <summary>A place of the screen is on our own line, the lit path from the Big Bang on: the one universe of the five that is.</summary>
        bool OnOurLine(Camera cam, Vector2 at)
        {
            float reach = 9 * LabelSystem.UiScale;
            Vector3 a = cam.WorldToScreenPoint(OurLine(0));
            for (int i = 1; i <= 24; i++)
            {
                Vector3 b = cam.WorldToScreenPoint(OurLine(i / 24f));
                Vector2 way = b - a;
                float along = Mathf.Clamp01(Vector2.Dot(at - (Vector2)a, way) / Mathf.Max(way.sqrMagnitude, 1e-4f));
                if (a.z > 0 && b.z > 0 && ((Vector2)a + way * along - at).sqrMagnitude < reach * reach &&
                    ((Vector2)cam.WorldToScreenPoint(stage.position) - at).sqrMagnitude > 16 * reach * reach) return true;
                a = b;
            }

            return false;
        }

        /// <summary>Our line in the world, from the Big Bang (0) over the stretch of time the view unrolls (1).</summary>
        internal Vector3 OurLine(float share) =>
            GraphWarp.ToWorld(DeepTime.Arc(DeepTime.AgeU - share * (DeepTime.AgeU - 12.4e9)), TimeAxisLayer.AxisY, TimeAxisLayer.RingRho);

        /// <summary>The number that stands for our own universe among the others.</summary>
        internal int Ours => data.others.Length;

        void Pointer(GraphRoot root, CameraRig rig)
        {
            bool none = stand == Stand.None || root.TourActive || lay.Alpha < 0.5f;
            if (none || !PointerInput.Available)
            {
                // a word of a list of pictures rests on its plate with no pointer at all
                RootPart rests = !none && stand == Stand.Rules ? PlateOf(pointedByWord) : null;
                if (rests == null)
                {
                    if (over != null || overOther >= 0 || hot >= 0) Unpoint();
                }
                else over = rests;

                return;
            }

            Vector2 at = PointerInput.Position;
            bool released = PointerInput.ReleasedThisFrame;
            // at a press and its release the interface is asked afresh: its own answer is from the last movement, and after a card was closed
            // by key it would still say that the card is under the pointer
            bool ui = Hud.SheetUp || ((released || PointerInput.PressedThisFrame) && !PointerInput.IsXr ? OverUiNow(at) : HudKit.PointerOverUi());
            bool small = stand != Stand.Rules;
            RootPart plate = null;
            int other = -1, figure = -1, question = -1;
            if (!ui && !rig.Flying)
            {
                question = words.QuestionAt(at);
                // (the small fan is asked where the pointer is only when something hangs on it: a click, or a move)
                if (question < 0 && (!small || released || (at - hotAt).sqrMagnitude > 4)) Under(rig.Cam, at, out plate, out other, out figure);
            }

            // a word of a list of pictures rests on its plate
            if (pointedByWord != null) plate = PlateOf(pointedByWord);

            // small in "Everything" and "Cosmos", the whole is one thing that leads into its view
            if (small)
            {
                plate = null;
                if (ui || rig.Flying) SetHot(-1);
                else if ((at - hotAt).sqrMagnitude > 4)
                {
                    hotAt = at;
                    SetHot(root.Labels.Hovered == label || root.Labels.Hovered == null && (figure >= 0 || other >= 0 || OnLimb(rig.Cam, at)) ? Whole : -1);
                }
            }
            else
            {
                if (!ui && !rig.Flying && look < 0 && plate == null && other < 0 && figure < 0 && question < 0 && OnOurLine(rig.Cam, at)) other = Ours;
                SetHot(question >= 0 ? question : figure >= 0 && look < 0 ? data.forms[figure].question : -1);
            }

            Law was = over != null ? book.Of(over.Law) : null, now = plate != null ? book.Of(plate.Law) : null;
            if (was != now)
            {
                if (was != null) LawDesk.Unpoint(was);
                if (now != null) LawDesk.Point(now);
            }

            over = plate;
            overOther = small ? -1 : other;

            if (PointerInput.PressedThisFrame)
            {
                pressAt = at;
                pressValid = !ui;
            }

            if (!released || !pressValid) return;
            pressValid = false;
            if (rig.DraggedGround || (at - pressAt).sqrMagnitude > 36 * LabelSystem.UiScale * LabelSystem.UiScale) return;
            if (small)
            {
                // (the word "The rules" has its own click)
                if (root.Labels.Hovered == null && (figure >= 0 || other >= 0 || OnLimb(rig.Cam, at))) OpenView();
                return;
            }

            if (question >= 0) Look(question, 1.3f);
            else if (over != null) LawDesk.Show(now);
            else if (overOther >= 0) LawDesk.Show(book.Of(overOther == Ours ? "friedmann" : "universe-models"));
            else if (figure >= 0 && look != data.forms[figure].question) Look(data.forms[figure].question, 1.3f);
            else if (LawDesk.Shown != null) LawDesk.Show(null);
        }

        Vector2 hotAt;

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

        /// <summary>A place of the screen is on one of the limbs.</summary>
        bool OnLimb(Camera cam, Vector2 at)
        {
            float reach = 10 * LabelSystem.UiScale;
            for (int l = 0; l < build.Lines.Length; l++)
            {
                Vector3 a = cam.WorldToScreenPoint(World(LimbPoint(l, 0)));
                for (int i = 1; i < build.Lines[l].Length; i++)
                {
                    Vector3 b = cam.WorldToScreenPoint(World(LimbPoint(l, i)));
                    Vector2 way = b - a;
                    float along = Mathf.Clamp01(Vector2.Dot(at - (Vector2)a, way) / Mathf.Max(way.sqrMagnitude, 1e-4f));
                    // (where a limb has all but faded out it takes no pointer)
                    if (Drawn(l, i) && a.z > 0 && b.z > 0 && ((Vector2)a + way * along - at).sqrMagnitude < reach * reach) return true;
                    a = b;
                }
            }

            return false;
        }

        /// <summary>Whether a limb can still be seen there: it fades downward and, where only its upper part may show, sideways too
        /// (LwShown in LwRoot.hlsl).</summary>
        bool Drawn(int l, int i)
        {
            Vector3 c = build.Lines[l][i];
            return Mathf.InverseLerp(lay.FadeFrom, lay.FadeTo, new Vector2(c.x * lay.Side, Mathf.Max(-c.y, 0)).magnitude) < 0.75f;
        }

        static RootsLayer current;

        /// <summary>How far to the right a name must move (pixels) so that the wood of the small fan, in "Everything" and "Cosmos",
        /// stays so far to its left; 0 where it does already.</summary>
        public static float ClearOfWood(Camera cam, Rect name, float gap)
        {
            RootsLayer r = current;
            // (during the tour the small fan is not drawn: there is no wood to keep off)
            if (r == null || !r.built || r.aim.Alpha <= 0 || r.stand != Stand.Cosmos && r.stand != Stand.Everything || GraphRoot.Instance.TourActive) return 0;
            float unit = r.stage.localScale.x * cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad)), need = 0;
            for (int l = 0; l < r.build.Lines.Length; l++)
            {
                int n = r.build.Lines[l].Length;
                Vector3 a = cam.WorldToScreenPoint(r.World(r.LimbPoint(l, 0)));
                for (int i = 1; i < n; i++)
                {
                    Vector3 b = cam.WorldToScreenPoint(r.World(r.LimbPoint(l, i)));
                    if (r.Drawn(l, i) && a.z > 0 && b.z > 0)
                    {
                        float from = r.LimbThick(l, (i - 1f) / (n - 1)) * unit / a.z, to = r.LimbThick(l, i / (n - 1f)) * unit / b.z;
                        for (int k = 0; k <= 4; k++)
                        {
                            Vector2 s = Vector2.Lerp(a, b, k / 4f);
                            float half = Mathf.Lerp(from, to, k / 4f);
                            if (s.y + half > name.yMin && s.y - half < name.yMax && s.x - half < name.xMax + need) need = Mathf.Max(need, s.x + half + gap - name.xMin);
                        }
                    }

                    a = b;
                }
            }

            return need;
        }

        internal RootPart Over => over;

        internal int OverOther => overOther;

        /// <summary>Where the pointer's card stands by: the pointer, or for a word of a list the plate itself.</summary>
        internal Vector2 CardAt(Camera cam) => pointedByWord != null && over != null ? (Vector2)cam.WorldToScreenPoint(World(Standing(over))) : PointerInput.Position;

        RootPart PlateOf(Law law)
        {
            if (law == null) return null;
            // (close to a question only its own figures are in the picture: a law with no piece there has none to light)
            foreach (RootPart p in build.Parts)
            {
                if (p.Law == law.id && (look < 0 || p.Figure >= 0 && data.forms[p.Figure].question == look)) return p;
            }

            return null;
        }
    }
}
