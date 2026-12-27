using System;
using System.Collections.Generic;
using TMPro;
using Unity.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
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
                return a;
            }
        }

        const int Rows = 4, LimbMost = 32;

        static readonly int PartsId = Shader.PropertyToID("_LwParts"), LayId = Shader.PropertyToID("_LwLay"), FadeId = Shader.PropertyToID("_LwFade"),
            DropId = Shader.PropertyToID("_LwDrop"), LimbId = Shader.PropertyToID("_LwLimb"), GlintId = Shader.PropertyToID("_LwGlint"), WideId = Shader.PropertyToID("_LwWide");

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

        /// <summary>How fully each figure is lit: in a near look the others step back.</summary>
        float[] near;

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

            near = new float[data.forms.Length];
            for (int i = 0; i < near.Length; i++) near[i] = 1;

            words = new RootsWords(transform, data, book);
            label = new LabelSpec
            {
                Text = "The rules", Priority = 45, SizePx = 16, Color = GraphStyle.Text, Fixed = true, Align = TextAlignmentOptions.Center,
                Glance = 9, Hidden = true, OnClick = OpenView
            };
            ctx.Labels.Add(label);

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
            look = -1;
            Aim(preset);
        }

        void Aim(ViewPreset preset)
        {
            Stand to = preset.Id == "overview" ? Stand.Everything : preset.Id == "cosmos" ? Stand.Cosmos : preset.Id == RootsFrame.View ? Stand.Rules : Stand.None;
            bool portrait = ScreenLayout.IsPortrait;
            Lay next = lay;
            switch (to)
            {
                case Stand.Everything:
                    next = new Lay { Alpha = 1, Scale = portrait ? 0.42f : 0.66f, Lean = portrait ? -1.5f : -10.6f, Drop = portrait ? 3.7f : 1.6f, Sx = portrait ? 0.62f : 0.8f, Sy = portrait ? 1.1f : 1.6f, Light = 0.66f, Wide = 1.3f, FadeFrom = 40, FadeTo = 50, Figures = 1, Back = 1.3f };
                    break;
                case Stand.Cosmos:
                    next = new Lay { Alpha = 1, Scale = 0.6f, Lean = portrait ? -1.5f : -4.6f, Drop = portrait ? 0.6f : 2.0f, Sx = 0.42f, Sy = 1.35f, Light = 0.62f, Wide = 1.1f, FadeFrom = 1.1f, FadeTo = 3.0f, Side = 0.5f, Back = 1.3f };
                    break;
                case Stand.Rules:
                    next = new Lay { Alpha = 1, Scale = 1, Lean = 0, Sx = 1, Sy = RootsFrame.Stretch(portrait), Light = 1, Wide = 1, FadeFrom = 40, FadeTo = 50, Figures = 1, Above = 1, Back = 1 };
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
            GraphRoot root = GraphRoot.Instance;
            // while a tour or the opening runs, nothing of this shows by itself
            bool away = root.TourActive || GraphReveal.On || GraphScene.Current != GraphScene.Why;
            float dt = GraphTime.Delta, k = 1 - Mathf.Exp(-4.2f * dt);
            Lay want = aim;
            if (away) want.Alpha = 0;
            lay = Lay.Move(lay, want, k);
            lay.Alpha = Mathf.MoveTowards(lay.Alpha, want.Alpha, dt * 0.8f);
            facing = Quaternion.Slerp(facing, facingAim, k);
            full = Mathf.MoveTowards(full, stand == Stand.Rules && !away && !(rig.Flying && rig.FlightShare < 0.55f && look < 0) ? 1 : 0, dt * 2.5f);

            bool visible = lay.Alpha > 0.004f;
            if (figuresR.enabled != visible) figuresR.enabled = limbsR.enabled = visible;
            // closed, with no law shown: nothing works
            if (!visible && stand == Stand.None && LawDesk.Shown == null && words.Still && wordIn == 0)
            {
                if (!lightR.enabled && over == null && !silencing && !turned) return;
            }

            if (wordIn > 0 && --wordIn == 0) Look(wordLook, 0);
            Silence(ctx, stand == Stand.Rules && !away);
            Place(ctx, rig.Cam);
            Keys(root, rig);

            if (visible)
            {
                for (int f = 0; f < near.Length; f++)
                    near[f] = Mathf.MoveTowards(near[f], look < 0 || data.forms[f].question == look ? 1 : 0.16f, dt * 2);
                Move((float)(FlowClock.Seconds % 100000));
                Pointer(root, rig);
                WriteParts();
            }
            else if (over != null || overOther >= 0) Unpoint();

            TickLight(rig, away);
            words.Tick(this, rig, dt);
            if (stand == Stand.Rules && !away && !Xr.XrSession.Active) rig.Turns = new Vector2(-4, 40);
            else if (turned) rig.Turns = null;
            turned = stand == Stand.Rules && !away && !Xr.XrSession.Active;
        }

        bool turned;

        static readonly Func<LabelSpec, bool> All = _ => true;

        /// <summary>In "The rules" the view has its own few names: none of the clock's stands there.</summary>
        void Silence(GraphContext ctx, bool on)
        {
            if (on)
            {
                if (LabelSystem.Silenced != All) ctx.Labels.MarkDirty();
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
            Vector3 eye = cam.transform.position;
            float back = Mathf.Max(1, lay.Back);
            stage.SetPositionAndRotation(eye + (RootsFrame.BigBang(GraphWarp.Current) - eye) * back, facing);
            stage.localScale = Vector3.one * (lay.Scale * back);
            Shader.SetGlobalVector(LayId, new Vector4(lay.Sx, lay.Sy, lay.Lean, lay.Side));
            Shader.SetGlobalVector(FadeId, new Vector4(lay.Alpha, lay.FadeFrom, lay.FadeTo, lay.Light));
            Shader.SetGlobalFloat(DropId, lay.Drop);
            Shader.SetGlobalFloat(WideId, lay.Wide);

            bool named = (stand == Stand.Everything || stand == Stand.Cosmos) && lay.Alpha > 0.5f;
            if (label.Hidden == named)
            {
                label.Hidden = !named;
                ctx.Labels.MarkDirty();
            }

            if (!named) return;
            // under the fan; on a tall screen, where a button stands there, beside it
            Vector3 under = stand == Stand.Cosmos ? new Vector3(lay.Lean * 0.8f, -(3.4f * lay.Sy + lay.Drop), 0)
                : ScreenLayout.IsPortrait ? new Vector3(lay.Lean - 6.3f * lay.Sx - 1.9f, -4.0f * lay.Sy - lay.Drop, 0)
                : new Vector3(lay.Lean, -6.45f * lay.Sy - lay.Drop, 0);
            Vector3 at = stage.TransformPoint(under);
            if ((at - labelAt).sqrMagnitude < 1e-6f) return;
            labelAt = label.Data = at;
            ctx.Labels.MarkDirty();
        }

        /// <summary>A place of the fan in the world, where it stands under the shape of the screen (the shader's LwPlace).</summary>
        internal Vector3 Placed(Vector3 c)
        {
            float s = Mathf.Clamp01(-c.y / 1.3f);
            float d = Mathf.Clamp01(-c.y / 1.1f);
            return new Vector3(c.x * lay.Sx + lay.Lean * s * s * (3 - 2 * s), c.y * lay.Sy - lay.Drop * d * d * (3 - 2 * d), c.z);
        }

        internal Vector3 World(Vector3 placed) => stage.TransformPoint(placed);

        /// <summary>The middle of a figure in the fan's own units, and half its size.</summary>
        internal Vector3 FigureAt(int f) => Placed(data.forms[f].At);

        internal float FigureHalf(int f) => data.forms[f].size;

        internal int LimbCount => build.Lines.Length;

        /// <summary>Whose root a limb is.</summary>
        internal int QuestionOf(int l)
        {
            for (int q = 0; q < build.MainLimb.Length; q++)
            {
                if (build.MainLimb[q] == l) return q;
            }

            for (int f = 0; f < build.SideLimb.Length; f++)
            {
                if (build.SideLimb[f] == l) return data.forms[f].question;
            }

            return -1;
        }

        internal Vector3[] Limb(int l) => build.Lines[l];

        /// <summary>Half a limb's breadth this far out, in the fan's units.</summary>
        internal float LimbThick(int l, float share) => Mathf.Lerp(build.Thick[l][0], build.Thick[l][1], share) * lay.Wide;

        readonly List<Vector3>[] limbLines = new List<Vector3>[8];

        /// <summary>A question's main limb, from the Big Bang out.</summary>
        internal List<Vector3> LimbLine(int q)
        {
            if (q >= build.MainLimb.Length) return null;
            return limbLines[q] ??= new List<Vector3>(build.Lines[build.MainLimb[q]]);
        }

        /// <summary>The place on the screen (pixels) that a figure's pieces take up, its fallen laws on the ground beneath with them or not.</summary>
        internal Rect FigureBox(Camera cam, int f, bool fallen = false)
        {
            float unit = stage.localScale.x * cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad));
            Vector2 lo = Vector2.one * 1e9f, hi = -lo;
            foreach (RootPart p in build.Parts)
            {
                // a fallen law lies on the ground under its figure: not part of its outline
                if (p.Figure != f || !fallen && p.Plate != null && p.Plate.grade == "fell" || p.Name == "runner" || p.Name == "glider") continue;
                Vector3 s = cam.WorldToScreenPoint(World(Standing(p)));
                if (s.z <= 0) continue;
                Vector2 r = Vector2.one * p.Half * unit / s.z;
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

            look = question;
            root.Rig.FlyTo(question < 0 ? root.CurrentPreset.Pose() : NearPose(question, root.CurrentPreset.Pose()), seconds);
        }

        /// <summary>The camera close before the figures of one question, with room under each for its name and formula.</summary>
        CameraPose NearPose(int q, CameraPose whole)
        {
            bool portrait = ScreenLayout.IsPortrait;
            float sy = RootsFrame.Stretch(portrait);
            Vector2 lo = Vector2.one * 1e9f, hi = -lo;
            foreach (RootsData.Form f in data.forms)
            {
                if (f.question != q) continue;
                Vector2 c = new Vector2(f.At.x, f.At.y * sy);
                lo = Vector2.Min(lo, c - new Vector2(f.size * 1.18f, f.size * 1.15f + (portrait ? 1.0f : 0.72f)));
                hi = Vector2.Max(hi, c + new Vector2(f.size * 1.18f, f.size * 1.15f));
            }

            // the heading takes the top of the screen, the time bar its foot
            float tan = Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad), aspect = Mathf.Clamp(ScreenLayout.Aspect, 0.4f, 2.4f);
            float top = portrait ? 0.20f : 0.17f, foot = portrait ? 0.17f : 0.11f, sides = 0.03f;
            float high = (hi.y - lo.y) / (1 - top - foot), wide = (hi.x - lo.x) / (1 - 2 * sides);
            float distance = Mathf.Max(high / (2 * tan), wide / (2 * tan * aspect));
            distance = Mathf.Max(distance, portrait ? 7 : 4.2f);
            float screen = 2 * tan * distance;
            Vector2 middle = (lo + hi) * 0.5f;
            middle.y += (top - foot) * 0.5f * screen;
            whole.Target = RootsFrame.BigBang(RootsFrame.Warp()) + Quaternion.Euler(RootsFrame.Pitch, RootsFrame.Yaw, 0) * new Vector3(middle.x, middle.y, 0);
            whole.Distance = distance;
            return whole;
        }

        void Keys(GraphRoot root, CameraRig rig)
        {
            if (stand != Stand.Rules || root.TourActive || HudKit.TypingInField()) return;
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
            }
        }

        // ------------------------------------------------------------------ the pointer

        void Unpoint()
        {
            if (over != null) LawDesk.Unpoint(book.Of(over.Law));
            over = null;
            overOther = -1;
        }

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
                Vector3 s = cam.WorldToScreenPoint(World(Standing(p)));
                if (s.z <= 0) continue;
                float reach = Mathf.Max(p.Half * unit / s.z, dash ? least * 1.4f : least), away = ((Vector2)s - at).magnitude;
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
                Vector3 s = cam.WorldToScreenPoint(World(FigureAt(f)));
                if (s.z > 0 && ((Vector2)s - at).magnitude < FigureHalf(f) * unit / s.z) figure = f;
            }
        }

        void Pointer(GraphRoot root, CameraRig rig)
        {
            bool none = stand == Stand.None || root.TourActive || lay.Alpha < 0.5f;
            if (none || !PointerInput.Available)
            {
                // a word of a list of pictures rests on its plate with no pointer at all
                RootPart rests = !none && stand == Stand.Rules ? PlateOf(pointedByWord) : null;
                if (rests == null)
                {
                    if (over != null || overOther >= 0) Unpoint();
                }
                else over = rests;

                return;
            }

            Vector2 at = PointerInput.Position;
            bool ui = HudKit.PointerOverUi();
            RootPart plate = null;
            int other = -1, figure = -1, question = -1;
            if (!ui && !rig.Flying)
            {
                question = words.QuestionAt(at);
                if (question < 0) Under(rig.Cam, at, out plate, out other, out figure);
            }

            // a word of a list of pictures rests on its plate
            if (pointedByWord != null) plate = PlateOf(pointedByWord);

            // small in "Everything" and "Cosmos", the whole is one thing that leads into its view
            bool small = stand != Stand.Rules;
            if (small) plate = null;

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

            if (!PointerInput.ReleasedThisFrame || !pressValid) return;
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
            else if (overOther >= 0) LawDesk.Show(book.Of("universe-models"));
            else if (figure >= 0 && look != data.forms[figure].question) Look(data.forms[figure].question, 1.3f);
            else if (LawDesk.Shown != null) LawDesk.Show(null);
        }

        /// <summary>A place of the screen is on one of the limbs.</summary>
        bool OnLimb(Camera cam, Vector2 at)
        {
            float reach = 10 * LabelSystem.UiScale;
            foreach (Vector3[] line in build.Lines)
            {
                Vector3 a = cam.WorldToScreenPoint(World(Placed(line[0])));
                for (int i = 1; i < line.Length; i++)
                {
                    Vector3 b = cam.WorldToScreenPoint(World(Placed(line[i])));
                    Vector2 way = b - a;
                    float along = Mathf.Clamp01(Vector2.Dot(at - (Vector2)a, way) / Mathf.Max(way.sqrMagnitude, 1e-4f));
                    if (a.z > 0 && b.z > 0 && ((Vector2)a + way * along - at).sqrMagnitude < reach * reach) return true;
                    a = b;
                }
            }

            return false;
        }

        internal RootPart Over => over;

        internal int OverOther => overOther;

        /// <summary>Where the pointer's card stands by: the pointer, or for a word of a list the plate itself.</summary>
        internal Vector2 CardAt(Camera cam) => pointedByWord != null && over != null ? (Vector2)cam.WorldToScreenPoint(World(Standing(over))) : PointerInput.Position;

        RootPart PlateOf(Law law)
        {
            if (law == null) return null;
            foreach (RootPart p in build.Parts)
            {
                if (p.Law == law.id && (look < 0 || data.forms[p.Figure].question == look)) return p;
            }

            foreach (RootPart p in build.Parts)
            {
                if (p.Law == law.id) return p;
            }

            return null;
        }
    }
}
