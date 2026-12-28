using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// The stage on which a law plays: a place of its own before the tree, which stands dimmed at the side meanwhile, with a light on
    /// the five things in which the law is at work today; on a phone it leaves the screen to the play. All plants, leaves and streams of
    /// all nine plays go through the same four meshes; a play only fills their tables (<see cref="LawPlay"/>, Why/ChLawBlade,
    /// ChLawWood, ChLawGrain).
    /// </summary>
    public sealed class ChainLawStage : GraphLayer
    {
        public override int Order => 90;

        public override IEnumerable<string> RequiredTexts => new[] { LawFacts.Path };

        static bool Few => SystemInfo.deviceType == DeviceType.Handheld;

        const int MostBlades = 2048, MostTwigs = 1024, Fine = 24, PlantRows = 7, BladeRows = 6, TwigRows = 3, FallRows = 5, Glows = LawPlay.MostFalls;
        /// <summary>How many columns of facets the ground is cut into.</summary>
        const int Columns = 60;

        static int Drops => Few ? 1100 : 3300;

        static readonly int PlantId = Shader.PropertyToID("_ClPlant"), BladeId = Shader.PropertyToID("_ClBlade"), TwigId = Shader.PropertyToID("_ClTwig"), FallId = Shader.PropertyToID("_ClFall"),
            TimeId = Shader.PropertyToID("_ClTime"), LampId = Shader.PropertyToID("_ClLamp"), EarthId = Shader.PropertyToID("_ClEarth"), HeaveId = Shader.PropertyToID("_ClHeave"),
            MoreId = Shader.PropertyToID("_ClMore"), RiftId = Shader.PropertyToID("_ClRift"), GrainId = Shader.PropertyToID("_ClGrain"),
            MovesId = Shader.PropertyToID("_ClMoves"), ShowId = Shader.PropertyToID("_ChShow");

        /// <summary>The play that is on the stage, or null; and how much of it is there, 0 to 1.</summary>
        internal static LawPlay Play { get; private set; }

        internal static float Shown { get; private set; }

        /// <summary>The camera from which the stage and the tree beside it are seen.</summary>
        internal static CameraPose Pose { get; private set; }

        /// <summary>The counted series behind the plays, or null.</summary>
        internal static LawFacts Facts => now != null ? now.facts : null;

        /// <summary>How bright the stage is this moment: a play fades in and out as it begins again.</summary>
        internal static float Lit { get; private set; }

        /// <summary>Where the top of the tree is meanwhile, over its ring: a place on the screen from the lower left corner, 0 to 1.</summary>
        internal static Vector2 TreeTop { get; private set; }

        static ChainLawStage now;
        LawFacts facts;
        readonly Dictionary<int, LawPlay> plays = new Dictionary<int, LawPlay>();
        readonly Dictionary<int, Task<LawPlay>> making = new Dictionary<int, Task<LawPlay>>();
        Texture2D plants, blades, twigs, falls;
        Vector4[] plantData, bladeData, twigData, fallData;
        MeshRenderer[] shown;
        Transform stage;
        bool upright, flown, again, flips;
        float loose, since, away;
        int round, layout = -1, refit;
        readonly List<Renderer> gone = new List<Renderer>();
        bool turned, takes, pulls, swings;
        Vector2 grip;
        CameraPose held;

        public override void Prepare(GraphContext ctx) => facts = LawFacts.Load(ctx.Text(LawFacts.Path));

        public override void Upload(GraphContext ctx)
        {
            Play = null;
            Shown = 0;
            now = null;
            if (facts == null || ChainField.Now == null || ChainField.Now.Laws.Count == 0 || !ChainRoot.Ready) return;
            now = this;
            facts.Net = ChainState.Net;
            facts.Field = ChainField.Now;
            transform.SetParent(ChainRoot.Transform.parent, false);
            stage = new GameObject("Law").transform;
            stage.SetParent(transform, false);
            plants = Table(LawPlay.MostPlants, PlantRows, ref plantData, "Law plants");
            blades = Table(MostBlades, BladeRows, ref bladeData, "Law blades");
            twigs = Table(MostTwigs, TwigRows, ref twigData, "Law twigs");
            falls = Table(LawPlay.MostFalls + LawPlay.MostGlows, FallRows, ref fallData, "Law streams");
            Shader wood = Shader.Find("Why/ChLawWood");
            Material stem = new Material(wood) { name = "Law stems" }, twig = new Material(wood) { name = "Law twigs" };
            twig.EnableKeyword("CL_TWIG");
            shown = new[]
            {
                On("Ground", Ground(), new Material(Shader.Find("Why/ChLawGround")) { name = "Law ground" }),
                On("Stems", Stems(), stem), On("Twigs", Tubes(MostTwigs, i => 8, i => 4), twig),
                On("Blades", Leaves(), new Material(Shader.Find("Why/ChLawBlade")) { name = "Law blades" }), On("Grains", Grains(), new Material(Shader.Find("Why/ChLawGrain")) { name = "Law grains" })
            };
            Shader.SetGlobalVector(GrainId, new Vector4(0, Drops, LawPlay.MostGlows, Glows));
            stage.gameObject.SetActive(false);
            // before the first play nothing has said how the light goes out
            Shader.SetGlobalVector(MovesId, new Vector4(0, 0.75f, 0, 0));
            ChainLaws.Reset();
            ChainLaws.Changed += () =>
            {
                again = true;
                since = 0;
                round = 0;
                turned = false;
            };
            ChainState.BodyLight.Add(Light);
            ChainState.StreamLight.Add(l => ChainLaws.Now < 0 ? (float?)null : ChainRoot.Upright ? 0 : 0.05f);
            upright = ChainRoot.Upright;
        }

        static Texture2D Table(int wide, int high, ref Vector4[] data, string name)
        {
            data = new Vector4[wide * high];
            return new Texture2D(wide, high, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave };
        }

        MeshRenderer On(string name, Mesh mesh, Material material)
        {
            MeshRenderer r = AddMesh(name, mesh, material);
            r.transform.SetParent(stage, false);
            return r;
        }

        void OnDestroy()
        {
            LetGo();
            Fold(false);
            if (now == this)
            {
                now = null;
                Play = null;
            }

            foreach (Texture2D t in new[] { plants, blades, twigs, falls })
            {
                if (t != null) Destroy(t);
            }
        }

        // ---- meshes: a vertex says only which stem, twig, blade or grain it belongs to and where on it it lies

        static Mesh Stems() => Tubes(LawPlay.MostPlants, i => i < Fine ? 14 : 5, i => i < Fine ? 8 : 6);

        /// <summary>
        /// The ground, cut into flat facets as that under the tree is: a row of green on top toward the back and, cut open toward the
        /// viewer, a lip of life over two layers of matter. Each corner says where it lies along the ground (-1 to 1), which row it is of
        /// and which facet: Why/ChLawGround does the rest.
        /// </summary>
        static Mesh Ground()
        {
            List<Vector3> at = new List<Vector3>();
            List<int> index = new List<int>();
            const int rows = 5;
            int facet = 0;
            for (int row = 0; row < rows; row++)
            {
                for (int k = 0; k < Columns; k++)
                {
                    // corners of neighbours lie a little to one side or the other, so that the facets are not a row of like teeth
                    float Along(int c, int r) => c <= 0 ? -1 : c >= Columns ? 1 : -1 + 2 * (c + 0.7f * (Mathf.Repeat(c * 0.618f + r * 0.414f, 1) - 0.5f)) / Columns;
                    Vector2[] corner = { new Vector2(Along(k, row), row), new Vector2(Along(k + 1, row), row), new Vector2(Along(k, row + 1), row + 1), new Vector2(Along(k + 1, row + 1), row + 1) };
                    foreach (int[] three in (k + row) % 2 == 0 ? new[] { new[] { 0, 1, 2 }, new[] { 2, 1, 3 } } : new[] { new[] { 0, 1, 3 }, new[] { 0, 3, 2 } })
                    {
                        foreach (int c in three)
                        {
                            index.Add(at.Count);
                            at.Add(new Vector3(corner[c].x, corner[c].y, facet + 0.001f * row));
                        }

                        facet++;
                    }
                }
            }

            return Made("Law ground", at, index);
        }

        static Mesh Tubes(int many, Func<int, int> along, Func<int, int> round)
        {
            List<Vector3> at = new List<Vector3>();
            List<int> index = new List<int>();
            for (int i = 0; i < many; i++)
            {
                int a = along(i), r = round(i), start = at.Count;
                for (int y = 0; y <= a; y++)
                {
                    for (int x = 0; x <= r; x++) at.Add(new Vector3(i, y / (float)a, x / (float)r));
                }

                for (int y = 0; y < a; y++)
                {
                    for (int x = 0; x < r; x++)
                    {
                        int p = start + y * (r + 1) + x, q = p + r + 1;
                        index.Add(p);
                        index.Add(q);
                        index.Add(p + 1);
                        index.Add(p + 1);
                        index.Add(q);
                        index.Add(q + 1);
                    }
                }
            }

            return Made("Law tubes", at, index);
        }

        static Mesh Leaves()
        {
            float[] along = { -1, -0.5f, 0.05f, 0.55f, 1 };
            List<Vector3> at = new List<Vector3>(MostBlades * 15);
            List<int> index = new List<int>(MostBlades * 48);
            for (int i = 0; i < MostBlades; i++)
            {
                int start = at.Count;
                foreach (float u in along)
                {
                    for (int v = -1; v <= 1; v++) at.Add(new Vector3(i, u, v));
                }

                for (int y = 0; y < along.Length - 1; y++)
                {
                    for (int x = 0; x < 2; x++)
                    {
                        int p = start + 3 * y + x, q = p + 3;
                        index.Add(p);
                        index.Add(q);
                        index.Add(p + 1);
                        index.Add(p + 1);
                        index.Add(q);
                        index.Add(q + 1);
                    }
                }
            }

            return Made("Law blades", at, index);
        }

        static Mesh Grains()
        {
            int many = Drops + LawPlay.MostGlows;
            List<Vector3> at = new List<Vector3>(many * 4);
            List<int> index = new List<int>(many * 6);
            for (int i = 0; i < many; i++)
            {
                int p = at.Count;
                at.Add(new Vector3(i, -1, -1));
                at.Add(new Vector3(i, -1, 1));
                at.Add(new Vector3(i, 1, -1));
                at.Add(new Vector3(i, 1, 1));
                index.Add(p);
                index.Add(p + 1);
                index.Add(p + 2);
                index.Add(p + 2);
                index.Add(p + 1);
                index.Add(p + 3);
            }

            return Made("Law grains", at, index);
        }

        static Mesh Made(string name, List<Vector3> at, List<int> index)
        {
            Mesh mesh = new Mesh { name = name, indexFormat = at.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(at);
            mesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            mesh.bounds = ChainGpu.Stage;
            mesh.UploadMeshData(true);
            return mesh;
        }

        // ---- the plays

        /// <summary>The play of a law, or null while it is being made.</summary>
        LawPlay PlayOf(int number, int round, bool tall)
        {
            int key = number * 32 + round * 2 + (tall ? 1 : 0);
            if (plays.TryGetValue(key, out LawPlay made)) return made;
            if (!making.TryGetValue(key, out Task<LawPlay> task))
            {
                ChainField.Law law = ChainLaws.All[number];
                Vector2 size = Room(tall);
                LawPlay play = LawPlays.Of(law.id);
                if (play == null) return null;
                play.Round = round;
                making[key] = task = Task.Run(() => play.Made(law, facts, size.x, size.y, tall));
            }

            if (!task.IsCompleted) return null;
            making.Remove(key);
            if (!task.IsFaulted) return plays[key] = task.Result;
            Debug.LogException(task.Exception);
            return null;
        }

        // ---- where the stage stands

        /// <summary>Half the breadth and the height of the stage.</summary>
        internal static Vector2 Room(bool tall) => tall ? new Vector2(1.3f, 2.75f) : new Vector2(2.0f, 2.3f);

        /// <summary>Where the middle of its ground lies on the screen (from the lower left corner), and pixels of a unit, on a screen 1080 high (tall: 1080 wide).</summary>
        static (Vector2 at, float unit) Lies(bool tall)
        {
            float wide = 1080 * Mathf.Max(0.3f, ScreenLayout.Aspect);
            if (tall)
            {
                // between the words at the top and the names at the foot, both as high on every phone
                const float over = 505, under = 626, tallest = 2.6f;
                float high = 1080 * 1080 / wide, of = Mathf.Clamp((high - over - under) / tallest, 210, 0.95f * 1080 / 2.6f);
                return (new Vector2(0.5f, (under + 0.4f * Mathf.Max(0, high - over - under - tallest * of)) / high), of);
            }

            float unit = Mathf.Min(304, 0.63f * wide / 4f);
            return (new Vector2(Mathf.Min(0.345f, 0.03f + 2 * unit / wide), 0.180f), unit);
        }

        /// <summary>How large the tree is meanwhile, and how far to the side: a part of the screen it just fills. On a phone it has gone, and comes back there.</summary>
        static Rect Beside(bool tall) => tall ? new Rect(0.10f, 0.30f, 0.80f, 0.40f) : new Rect(0.685f, 0.17f, 0.30f, 0.66f);

        static readonly List<Vector3> corners = new List<Vector3>();

        static CameraPose Composed(bool tall)
        {
            corners.Clear();
            ChainForm.Now.Corners(tall, corners);
            if (corners.Count == 0) return ChainRoot.Opening();
            CameraPose pose = ChainRoot.Frame(corners, Beside(tall), ChainRoot.Pitch, 0);
            // the play and the tree stand on one ground: its line runs at one height through the whole picture
            (Vector2 at, float unit) = Lies(tall);
            float aspect = Mathf.Max(0.3f, ScreenLayout.Aspect), high = tall ? 1080 / aspect : 1080, half = Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f);
            float line = at.y - 0.5f - 0.24f * unit * Mathf.Sin(ChainRoot.Pitch * Mathf.Deg2Rad) / high;
            for (int i = 0; i < 4; i++)
            {
                float off = ChainRoot.OnScreen(new Vector3(0, ChainForm.Now.Ground, 0), pose).y - line;
                pose.Target += Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * Vector3.up * (off * 2 * half * pose.Distance);
            }

            Vector2 top = ChainRoot.OnScreen(ChainForm.Now.Crown + new Vector3(0, 0.8f, 0), pose);
            TreeTop = new Vector2(0.5f + top.x / aspect, 0.5f + top.y);
            return pose;
        }

        static bool Off(CameraPose a, CameraPose b) => Mathf.Abs(a.Yaw - b.Yaw) + Mathf.Abs(a.Pitch - b.Pitch) > 0.3f || Mathf.Abs(a.Distance / b.Distance - 1) > 0.004f || (a.Target - b.Target).magnitude > 0.004f * b.Distance;

        void Place(CameraRig rig, float dt)
        {
            bool tall = ChainRoot.Upright;
            float half = Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f), aspect = Mathf.Max(0.3f, ScreenLayout.Aspect);
            (Vector2 at, float unit) = Lies(tall);
            // so many units one sees of the height at the depth of the stage
            float high = (tall ? 1080 / aspect : 1080) / unit, deep = high / (2 * half);
            Vector2 on = new Vector2((at.x - 0.5f) * 2 * half * aspect, (at.y - 0.5f) * 2 * half);
            // whoever turns or comes nearer turns the stage in its place and comes nearer to it, as with the tree
            loose = rig.Flying && !swings || Shown < 0.5f ? Mathf.MoveTowards(loose, 0, 4 * dt) : Mathf.MoveTowards(loose, 1, 2.5f * dt);
            swings &= rig.Flying;
            CameraPose is_ = rig.Pose, was = Pose;
            Quaternion look = Quaternion.Euler(is_.Pitch, is_.Yaw, 0);
            Vector3 p = Quaternion.Inverse(look) * (was.Target - is_.Target);
            float far = Mathf.Max(0.2f * was.Distance, is_.Distance + p.z), near = was.Distance / far;
            Vector2 free = new Vector2(p.x, p.y) / far + on * near;
            on = Vector2.Lerp(on, free, loose);
            deep *= Mathf.Lerp(1, 1 / near, loose);
            Vector3 eye = is_.Target - look * Vector3.forward * is_.Distance;
            Vector3 foot = eye + look * (new Vector3(on.x, on.y, 1) * deep);
            Transform parent = stage.parent;
            stage.rotation = Quaternion.Euler(0, was.Yaw, 0);
            stage.position = foot;
            stage.localScale = Vector3.one / Mathf.Max(1e-4f, parent.lossyScale.x);
        }

        // ---- a hand on it

        /// <summary>
        /// A hand takes hold of the stage, unless something lies there that can be picked. The rig would pull the ground along; as one
        /// looks nearly along the ground here, all would run off from under the finger.
        /// </summary>
        internal static void Take(Vector2 at)
        {
            CameraRig rig = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            if (now == null || !now.flown || rig == null || CameraRig.InputLocked || FrontierPicks.Near(rig.Cam, at) != null) return;
            CameraRig.InputLocked = now.takes = true;
            now.pulls = false;
            now.grip = at;
        }

        void LetGo()
        {
            if (takes) CameraRig.InputLocked = false;
            takes = false;
        }

        /// <summary>It follows the finger as a picture does, less and less the further it is pulled.</summary>
        void Pull(CameraRig rig)
        {
            if (!takes) return;
            Vector2 way = PointerInput.Position - grip;
            if (!PointerInput.Pressed || !flown) LetGo();
            else if (pulls || way.magnitude > 6 * LabelSystem.UiScale)
            {
                if (!pulls) (pulls, held) = (true, rig.Pose);
                way /= 1 + way.magnitude / (0.5f * Screen.width);
                CameraPose p = held;
                p.Target -= Quaternion.Euler(p.Pitch, p.Yaw, 0) * ((2 * p.Distance * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f) / Screen.height) * (Vector3)way);
                rig.SetPose(p);
            }
        }

        /// <summary>One came nearer to it, or turned it: whoever did keeps that view, and a pull is no swipe then.</summary>
        internal static bool LookedAt
        {
            get
            {
                if (GraphRoot.Instance == null) return false;
                CameraPose p = GraphRoot.Instance.Rig.Pose;
                return Mathf.Abs(p.Distance / Pose.Distance - 1) > 0.1f || Mathf.Abs(p.Yaw - Pose.Yaw) + Mathf.Abs(p.Pitch - Pose.Pitch) > 4;
            }
        }

        /// <summary>Whoever only pulled the stage aside lets it swing back.</summary>
        internal static void SwingBack()
        {
            if (now == null || !now.flown || LookedAt) return;
            now.swings = true;
            GraphRoot.Instance.Rig.FlyTo(Pose, 0.7f);
        }

        /// <summary>
        /// The same view, aimed at the tree's own plane: coming nearer the rig aims at the ground far behind it, and what is that far
        /// off has no screen (<see cref="FrontierRoot"/>).
        /// </summary>
        static CameraPose Aimed(CameraPose p)
        {
            Vector3 look = Quaternion.Euler(p.Pitch, p.Yaw, 0) * Vector3.forward, plane = Quaternion.Euler(Pose.Pitch, Pose.Yaw, 0) * Vector3.forward;
            float toward = Vector3.Dot(look, plane);
            if (toward < 0.2f) return p;
            float on = Vector3.Dot(Pose.Target - p.Target, plane) / toward;
            if (p.Distance + on < 0.02f * Pose.Distance) return p;
            p.Target += look * on;
            p.Distance += on;
            return p;
        }

        /// <summary>The nearest one can come, of the way from which one sees it whole: a leaf fills the screen there.</summary>
        const float Nearest = 0.16f;

        /// <summary>The view has left the stage, or the frontier its screen.</summary>
        static bool Lost(CameraPose p) => !FrontierRoot.Here || (p.Target - Pose.Target).magnitude > 0.9f * Pose.Distance || p.Distance > 1.6f * Pose.Distance;

        /// <summary>A place on the stage as a point of the screen.</summary>
        internal static bool OnScreen(Vector3 at, out Vector2 screen)
        {
            screen = default;
            Camera cam = GraphRoot.Instance != null ? GraphRoot.Instance.Rig.Cam : null;
            if (now == null || cam == null || !now.stage.gameObject.activeInHierarchy) return false;
            Vector3 p = cam.WorldToScreenPoint(now.stage.TransformPoint(at));
            screen = p;
            return p.z > 0;
        }

        /// <summary>A point of the screen lies on the stage.</summary>
        internal static bool Covers(Vector2 screen)
        {
            LawPlay play = Play;
            if (play == null || !OnScreen(new Vector3(-play.W, -0.15f, 0), out Vector2 low) || !OnScreen(new Vector3(play.W, play.H, 0), out Vector2 high)) return false;
            return screen.x > low.x && screen.x < high.x && screen.y > low.y && screen.y < high.y;
        }

        /// <summary>While a law plays only what it is at work in has a light.</summary>
        static float? Light(ChainNet.Node node)
        {
            ChainField.Law law = ChainLaws.Law;
            if (law == null) return null;
            if (ChainRoot.Upright) return 0;
            foreach (ChainField.Seen s in law.seen)
            {
                if (s.id == node.id) return 1;
            }

            return 0.050f;
        }

        /// <summary>
        /// On a phone the tree leaves the screen to the play, as it does when one goes over to the map, and grows again when the play
        /// ends: nothing of it stands behind the stems.
        /// </summary>
        void MakeRoom(bool on, float dt)
        {
            float want = on ? 1 : 0;
            if (away <= 0 && want <= 0) return;
            away = Mathf.MoveTowards(away, want, 2.2f * dt);
            // the tree's own parts have written it this frame already
            Shader.SetGlobalVector(ShowId, new Vector4(ChainRoot.Shown * (1 - away), ChainRoot.Distance, ChainRoot.PixelsAtOne, FlowClock.Wrapped));
            Fold(away >= 1);
        }

        /// <summary>What cannot be seen is not drawn either.</summary>
        void Fold(bool all)
        {
            if (all == gone.Count > 0) return;
            if (all) ChainRoot.Transform.GetComponentsInChildren(true, gone);
            foreach (Renderer r in gone)
            {
                if (r != null) r.forceRenderingOff = all;
            }

            if (!all) gone.Clear();
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (now != this) return;
            ChainLaws.Tick();
            Plays(rig);
        }

        void Plays(CameraRig rig)
        {
            float dt = GraphTime.Delta;
            bool tall = ChainRoot.Upright, on = ChainLaws.Now >= 0 && FrontierMode.Now == Mode.Why;
            Pull(rig);
            MakeRoom(on && tall, dt);
            since += dt;
            if (layout != ScreenLayout.Version)
            {
                // another screen: composed anew now, and once more in the next frame, for at the end of this one the base flies to a view of its own
                layout = ScreenLayout.Version;
                refit = 2;
                flips = upright != tall;
            }

            if (on && (!flown || again || refit > 0))
            {
                bool first = !flown, looked = !first && LookedAt;
                Pose = Composed(tall);
                if (first) rig.FlyTo(Pose, 1.25f);
                else if (again || flips || rig.Flying)
                {
                    if (Off(rig.Pose, Pose)) rig.FlyTo(Pose, 0.8f);
                }
                else if (!looked) rig.SetPose(Pose);
                if (first || flips) since = 0;
                flown = true;
                again = false;
            }
            else if (!on && flown)
            {
                flown = false;
                if (FrontierMode.Now != Mode.Why)
                {
                    // the view the mode kept is the one of the stage: it has to begin again with the tree
                    FrontierMode.Forget(Mode.Why);
                }
                else if (ChainState.Main == null && ChainState.Land < 0) rig.FlyTo(ChainRoot.Opening(), 1.3f);
            }

            if (refit > 0 && --refit == 0) flips = false;

            // nobody can lose it
            if (on && !rig.Flying)
            {
                CameraPose aimed = Aimed(rig.Pose);
                aimed.Distance = Mathf.Max(aimed.Distance, Nearest * Pose.Distance);
                if (Mathf.Abs(aimed.Distance - rig.Pose.Distance) > 1e-3f * Pose.Distance) rig.SetPose(aimed);
                if (!takes && Lost(aimed)) rig.FlyTo(Pose, 0.8f);
            }

            upright = tall;
            int rounds = on ? LawPlays.Rounds(ChainLaws.Law.id) : 1;
            LawPlay next = on ? PlayOf(ChainLaws.Now, round % rounds, tall) : null;
            if (on && rounds > 1) PlayOf(ChainLaws.Now, (round + 1) % rounds, tall);
            if (Play != next && next != null && (Shown <= 0 || turned))
            {
                Play = next;
                turned = false;
                Fill(next);
            }

            bool show = on && Play != null && Play == next && since > 0.25f;
            Shown = Mathf.MoveTowards(Shown, show ? 1 : 0, dt * (show ? 1.6f : 5f));
            bool here = Shown > 0 && Play != null && ChainRoot.Shown > 0.01f;
            if (stage.gameObject.activeSelf != here) stage.gameObject.SetActive(here);
            if (!here)
            {
                ChainLaws.Moment = 0;
                return;
            }

            if (ChainLaws.Held >= 0) ChainLaws.Moment = ChainLaws.Held < ChainLaws.Best ? ChainLaws.Held : Play.Best;
            else if (show)
            {
                float t = ChainLaws.Moment + dt / Play.Seconds;
                if (t >= 1)
                {
                    // the next case, while the stage is dark
                    t -= 1;
                    round++;
                    turned = true;
                }

                ChainLaws.Moment = t;
            }

            Place(rig, dt);
            Play.At(ChainLaws.Moment);
            Give();
        }

        // ---- the tables

        void Fill(LawPlay play)
        {
            int n = Mathf.Min(play.Blades.Count, MostBlades);
            if (play.Blades.Count > MostBlades) Debug.LogError($"[Why] the law {ChainLaws.Law?.id} has {play.Blades.Count} blades, {MostBlades} can be drawn");
            for (int i = 0; i < n; i++)
            {
                LawBlade b = play.Blades[i];
                bladeData[i] = new Vector4(b.At.x, b.At.y, b.At.z, b.Plant);
                bladeData[i + MostBlades] = new Vector4(b.Way.x, b.Way.y, b.Way.z, b.Sun);
                bladeData[i + 2 * MostBlades] = new Vector4((float)b.Is, (float)b.Turns, b.When, b.Chance);
                bladeData[i + 3 * MostBlades] = new Vector4(b.Opens, b.Loose, b.Lands, b.Ends);
                bladeData[i + 4 * MostBlades] = new Vector4(b.To.x, b.To.y, b.To.z, b.Into);
                bladeData[i + 5 * MostBlades] = new Vector4(b.Long, b.Shape, b.Arc, b.High);
            }

            blades.SetPixelData(bladeData, 0);
            blades.Apply(false);
            int m = Mathf.Min(play.Twigs.Count, MostTwigs);
            if (play.Twigs.Count > MostTwigs) Debug.LogError($"[Why] the law {ChainLaws.Law?.id} has {play.Twigs.Count} twigs, {MostTwigs} can be drawn");
            for (int i = 0; i < m; i++)
            {
                LawTwig w = play.Twigs[i];
                twigData[i] = new Vector4(w.End.x, w.End.y, w.End.z, w.Plant);
                twigData[i + MostTwigs] = new Vector4(w.Thick, w.Thin, w.On, w.From);
                twigData[i + 2 * MostTwigs] = new Vector4(w.Start.x, w.Start.y, w.Start.z, w.Grows);
            }

            twigs.SetPixelData(twigData, 0);
            twigs.Apply(false);
            many = new Vector2(n, m);
        }

        Vector2 many;

        void Give()
        {
            LawPlay play = Play;
            const int wide = LawPlay.MostPlants;
            for (int i = 0; i < wide; i++)
            {
                LawPlant p = i < play.PlantCount ? play.Plants[i] : default;
                plantData[i] = new Vector4(p.Foot.x, p.Foot.y, p.Foot.z, p.R0);
                plantData[i + wide] = new Vector4(p.Bend.x, p.Bend.y, p.Bend.z, p.R1);
                plantData[i + 2 * wide] = new Vector4(p.Top.x, p.Top.y, p.Top.z, p.There);
                plantData[i + 3 * wide] = new Vector4(p.Light, p.Sap, p.Dry, p.Shake);
                plantData[i + 4 * wide] = new Vector4(p.Works.x, p.Works.y, p.Works.z, p.Slide);
                plantData[i + 5 * wide] = new Vector4(p.Wide, p.High, p.Lift, p.Leaf);
                plantData[i + 6 * wide] = new Vector4(p.Flare, p.Knots, p.Open, 0);
            }

            plants.SetPixelData(plantData, 0);
            plants.Apply(false);
            const int all = LawPlay.MostFalls + LawPlay.MostGlows;
            for (int i = 0; i < LawPlay.MostFalls; i++)
            {
                LawFall f = i < play.FallCount ? play.Falls[i] : default;
                fallData[i] = new Vector4(f.From.x, f.From.y, f.From.z, f.Wide0);
                fallData[i + all] = new Vector4(f.To.x, f.To.y, f.To.z, f.Wide1);
                fallData[i + 2 * all] = new Vector4((float)f.Is, f.Amount, f.Speed, f.Long);
                fallData[i + 3 * all] = new Vector4(f.Bow.x, f.Bow.y, f.Bow.z, f.Broad);
                fallData[i + 4 * all] = new Vector4(f.Dawn, 0, 0, 0);
            }

            for (int i = 0; i < LawPlay.MostGlows; i++)
            {
                LawGlow g = play.Glows[i];
                fallData[Glows + i] = new Vector4(g.At.x, g.At.y, g.At.z, g.Radius);
                fallData[Glows + i + 2 * all] = new Vector4((float)g.Is, g.Light, 0, 0);
            }

            falls.SetPixelData(fallData, 0);
            falls.Apply(false);
            Shader.SetGlobalTexture(PlantId, plants);
            Shader.SetGlobalTexture(BladeId, blades);
            Shader.SetGlobalTexture(TwigId, twigs);
            Shader.SetGlobalTexture(FallId, falls);
            float t = ChainLaws.Moment, ends = ChainLaws.Held >= 0 ? 1 : Mathf.Clamp01(t / 0.03f) * Mathf.Clamp01((1 - t) / 0.035f);
            Lit = Shown * Mathf.SmoothStep(0, 1, ends) * ChainRoot.Shown;
            Shader.SetGlobalVector(TimeId, new Vector4(t, Lit, many.x, many.y));
            Shader.SetGlobalVector(LampId, play.Lamp);
            // on a phone the ground runs from edge to edge, however short the screen
            float half = play.W * 1.08f;
            if (upright) half = Mathf.Max(half, 1.04f * 540 / Lies(true).unit);
            Shader.SetGlobalVector(EarthId, new Vector4(half, play.Depth, play.Earth, play.FallCount));
            Shader.SetGlobalVector(HeaveId, play.Heave);
            Shader.SetGlobalVector(MoreId, play.More);
            Shader.SetGlobalVector(RiftId, play.Rift);
            Shader.SetGlobalVector(MovesId, new Vector4(-play.Sunk, play.Dusk, 0, 0));
        }
    }
}
