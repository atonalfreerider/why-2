using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Why.Frontier;
using Why.UI;

namespace Why.Personal
{
    /// <summary>
    /// "Ways ahead", the first picture round the one head: from its brow the ways leave, one road of cut plates each (<see cref="WayMap"/>:
    /// time to the right, height the money the middle life has kept, breadth the share that stands on its own feet); the chosen one in front, whole
    /// and bright. A hundred lives, small splinters, leave the mind together and walk it, each at the height of its own money, bright while it
    /// stands on its own feet; a light goes with them with the date and the count over it. A date can be held, a way chosen by its name, its road or
    /// the up and down keys. Words of a picture list: <c>way=ID</c>, and the frame's <c>date= card=</c>.
    /// </summary>
    [GraphScenes(GraphScene.Personal)]
    public sealed partial class WayLayer : GraphLayer, ILifeView, ILifeCard, ILifeLine, ILifeChecked
    {
        const float FlySeconds = 13, RestSeconds = 4, GoneSeconds = 0.8f, TurnGoneSeconds = 0.4f, EmergeSeconds = 1.6f, HoldSeconds = 30,
            ChooseSeconds = 1.2f, RevealSeconds = 1.1f;

        const int Hundred = 100;

        static readonly int AtId = Shader.PropertyToID("_LfAt"), LookId = Shader.PropertyToID("_LfLook"), LightId = Shader.PropertyToID("_Light");

        public override int Order => 42;

        AheadBook book;
        WayMap map;
        Vector3 brow, mind;
        bool open, built;
        int layout = -1;
        float aspect;

        // the roads
        Transform stage;
        Material plateMaterial, shardMaterial, lineMaterial, beamMaterial;
        PlateMesh roads;
        MeshRenderer roadsR, linesR, beamR, shardsR;
        Mesh linesMesh, beamMesh, shardMesh;
        float[] depth, depthFrom, depthTo, glow, glowFrom;
        float mix = 1, reveal = 1;
        int chosen, hover = -1;
        bool swinging;
        /// <summary>How far the camera has stepped aside, 0 to 1, and how far it had when the present swing began.</summary>
        float swung, swungFrom;
        float roadsDirty;

        // the hundred
        readonly Vector4[] at = new Vector4[Hundred], look = new Vector4[Hundred];
        readonly float[] pays = new float[Hundred];
        MaterialPropertyBlock block;
        float date, emerge, rest, gone, held = float.NaN, heldFor, highest = float.MinValue;
        bool going;

        // ------------------------------------------------------------------ what the frame asks

        public bool Ready => LifeDesk.Ahead != null;

        public string Heading => "Your next five years";

        public string Sentence => Ready ? "The higher, the more is kept. The broader, the more of a hundred stand on their own feet: they have earned their own living and not run out since." : "";

        public string Small => !Ready ? "" : LifeDesk.Ahead.of > 0
            ? "≈ Worked out from " + LifeDesk.Ahead.of.ToString("N0", CultureInfo.InvariantCulture) + " simulated lives, not counted."
            : "≈ Worked out from simulated lives, not counted.";

        public string[] Dates => Ready ? LifeDesk.Ahead.dates : null;

        public float At => date;

        public float Aim => Held ? held : date;

        public void Hold(float to)
        {
            if (!built || !Ready) return;
            held = Mathf.Clamp(to, 0, book.dates.Length - 1);
            heldFor = 0;
            going = false;
            gone = 0;
        }

        public void Let()
        {
            if (float.IsNaN(held)) return;
            held = float.NaN;
            rest = 0;
        }

        public bool Held => !float.IsNaN(held);

        /// <summary>The hundred are at the held date at once (a picture list).</summary>
        public void Jump()
        {
            if (!built || !Held) return;
            date = held;
            emerge = 1;
            reveal = 1;
            LayRoads();
        }

        public CameraPose Pose(float shape)
        {
            if (Ready && LifeDesk.Head != null) return new WayMap(LifeDesk.Ahead, shape, Brow(), CanvasHigh(shape)).Home;
            return new CameraPose { Target = new Vector3(22.5f, 6, 0), Yaw = -8, Pitch = 9, Distance = 52.5f * Mathf.Max(1, 1.7778f / shape) };
        }

