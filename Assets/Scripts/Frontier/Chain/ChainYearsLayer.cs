using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// Step back, and the years stand beside each other (<see cref="Scene.Years"/>): every year's Tree in one straight row on one ground
    /// line, 1900 at the left, today at the right and nothing beyond it, as far apart as the years are. The Tree one was looking at draws
    /// together and goes to its place, and the others come in; a click on one turns to its year, and it grows back into the Tree. A plate
    /// is the same share of its year's work in every one of them, and under each year stands how much of that work is drawn. A wheel out
    /// beyond the whole Tree leads here, and the word "All years" at the year bar; a wheel in, Escape or a click in the dark lead back.
    /// Built when first asked for (<see cref="ChainYearsForm"/>, Why/ChYears).
    /// </summary>
    public sealed class ChainYearsLayer : GraphLayer
    {
        public override int Order => 74;

        /// <summary>Seconds from the Tree to the row and back.</summary>
        const float Turns = 1.5f;

        /// <summary>Until here of the way the Tree alone is still drawn, and the row's one dissolves over it.</summary>
        const float LiveGone = 0.22f;

        /// <summary>So much farther than the first view the wheel has to go; and so many notches farther from the row it goes to the clock.</summary>
        const float Beyond = 1.3f;

        const int FarNotches = 3, LitNodes = 192;

        /// <summary>Under the pointer in the row: nameless, only so that the pointer shows that a click leads somewhere.</summary>
        static readonly Pick There = new Pick { Kind = "year", Name = "" };

        static readonly int TreeId = Shader.PropertyToID("_YrTree"), RowId = Shader.PropertyToID("_YrRow"), GroundId = Shader.PropertyToID("_YrGround"),
            LitId = Shader.PropertyToID("_YrLit"), PointingId = Shader.PropertyToID("_YrPointing"), SrcId = Shader.PropertyToID("_YrSrc"),
            DstId = Shader.PropertyToID("_YrDst"), WriteId = Shader.PropertyToID("_YrWrite"), FloorId = Shader.PropertyToID("_YrFloor");

        static ChainYearsLayer now;

        /// <summary>The row stands, or is on its way there.</summary>
        public static bool Open => ChainScene.Now == Scene.Years;

        /// <summary>There is a row to step back to from here: the word at the year bar shows.</summary>
        public static bool Offered => now != null && now.net != null && FrontierMode.Now == Mode.Why && !FrontierWalk.Running && !FrontierState.Placing;

        /// <summary>The word at the year bar: there, and back.</summary>
        public static void Toggle()
        {
            if (Open) ChainScene.End(Scene.Years);
            else now?.Show();
        }

        ChainNet net;
        LabelSystem labels;

        Task<ChainYearsForm> cutting;
        ChainYearsForm form;
        bool cutUpright;

        Transform stage;
        readonly List<Mesh> meshes = new List<Mesh>();
        Material solid, faint;
        MeshRenderer plates, strands;

        LabelSpec[] years, tops;
        LabelSpec card;
        readonly List<LabelSpec> specs = new List<LabelSpec>();

        /// <summary>How far the row stands, 0: the Tree alone.</summary>
        float u;

        /// <summary>The year whose tree is, or will be, the Tree alone.</summary>
        int home;

        // the layout for the screen: the size of the row, the middle of each tree across, the height of its ground, by how much heights are
        // drawn out, and how far a hand has pulled it
        float size, ground, stretch, pan, aspect = -1;
        float[] across;
        CameraPose first;
        Vector2 unit, origin;

        readonly Vector4[] trees = new Vector4[8];
        readonly float[] lit = new float[LitNodes];

        // the pointer
        int overTree = -1, overNode = -1, cardOf = int.MinValue;
        Vector2 pressed, pulled;
        bool down, dragged;
        float scrolled, outs;
        bool toClock;

        public override void Prepare(GraphContext ctx) => net = ctx.Shared<ChainNet>(ChainNet.SharedKey);

        public override string[] Needs => new[] { ChainNet.SharedKey };

        public override void Upload(GraphContext ctx)
        {
            now = null;
            if (net == null || !(ChainForm.Now is ChainTree) || net.Moments.Count < 2 || net.Moments.Count > 7) return;
            now = this;
            labels = ctx.Labels;
            ChainScene.Changed += Scened;
            FrontierState.PickedChanged += Picked;
            FrontierState.LensChanged += Looked;

            stage = new GameObject("Chain years").transform;
            stage.SetParent(ChainRoot.Transform.parent, false);
            transform.SetParent(stage, false);
            Words();

            ChainWords.Before.Insert(0, Says);
            if (FrontierMode.Words[(int)Mode.Why] is ModeWords words)
            {
                Func<string> light = words.Light;
                words.Light = () => Open ? "Faint strands join the same thing in two years" : light?.Invoke();
            }

            FrontierShots.Setting("years", v =>
            {
                if (v == "0") ChainScene.End(Scene.Years);
                else Show();
            });
        }

        /// <summary>The one line of the heading: what is compared.</summary>
        string Says() => !Open ? null
            : ChainRoot.Upright ? "A plate is one share of its year\u2019s work.\nUnited States to 2015. Today: the world."
            : "A plate is the same share of its year\u2019s work in every Tree.\n1900 to 2015: America. Today: the world.";

        // ---- in and out

        bool Can() => net != null && ChainRoot.Ready && FrontierRoot.Here && FrontierMode.Now == Mode.Why && !GraphRoot.Instance.TourActive && !FrontierWalk.Running
                      && !FrontierState.Placing && ChainState.Shock == null && ChainRoot.Back <= 0;

        void Show()
        {
            if (!Can() || Open) return;
            if (FrontierState.Picked != null) FrontierState.Picked = null;
            if (FrontierState.Lens != Lens.People) FrontierState.Lens = Lens.People;
            ChainScene.Begin(Scene.Years);
            outs = 0;
            // laid out anew: upright the row opens where the year stands that one comes from
            aspect = -1;
            pan = float.NaN;
            Cut();
        }

        void Scened(Scene was, Scene is_)
        {
            if (was != Scene.Years) return;
            down = dragged = false;
            // whoever stepped back comes forward again, unless something else takes them along
            if (FrontierMode.Now == Mode.Why && ChainState.Main == null && ChainState.Land < 0 && FrontierRoot.Here) GraphRoot.Instance.Rig.FlyTo(ChainRoot.Opening(), 1.2f);
        }

        void Picked(Pick p)
        {
            if (p != null) ChainScene.End(Scene.Years);
        }

        void Looked(Lens lens)
        {
            if (lens != Lens.People) ChainScene.End(Scene.Years);
        }

        /// <summary>The trees of all years are grown on a worker, the first time they are asked for and again for a turned screen.</summary>
        void Cut()
        {
            if (cutting != null || form != null && cutUpright == ChainRoot.Upright) return;
            bool upright = cutUpright = ChainRoot.Upright;
            Drop();
            cutting = Task.Run(() =>
            {
                ChainTreeLaw[] alone = new ChainTreeLaw[net.Moments.Count], row = new ChainTreeLaw[alone.Length];
                for (int m = alone.Length - 1; m >= 0; m--)
                {
                    alone[m] = ChainTree.In(m, upright);
                    row[m] = ChainTree.In(m, true);
                }

                return new ChainYearsForm(net, alone, row);
            });
        }

        // ---- the meshes

        void Build()
        {
            form = cutting.Result;
            cutting = null;
            Shader shader = Shader.Find("Why/ChYears");
            solid = new Material(shader) { name = "Chain years" };
            faint = new Material(shader) { name = "Chain years strands", renderQueue = (int)RenderQueue.Transparent - 40 };
            faint.SetFloat(SrcId, (float)BlendMode.One);
            faint.SetFloat(DstId, (float)BlendMode.One);
            faint.SetFloat(WriteId, 0);

            // the ground: green on red, one line under all of them
            for (int k = 0; k < 2; k++)
            {
                for (int c = 0; c < 6; c++)
                {
                    Vector2 at = new Vector2(c == 1 || c == 4 || c == 5 ? 1 : 0, c == 2 || c == 3 || c == 5 ? 1 : 0);
                    form.At.Add(new Vector3(at.x, k == 0 ? at.y - 1 : at.y, 0));
                    form.To.Add(Vector3.zero);
                    form.Of.Add(new Vector4(7, 0, k == 0 ? 0 : 1, 0));
                    form.More.Add(new Vector4(0, 0, 0, ChainYearsForm.Ground));
                }
            }

            while (form.Off.Count < form.At.Count) form.Off.Add(Vector3.zero);
            solid.SetFloat(FloorId, form.Floor);
            faint.SetFloat(FloorId, form.Floor);
            plates = Meshed("Years", form.At, form.To, form.Of, form.More, form.Off, solid);
            strands = Meshed("Strands", form.StrandAt, form.StrandTo, form.StrandOf, form.StrandMore, null, faint);
            aspect = -1;
            pan = float.NaN;
        }

        MeshRenderer Meshed(string name, List<Vector3> at, List<Vector3> to, List<Vector4> of, List<Vector4> more, List<Vector3> off, Material material)
        {
            Mesh mesh = new Mesh { name = "Chain " + name.ToLowerInvariant(), indexFormat = IndexFormat.UInt32 };
            mesh.SetVertices(at);
            mesh.SetUVs(0, to);
            mesh.SetUVs(1, of);
            mesh.SetUVs(2, more);
            if (off != null) mesh.SetUVs(3, off);
            int[] index = new int[at.Count];
            for (int i = 0; i < index.Length; i++) index[i] = i;
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = new Bounds(new Vector3(0, 5, 0), 200 * Vector3.one);
            mesh.UploadMeshData(true);
            meshes.Add(mesh);
            MeshRenderer r = AddMesh(name, mesh, material);
            r.enabled = false;
            return r;
        }

        /// <summary>What was cut for another shape of the screen goes.</summary>
        void Drop()
        {
            foreach (Mesh m in meshes) Destroy(m);
            meshes.Clear();
            if (plates) Destroy(plates.gameObject);
            if (strands) Destroy(strands.gameObject);
            if (solid) Destroy(solid);
            if (faint) Destroy(faint);
            plates = strands = null;
            form = null;
        }

        // ---- where everything stands

        /// <summary>
        /// The row fills the first view of the Tree: as far apart as the years are, so much that no tree touches its neighbour. Upright three
        /// trees have room, and a finger moves the row.
        /// </summary>
        void Lay()
        {
            aspect = ScreenLayout.Aspect;
            first = ChainRoot.Opening();
            Vector2 none = ChainRoot.OnScreen(Vector3.zero, first);
            origin = none;
            unit = new Vector2(ChainRoot.OnScreen(Vector3.right, first).x - none.x, ChainRoot.OnScreen(Vector3.up, first).y - none.y);

            int n = form.Trees.Length;
            float apart = 0, up = 0, down = 0;
            for (int m = 0; m < n; m++)
            {
                ChainYearsForm.Tree tree = form.Trees[m];
                up = Mathf.Max(up, tree.Top - form.Floor);
                down = Mathf.Max(down, form.Floor - tree.Low);
                if (m > 0) apart = Mathf.Max(apart, (form.Trees[m - 1].Half + tree.Half + 0.25f) / (net.Moments[m].year - net.Moments[m - 1].year));
            }

            float Year(int m) => apart * (net.Moments[m].year - 0.5f * (net.Moments[0].year + net.Moments[n - 1].year));
            float half = 0.5f * (form.Trees[0].Half + form.Trees[n - 1].Half), wide = Year(n - 1) - Year(0) + 2 * half;
            bool upright = ChainRoot.Upright;
            // heights of the screen from its middle: between the words under the trees and those over them
            float from = upright ? -0.19f : -0.29f, to = upright ? 0.24f : 0.28f;
            if (upright)
            {
                float span = 0;
                for (int m = 0; m + 2 < n; m++) span = Mathf.Max(span, Year(m + 2) - Year(m));
                wide = span + 2 * half;
            }

            size = 0.93f * aspect / (wide * unit.x);
            // the heights take what the screen leaves: drawn out, but no tree beyond a few times its height
            float room = (to - from) / unit.y;
            stretch = Mathf.Clamp((room / size - down) / up, 1, upright ? 4.2f : 3.2f);
            size = Mathf.Min(size, room / (down + stretch * up));
            across ??= new float[n];
            for (int m = 0; m < n; m++) across[m] = -origin.x / unit.x + size * Year(m);
            float left = room - size * (down + stretch * up);
            ground = (from - origin.y) / unit.y + size * down + 0.5f * Mathf.Max(0, left);
            row = new Vector4(size, ground, 0, stretch);
            solid.SetVector(GroundId, new Vector4(across[0] - size * form.Trees[0].Half - 0.2f, across[n - 1] + size * form.Trees[n - 1].Half + 0.2f, ground, 0.003f * Mathf.Max(1, first.Distance)));

            if (float.IsNaN(pan) || !upright) pan = upright ? Pan(-size * Year(home)) : 0;
            else pan = Pan(pan);
            Place();
        }

        /// <summary>Where a height of a law stands in the row.</summary>
        float High(float y) => ground + size * (y - form.Floor) * (y > form.Floor ? stretch : 1);

        Vector4 row;

        /// <summary>Upright the row may be pulled until the first tree, or the last, stands whole at the screen's edge.</summary>
        float Pan(float want)
        {
            if (!ChainRoot.Upright) return 0;
            int n = form.Trees.Length;
            float middle = -origin.x / unit.x, edge = 0.45f * aspect / unit.x;
            return Mathf.Clamp(want, middle + edge - (across[n - 1] + size * form.Trees[n - 1].Half), middle - edge - (across[0] - size * form.Trees[0].Half));
        }

        // ---- the words

        void Words()
        {
            int n = net.Moments.Count;
            years = new LabelSpec[n];
            tops = new LabelSpec[n];
            for (int i = 0; i < n; i++)
            {
                years[i] = Word(17, 300 - i, GraphStyle.Text);
                tops[i] = Word(16, 280 - i, Color.white);
                tops[i].Fallbacks = new[] { new Vector2(0, 40), new Vector2(0, 62) };
                int m = i;
                years[i].OnClick = tops[i].OnClick = () => Go(m);
            }

            card = Word(15, 900, Color.white);
            card.Plate = new Color(0.02f, 0.02f, 0.03f, 0.92f);
            card.Align = TextAlignmentOptions.Left;
            labels.Replace(this, specs);
        }

        LabelSpec Word(float px, float priority, Color color)
        {
            LabelSpec l = new LabelSpec
            {
                // the system drops a label with no text at all: these wait for theirs
                Text = " ", Fixed = true, Hidden = true, OnTop = true, Undimmed = true, Candidates = false, SizePx = px, Priority = priority, Color = color,
                Align = TextAlignmentOptions.Center
            };
            specs.Add(l);
            return l;
        }

        /// <summary>A year under each tree, with how much of its work is drawn, and over each the name of what stood at its top.</summary>
        void Say()
        {
            int n = form.Trees.Length;
            for (int m = 0; m < n; m++)
            {
                ChainYearsForm.Tree tree = form.Trees[m];
                // upright the years stand close: the words go under one another
                string drawn = $"\u2248 {tree.Drawn.ToString("0", CultureInfo.InvariantCulture)} of 100{(ChainRoot.Upright ? "\n" : " ")}drawn";
                labels.SetText(years[m], (m == n - 1 ? "Today" : Year(m)) + "\n<size=78%><color=#8B93A6>" + drawn + "</color></size>");
                labels.SetText(tops[m], ChainWords.TopOf(net.Moments[m]));
            }

            worded = form;
        }

        ChainYearsForm worded;

        string Year(int m) => net.Moments[m].year.ToString(CultureInfo.InvariantCulture);

        void Stand(LabelSpec l, Vector3 chain, Vector2 offset, bool shown)
        {
            Vector3 world = ChainRoot.ToWorld(chain);
            if (l.Hidden == !shown && (l.Data - world).sqrMagnitude < 1e-7f && l.PixelOffset == offset) return;
            l.Data = world;
            l.PixelOffset = offset;
            l.Hidden = !shown;
            labels.MarkDirty();
        }

        /// <summary>Money as few words: "$9", "$4.60", "40 cents".</summary>
        static string Of(double each) =>
            each >= 0.995 ? "$" + each.ToString(each >= 9.95 || Math.Abs(each - Math.Round(each)) < 0.05 ? "0" : "0.00", CultureInfo.InvariantCulture)
            : each >= 0.01 ? Math.Round(100 * each).ToString("0", CultureInfo.InvariantCulture) + (Math.Round(100 * each) == 1 ? " cent" : " cents")
            : "under a cent";

        /// <summary>What the card at the pointer says: of a thing what it was in the year under the pointer, of a tree its year.</summary>
        string Told(int m, int node)
        {
            bool today = m == net.Moments.Count - 1;
            string year = today ? "Today" : Year(m), go = "<color=#8B93A6>Click to go to " + (today ? "today" : year) + "</color>";
            ChainNet.Node a = node < 0 ? null : net.Moments[m].Facts[node];
            if (a == null) return year + "\n" + go;
            double stays = a.stays >= 0 ? a.stays : 0.4 * a.usd, each = 100 * Math.Max(0, stays) / net.Moments[m].gdp;
            string lines = $"{ChainWords.Title(a)}, {(today ? "today" : year)}";
            if (a.usd > 0)
            {
                string about = a.stays >= 0 ? "" : "\u2248 ";
                lines += today ? $"\nOf each $100 made in a year, {about}{Of(each)} stays here" : $"\nOf each $100 made then, {about}{Of(each)} stayed here";
            }

            return lines + "\n" + go;
        }

        // ---- the pointer

        /// <summary>Which tree, and which thing in it, lies under a place of the screen (heights from the middle).</summary>
        (int tree, int node) Under(Vector2 at)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int m = 0; m < form.Trees.Length; m++)
            {
                ChainYearsForm.Tree tree = form.Trees[m];
                float x = ChainRoot.OnScreen(new Vector3(across[m] + pan, ground, 0), first).x, half = size * tree.Half * unit.x;
                float foot = ChainRoot.OnScreen(new Vector3(0, High(tree.Low), 0), first).y, head = ChainRoot.OnScreen(new Vector3(0, High(tree.Top), 0), first).y;
                float off = Mathf.Abs(at.x - x);
                if (off > Mathf.Max(0.045f, 1.15f * half) || at.y < foot - 0.055f || at.y > head + 0.045f || off >= near) continue;
                near = off;
                best = m;
            }

            if (best < 0) return (-1, -1);
            int node = -1;
            float closest = 1.6f;
            foreach (ChainYearsForm.Crown c in form.Trees[best].Crowns)
            {
                Vector3 middle = new Vector3(across[best] + pan + size * c.At.x, High(c.At.y), size * c.At.z);
                Vector2 on = ChainRoot.OnScreen(middle, first);
                float rx = size * c.Broad * unit.x + 0.006f, ry = size * c.Tall * unit.y + 0.006f;
                float d = new Vector2((at.x - on.x) / rx, (at.y - on.y) / ry).magnitude;
                if (d >= closest) continue;
                closest = d;
                node = c.Node;
            }

            return (best, node);
        }

        void Go(int m)
        {
            if (!Open) return;
            FrontierState.Year = m == net.Moments.Count - 1 ? FrontierState.Today : net.Moments[m].year;
            ChainScene.End(Scene.Years);
        }

        /// <summary>The wheel out beyond the whole Tree leads to the row.</summary>
        void WheelOut(CameraRig rig, float wheel)
        {
            scrolled = wheel < 0 || Keyboard.current != null && (Keyboard.current.minusKey.isPressed || Keyboard.current.numpadMinusKey.isPressed) ? 0.5f : scrolled - GraphTime.Delta;
            if (scrolled <= 0 || Open || u > 0 || ChainScene.Now != Scene.None || ChainState.Main != null || ChainState.Land >= 0 || FrontierState.Picked != null
                || ChainRing.Near || !Can() || rig.Flying) return;
            if (rig.Pose.Distance < Beyond * ChainRoot.Far) return;
            scrolled = 0;
            Show();
        }

        /// <summary>While the row stands: the wheel, a pull, a click.</summary>
        void Hands(GraphContext ctx, CameraRig rig, float wheel)
        {
            Mouse mouse = Mouse.current;
            int tree = -1, node = -1;
            if (mouse != null && !CameraRig.InputLocked && u >= 1 && form != null && plates)
            {
                Vector2 px = mouse.position.ReadValue();
                Vector2 at = new Vector2((px.x - 0.5f * Screen.width) / Screen.height, px.y / Screen.height - 0.5f);
                bool overUi = HudKit.PointerOverUi(), label = GraphRoot.Instance.Labels.Hovered is LabelSpec hovered && hovered.OnClick != null;
                if (!overUi) (tree, node) = Under(at);
                if (wheel > 0 && !overUi) ChainScene.End(Scene.Years);
                else if (wheel < 0 && !overUi)
                {
                    outs -= wheel;
                    if (outs >= FarNotches)
                    {
                        ChainScene.End(Scene.Years);
                        toClock = true;
                    }
                }

                if (mouse.leftButton.wasPressedThisFrame)
                {
                    down = !overUi && !label;
                    dragged = false;
                    pressed = pulled = px;
                }

                if (down && mouse.leftButton.isPressed)
                {
                    dragged |= (px - pressed).magnitude > 8 * LabelSystem.UiScale;
                    if (dragged && ChainRoot.Upright)
                    {
                        pan = Pan(pan + (px.x - pulled.x) / Screen.height / unit.x);
                        Place();
                    }

                    pulled = px;
                }

                if (down && mouse.leftButton.wasReleasedThisFrame)
                {
                    down = false;
                    if (!dragged && Open)
                    {
                        if (tree >= 0) Go(tree);
                        else ChainScene.End(Scene.Years);
                    }
                }

                if (dragged && down) tree = node = -1;
            }

            Point(tree, node);
        }

        /// <summary>What is pointed at lights in all the years, and the card at the pointer says what it was in this one.</summary>
        void Point(int tree, int node)
        {
            if (node != overNode)
            {
                if (overNode >= 0 && overNode < LitNodes) lit[overNode] = 0;
                if (node >= 0 && node < LitNodes) lit[node] = 1;
                solid.SetFloatArray(LitId, lit);
                faint.SetFloatArray(LitId, lit);
                solid.SetFloat(PointingId, node >= 0 ? 1 : 0);
                faint.SetFloat(PointingId, node >= 0 ? 1 : 0);
            }

            overTree = tree;
            overNode = node;
            FrontierPicks.Hovered = tree < 0 ? null : There;
            if (tree < 0 || Mouse.current == null)
            {
                if (!card.Hidden)
                {
                    card.Hidden = true;
                    labels.MarkDirty();
                }

                cardOf = int.MinValue;
                return;
            }

            int of = tree * 1000 + node + 1;
            if (of != cardOf)
            {
                cardOf = of;
                labels.SetText(card, Told(tree, node));
            }

            Vector2 px = Mouse.current.position.ReadValue();
            bool right = px.x > 0.62f * Screen.width;
            card.Align = right ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Ray ray = cam.ScreenPointToRay(px);
            Vector3 world = ray.GetPoint(Vector3.Distance(cam.transform.position, ChainRoot.ToWorld(new Vector3(0, ground, 0))));
            float s = LabelSystem.UiScale;
            Vector2 offset = new Vector2(right ? -16 : 16, px.y > 0.7f * Screen.height ? -46 : 40);
            if (card.Hidden || (card.Data - world).sqrMagnitude > 1e-7f || card.PixelOffset != offset)
            {
                card.Data = world;
                card.PixelOffset = offset;
                card.Hidden = false;
                labels.MarkDirty();
            }
        }

        // ---- every frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (now != this || !ChainRoot.Ready) return;
            // a frame after the wheel's last notch there, which would stop the flight where it starts
            if (toClock)
            {
                toClock = false;
                GraphRoot.Instance.Focus("overview");
            }

            if (Open && !Can()) ChainScene.End(Scene.Years);
            Mouse mouse = Mouse.current;
            float wheel = mouse == null || CameraRig.InputLocked ? 0 : mouse.scroll.ReadValue().y;
            // Windows reports 120 per notch, other platforms about 1
            wheel = Mathf.Abs(wheel) > 20 ? wheel / 120 : wheel;
            WheelOut(rig, wheel);

            if (Open && (form == null || cutUpright != ChainRoot.Upright)) Cut();
            if (cutting != null && cutting.IsCompleted)
            {
                if (cutting.IsFaulted)
                {
                    Debug.LogException(cutting.Exception);
                    cutting = null;
                    ChainScene.End(Scene.Years);
                }
                else Build();
            }

            bool ready = plates && cutUpright == ChainRoot.Upright, was = u > 0;
            // left by another view or the tour: it is gone at once, as is what that view takes away
            if (!Open && (FrontierMode.Now != Mode.Why || !FrontierRoot.Here || GraphRoot.Instance.TourActive || FrontierWalk.Running)) u = 0;
            float want = Open && ready ? 1 : 0;
            if (ready) u = Passage.Still ? want : Mathf.MoveTowards(u, want, Mathf.Min(GraphTime.Delta, 0.05f) / Turns);
            else u = 0;

            ChainRoot.Aside = u >= LiveGone;
            if (u <= 0)
            {
                if (was) Rest();
                return;
            }

            stage.localPosition = ChainRoot.Transform.localPosition;
            stage.localRotation = ChainRoot.Transform.localRotation;
            home = net.Nearest(FrontierState.Year);
            if (Mathf.Abs(aspect - ScreenLayout.Aspect) > 0.001f) Lay();
            if (worded != form) Say();
            Hands(ctx, rig, wheel);
            Place();
            Camera();
        }

        /// <summary>The camera stays in the first view while the row stands: the row fills it.</summary>
        void Camera()
        {
            if (!Open || form == null) return;
            CameraRig rig = GraphRoot.Instance.Rig;
            CameraPose at = rig.Flying ? rig.Goal : rig.Pose;
            if ((at.Target - first.Target).magnitude < 0.005f * first.Distance && Mathf.Abs(at.Distance / first.Distance - 1) < 0.005f && Mathf.Abs(Mathf.DeltaAngle(at.Yaw, first.Yaw)) + Mathf.Abs(at.Pitch - first.Pitch) < 0.2f) return;
            if (rig.UserActive && !down) rig.SetPose(first);
            else if (!rig.Flying) rig.FlyTo(first, 0.9f);
            else if (rig.UserActive) rig.SetPose(first);
        }

        /// <summary>Each tree on its way between being the Tree alone and standing in the row.</summary>
        void Place()
        {
            if (form == null || across == null) return;
            float e = Mathf.SmoothStep(0, 1, u), far = 1.3f * ScreenLayout.Aspect / unit.x;
            int n = form.Trees.Length;
            for (int m = 0; m < n; m++)
            {
                float x = across[m] + pan;
                // the one that was the Tree draws together into its place; the older ones come in from the left, the younger from the right
                if (m != home) x += (1 - e) * (1 - e) * far * (m < home ? -1 : 1);
                trees[m] = m == home
                    ? new Vector4(x, e, 1, Mathf.Clamp01(u / LiveGone))
                    : new Vector4(x, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.1f, 0.8f, u)), 1);
            }

            float line = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.65f, 1, u));
            trees[7] = new Vector4(0, 0, line, line);
            solid.SetVectorArray(TreeId, trees);
            faint.SetVectorArray(TreeId, trees);
            row.z = Time.time % 3600;
            solid.SetVector(RowId, row);
            faint.SetVector(RowId, row);
            faint.SetVector(GroundId, solid.GetVector(GroundId));
            if (!plates.enabled) plates.enabled = strands.enabled = true;
            ChainRoot.Dim(Mathf.Clamp01(u / LiveGone));

            bool words = u > 0.82f;
            float deep = form.Floor;
            foreach (ChainYearsForm.Tree tree in form.Trees) deep = Mathf.Min(deep, tree.Low);
            for (int m = 0; m < n; m++)
            {
                ChainYearsForm.Tree tree = form.Trees[m];
                float x = trees[m].x, on = ChainRoot.OnScreen(new Vector3(x, ground, 0), first).x;
                bool seen = words && Mathf.Abs(on) < 0.5f * ScreenLayout.Aspect - 0.02f;
                // the years stand in one line under the deepest root, the names each over its own tree
                Stand(years[m], new Vector3(x, High(deep), 0), new Vector2(0, -28), seen);
                Stand(tops[m], new Vector3(x, High(tree.Top), 0), new Vector2(0, 26), seen && tops[m].Text.Length > 0);
            }
        }

        void Rest()
        {
            if (plates) plates.enabled = strands.enabled = false;
            foreach (LabelSpec l in specs) l.Hidden = true;
            labels.MarkDirty();
            ChainRoot.Aside = false;
            ChainRoot.Dim(0);
            overTree = overNode = -1;
            cardOf = int.MinValue;
            Array.Clear(lit, 0, lit.Length);
            if (solid)
            {
                solid.SetFloat(PointingId, 0);
                faint.SetFloat(PointingId, 0);
            }
        }

        void OnDestroy()
        {
            if (now == this) now = null;
            ChainScene.Changed -= Scened;
            FrontierState.PickedChanged -= Picked;
            FrontierState.LensChanged -= Looked;
            Drop();
            if (stage) Destroy(stage.gameObject);
        }
    }
}