        static float CanvasHigh(float shape) => ScreenLayout.IsPortrait ? Mathf.Max(UiFactory.PortraitReference.y, UiFactory.PortraitReference.x / shape) : 1080;

        /// <summary>The brow of the head as it stands, before it turns by itself.</summary>
        static Vector3 Brow()
        {
            Head head = LifeDesk.Head;
            return head?.Shape != null ? head.Root.TransformPoint(head.Shape.Brow) : new Vector3(4.5f, -1, 0);
        }

        public void Open()
        {
            open = true;
            if (built && book != LifeDesk.Ahead) Drop();
            if (!Ready) return;
            if (!built) Build();
            reveal = 0;
            Dim();
            if (!Held) Launch();
            going = false;
            gone = 0;
            Show(true);
            arrived.alpha = 0;
            arrived.blocksRaycasts = true;
        }

        public void Close()
        {
            open = false;
            if (!built) return;
            // the camera leaves from where the swing has brought it
            swinging = false;
            if (mix < 1) Settle();
            // the words and an open card fade; the roads are drawn back into the brow while the camera turns away (Leave)
            card.Hide();
            arrived.blocksRaycasts = false;
        }

        public bool CloseCard()
        {
            if (card == null || !card.Open) return false;
            card.Hide();
            wordsDirty = true;
            return true;
        }

        public void OpenCard()
        {
            if (built && Ready) ShowCard();
        }

        public void Step(int up)
        {
            if (built && Ready) Choose(Next(up));
        }

        public override void Prepare(GraphContext ctx)
        {
        }

        public override void Upload(GraphContext ctx)
        {
            LifeDesk.Stand(LifePicture.Ways, this);
            FrontierShots.Setting("way", id =>
            {
                if (LifeDesk.Ahead == null) return;
                int w = Array.FindIndex(LifeDesk.Ahead.ways, way => way.id == id);
                if (w < 0) Debug.LogError("[Why] life shots: no way is called '" + id + "'");
                else if (built)
                {
                    Choose(w);
                    Settle();
                    going = false;
                    gone = 0;
                }
            });
        }

        // ------------------------------------------------------------------ building

        void Build()
        {
            built = true;
            book = LifeDesk.Ahead;
            chosen = book.Chosen;
            int n = book.ways.Length;
            depth = new float[n];
            depthFrom = new float[n];
            depthTo = new float[n];
            glow = new float[n];
            glowFrom = new float[n];
            stage = new GameObject("ways").transform;
            stage.SetParent(transform, false);
            plateMaterial = new Material(Shader.Find("Why/LfWayPlate"));
            shardMaterial = new Material(Shader.Find("Why/LfWayShard"));
            lineMaterial = new Material(Shader.Find("Why/LfWayLine"));
            beamMaterial = new Material(Shader.Find("Why/LfWayLine"));
            roads = new PlateMesh(n * (book.dates.Length - 1), "ways");
            roadsR = LifeBits.Stand(stage, "roads", roads.Mesh, plateMaterial);
            linesMesh = new Mesh { name = "heights" };
            beamMesh = new Mesh { name = "light" };
            linesR = LifeBits.Stand(stage, "heights", linesMesh, lineMaterial);
            beamR = LifeBits.Stand(stage, "light", beamMesh, beamMaterial);
            shardMesh = Splinters();
            shardsR = LifeBits.Stand(stage, "hundred", shardMesh, shardMaterial);
            block = new MaterialPropertyBlock();
            Rank();
            Array.Copy(depthTo, depth, n);
            for (int w = 0; w < n; w++) glow[w] = Bright(w);
            BuildWords();
            Arrange();
            Launch();
        }

        /// <summary>Another life is open: these roads go, and its own are built when they are next seen.</summary>
        void Drop()
        {
            Destroy(stage.gameObject);
            Destroy(canvas.gameObject);
            OnDestroy();
            stage = null;
            canvas = null;
            card = null;
            map = null;
            built = going = swinging = false;
            mix = 1;
            date = emerge = rest = gone = heldFor = swung = swungFrom = aside = lifted = 0;
            held = float.NaN;
            highest = float.MinValue;
            hover = labelHover = writtenDate = writtenWay = seenCamera = layout = -1;
            wordsDirty = true;
        }

        /// <summary>The screen has another shape: everything is laid anew.</summary>
        void Arrange()
        {
            layout = ScreenLayout.Version;
            aspect = (float)ScreenLayout.Width / Mathf.Max(1, ScreenLayout.Height);
            brow = Brow();
            mind = Vector3.zero;
            map = new WayMap(book, aspect, brow, CanvasHigh(aspect), NamesRoom());
            Lines();
            Beam();
            LayRoads();
            LayWords();
            // a sheet on an upright screen, a narrow card on a wide one
            if (card.Open) ShowCard();
        }

        void Show(bool on)
        {
            roadsR.enabled = linesR.enabled = beamR.enabled = shardsR.enabled = on;
            if (canvas.gameObject.activeSelf != (on && open)) canvas.gameObject.SetActive(on && open);
        }

        static float Bright(int way, int chosen, int hover) => way == chosen ? 1.4f : way == hover ? 0.6f : 0.2f;

        float Bright(int way) => Bright(way, chosen, hover);

        /// <summary>The chosen one in front; behind it the others, the one whose middle life ends with most nearest.</summary>
        void Rank()
        {
            var others = new List<int>();
            for (int w = 0; w < book.ways.Length; w++)
            {
                if (w != chosen) others.Add(w);
            }

            int end = book.dates.Length - 1;
            others.Sort((a, b) => book.ways[b].money[end][2].CompareTo(book.ways[a].money[end][2]));
            depthTo[chosen] = 0;
            for (int i = 0; i < others.Count; i++) depthTo[others[i]] = WayMap.Apart * (i + 1);
        }

        void Choose(int way)
        {
            if (way == chosen || way < 0 || way >= book.ways.Length) return;
            Array.Copy(depth, depthFrom, depth.Length);
            Array.Copy(glow, glowFrom, glow.Length);
            chosen = way;
            Rank();
            mix = 0;
            // the hundred dissolve and leave the mind anew on the new road
            if (!going)
            {
                going = true;
                gone = 0;
            }

            // chosen while it still swings: it swings on from there
            swungFrom = swung = swinging ? swung : 0;
            swinging = swinging || AtHome();
            if (card.Open) ShowCard();
            wordsDirty = true;
        }

        /// <summary>A change of way is where it was going, at once.</summary>
        void Settle()
        {
            mix = 1;
            Array.Copy(depthTo, depth, depth.Length);
            for (int w = 0; w < glow.Length; w++) glow[w] = Bright(w);
            if (swinging) GraphRoot.Instance.Rig.SetPose(map.Home);
            swinging = false;
            if (open) LayRoads();
            wordsDirty = true;
        }

        bool AtHome() => !GraphRoot.Instance.Rig.Flying && LifeBits.Bound(GraphRoot.Instance.Rig, map.Home);

        // ------------------------------------------------------------------ a frame

        /// <summary>Another picture was opened: the roads draw back and the hundred dissolve, then nothing is worked on.</summary>
        void Leave(float dt)
        {
            if (!built) return;
            if (canvas.gameObject.activeSelf)
            {
                card.Tick(dt);
                arrived.alpha = Mathf.MoveTowards(arrived.alpha, 0, dt * 4);
                if (arrived.alpha <= 0) canvas.gameObject.SetActive(false);
            }

            if (!roadsR.enabled) return;
            reveal = Mathf.Max(0, reveal - dt / 0.6f);
            if (reveal <= 0 || !Ready)
            {
                Show(false);
                return;
            }

            going = true;
            gone = Mathf.Min(1, gone + dt / TurnGoneSeconds);
            LayRoads();
            Place(dt);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (built && book != LifeDesk.Ahead) Drop();
            if (!open)
            {
                Leave(GraphTime.Delta);
                return;
            }

            if (!Ready)
            {
                // nothing is worked out: no made-up road beside a real past
                if (built && roadsR.enabled) Show(false);
                return;
            }

            if (!built)
            {
                Build();
                Show(true);
            }

            float dt = GraphTime.Delta;
            if (layout != ScreenLayout.Version)
            {
                // a window drawn narrower or wider: the first view goes with it
                bool home = LifeBits.Bound(rig, map.Home);
                Arrange();
                if (home) rig.FlyTo(map.Home, 0.9f);
            }

            Input(rig);
            bool turning = mix < 1;
            if (turning) Turn(dt, rig);
            if (reveal < 1)
            {
                reveal = Mathf.Min(1, reveal + dt / RevealSeconds);
                LayRoads();
            }

            // what a hand points at brightens or falls back
            if (!turning && roadsDirty > 0)
            {
                bool moved = false;
                for (int w = 0; w < glow.Length; w++)
                {
                    float to = Mathf.MoveTowards(glow[w], Bright(w), dt * 2.5f);
                    moved |= to != glow[w];
                    glow[w] = to;
                }

                if (moved) LayRoads();
                else roadsDirty = 0;
            }

            Walk(dt);
            Place(dt);
            Words(rig, dt);
        }

        void Turn(float dt, CameraRig rig)
        {
            mix = Mathf.Min(1, mix + dt / ChooseSeconds);
            float e = LifeBits.Smooth(mix);
            for (int w = 0; w < depth.Length; w++)
            {
                depth[w] = Mathf.Lerp(depthFrom[w], depthTo[w], e);
                glow[w] = Mathf.Lerp(glowFrom[w], Bright(w), e);
            }

            // the camera steps aside and back, so that the roads are seen to glide past each other in depth
            if (swinging)
            {
                if (rig.UserActive) swinging = false;
                else
                {
                    swung = swungFrom * (1 - e) + (1 - swungFrom) * Mathf.Sin(Mathf.PI * e);
                    CameraPose p = map.Home;
                    p.Yaw -= 14 * swung;
                    p.Pitch += 6 * swung;
                    rig.SetPose(p);
                }
            }

            LayRoads();
            wordsDirty = true;
            if (mix >= 1) swinging = false;
        }

        void Launch()
        {
            date = 0;
            emerge = 0;
            rest = 0;
            gone = 0;
            going = false;
        }

        void Walk(float dt)
        {
            int end = book.dates.Length - 1;
            if (going)
            {
                gone += dt / (mix < 1 ? TurnGoneSeconds : GoneSeconds);
                if (gone >= 1) Launch();
                return;
            }

            emerge = Mathf.Min(1, emerge + dt / EmergeSeconds);
            if (Held)
            {
                heldFor += dt;
                date = Mathf.MoveTowards(date, held, dt * Mathf.Max(1.5f, 4 * Mathf.Abs(held - date)) * (emerge > 0.5f ? 1 : 0));
                if (heldFor > HoldSeconds) Let();
                return;
            }

            if (date < end)
            {
                if (emerge > 0.55f) date = Mathf.Min(end, date + dt * end / FlySeconds);
                return;
            }

            rest += dt;
            if (rest < RestSeconds) return;
            going = true;
            gone = 0;
        }

        /// <summary>The roads and the hundred are there, and the words, the card and the hundred say one number.</summary>
        public IEnumerable<string> Problems()
        {
            if (!Ready) yield break;
            if (!built || !roadsR.enabled || !shardsR.enabled)
            {
                yield return "the ways are not drawn";
                yield break;
            }

            int end = book.dates.Length - 1;
            for (int w = 0; w < book.ways.Length; w++)
            {
                AheadBook.Way way = book.ways[w];
                // what is found here goes into the log: of an own file neither a name nor a number
                string name = book.sample ? "'" + way.id + "'" : "way " + (w + 1).ToString(CultureInfo.InvariantCulture);
                if (way.lines.Length > 0 && !way.lines[0].TrimStart('≈').StartsWith(way.Said(end) + " of 100", StringComparison.Ordinal))
                    yield return "the card of " + name + " does not say what its road end says";
                for (int day = 0; way.lives.Length == Hundred && day <= end; day++)
                {
                    int bright = 0;
                    foreach (AheadBook.Life life in way.lives) bright += life.Feet(day) ? 1 : 0;
                    if (Mathf.Abs(bright - way.Said(day)) <= 1) continue;
                    yield return "the hundred on " + name + " do not show what is said of them" + (book.sample ? $" at date {day}: {bright} are bright, {way.Said(day)} are said" : "");
                }
            }
        }

        // ------------------------------------------------------------------ input

        Vector2 pressed, pointed = new Vector2(-1, -1);
        bool pressing;

        void Input(CameraRig rig)
        {
            if (!PointerInput.Available) return;
            Vector2 p = PointerInput.Position;
            if (p != pointed)
            {
                pointed = p;
                int over = HudKit.PointerOverUi() ? labelHover : Road(rig.Cam, p);
                if (over != hover)
                {
                    hover = over;
                    roadsDirty = 1;
                    wordsDirty = true;
                }
            }

            if (PointerInput.PressedThisFrame)
            {
                pressing = !HudKit.PointerOverUi();
                pressed = p;
            }

            if (!PointerInput.ReleasedThisFrame || !pressing) return;
            pressing = false;
            if ((p - pressed).magnitude > 8 * LabelSystem.UiScale) return;
            if (Held && OnLight(rig.Cam, p))
            {
                Let();
                return;
            }

            int road = Road(rig.Cam, p);
            if (road >= 0) Press(road);
            else CloseCard();
        }

        /// <summary>A way is clicked: it comes forward and its card opens; the chosen one again opens or closes the card.</summary>
        void Press(int way)
        {
            if (way == chosen)
            {
                if (!CloseCard()) ShowCard();
                return;
            }

            Choose(way);
            ShowCard();
        }

        /// <summary>The way whose end stands next above (1) or below (-1) the chosen one's; the chosen one where there is none.</summary>
        int Next(int up)
        {
            int end = book.dates.Length - 1, best = chosen;
            float mine = Key(chosen), near = float.MaxValue;
            for (int w = 0; w < book.ways.Length; w++)
            {
                float d = (Key(w) - mine) * up;
                if (d <= 0 || d >= near) continue;
                near = d;
                best = w;
            }

            return best;

            float Key(int w) => book.ways[w].money[end][2] + w * 0.001f;
        }

        /// <summary>The road under a place of the screen, -1 none.</summary>
        int Road(Camera cam, Vector2 screen)
        {
            int best = -1;
            float nearest = 15 * LabelSystem.UiScale;
            for (int w = 0; w < book.ways.Length; w++)
            {
                Vector2 was = default;
                // where they all begin none can be told from another
                for (int d = 2; d < book.dates.Length; d++)
                {
                    Vector2 here = cam.WorldToScreenPoint(RoadAt(w, d));
                    if (d > 2)
                    {
                        Vector2 along = here - was;
                        float t = Mathf.Clamp01(Vector2.Dot(screen - was, along) / Mathf.Max(1, along.sqrMagnitude));
                        float far = (screen - was - along * t).magnitude * (w == chosen ? 0.6f : 1);
                        if (far < nearest)
                        {
                            nearest = far;
                            best = w;
                        }
                    }

                    was = here;
                }
            }

            return best;
        }

        bool OnLight(Camera cam, Vector2 screen)
        {
            Vector3 low = cam.WorldToScreenPoint(new Vector3(LightX, BeamLow, 0)), high = cam.WorldToScreenPoint(new Vector3(LightX, BeamHigh, 0));
            float x = Mathf.Lerp(low.x, high.x, Mathf.InverseLerp(low.y, high.y, screen.y));
            return Mathf.Abs(screen.x - x) < 22 * LabelSystem.UiScale && screen.y > low.y && screen.y < high.y + 60 * LabelSystem.UiScale;
        }

        public float DateX(Camera cam, int day) => map == null ? 0 : cam.WorldToScreenPoint(new Vector3(map.X(day), Upright ? map.Y(0) : -9, 0)).x;

        bool Upright => map != null && map.Upright;

        void OnDestroy()
        {
            foreach (UnityEngine.Object o in new UnityEngine.Object[] { plateMaterial, shardMaterial, lineMaterial, beamMaterial, linesMesh, beamMesh, shardMesh, roads?.Mesh })
            {
                if (o != null) Destroy(o);
            }
        }
    }
}
