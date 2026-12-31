using UnityEngine;
using UnityEngine.InputSystem;

namespace Why.Frontier
{
    /// <summary>
    /// The frontier's place and moment: where the human branch ends (Now, on the unrolled-by-nothing path) the present
    /// opens as land. It lies south of Now, west to the left and north toward the clock, so a camera that looks north sees
    /// the world the right way up with the whole past behind it; toward the viewer is the future.
    ///
    /// Main thread. The ground layer (first of the frontier's layers) drives it once a frame.
    /// </summary>
    public static class FrontierRoot
    {
        /// <summary>Root of everything on the frontier: its object space is frontier space.</summary>
        public static Transform Transform { get; private set; }

        public static FrontierLand Land { get; private set; }

        public static bool Ready => Transform != null && Land != null;

        /// <summary>The year the land shows (2026: today).</summary>
        public static float Year { get; private set; } = FrontierState.Today;

        /// <summary>The year asked for; <see cref="Year"/> glides there.</summary>
        public static float WantYear { get; set; } = FrontierState.Today;

        static Measure measure;

        /// <summary>What the lands are as large as: they flow there from what they were.</summary>
        public static Measure Measure
        {
            get => measure;
            set
            {
                if (measure == value) return;
                measure = value;
                System.Array.Copy(mix, mixWas, mix.Length);
                turning = 0;
                MeasureChanged?.Invoke(value);
            }
        }

        public static event System.Action<Measure> MeasureChanged;

        /// <summary>How much of the map is as large as a measure now, 0 to 1.</summary>
        public static float Shown(Measure m) => mix[(int)m];

        /// <summary>Seconds since the Soviet Union ended before one's eyes, NaN while that lies further back.</summary>
        public static float SinceBreak { get; private set; } = float.NaN;

        const float TurnSeconds = 1.6f, BreakSeconds = 1.5f, BreakShown = 6;

        static readonly float[] mix = new float[PowerShares.Count + 1], mixWas = new float[mix.Length], mixWant = new float[mix.Length];
        static float turning = 1, parted = 1;

        /// <summary>Where the sea stands now, in steps (0: at nothing owned); it glides to <see cref="FrontierState.Sea"/>.</summary>
        public static float Sea { get; private set; }

        /// <summary>Where the goal's shore stands now, in steps (0: none); it glides to <see cref="FrontierState.Goal"/>.</summary>
        public static float Goal { get; private set; }

        /// <summary>How far heights have turned from steps of ten (0) to true height (1).</summary>
        public static float True { get; private set; }

        /// <summary>How present the present is: 1 on the clock's own path, 0 where a view unrolls time.</summary>
        public static float Open { get; private set; }

        /// <summary>How present the lands are: they go while the present is seen another way (<see cref="FrontierMode"/>).</summary>
        public static float Presence { get; private set; }

        /// <summary>The map is not there, and was not in the last frame either: what is drawn on it may rest. In its first frame without it each layer puts its words away.</summary>
        public static bool Away { get; private set; } = true;

        /// <summary>The camera's target in frontier space, its distance, and the pixels a unit covers at distance 1.</summary>
        public static Vector3 Focus { get; private set; }

        public static float Distance { get; private set; } = 10;
        public static float PixelsAtOne { get; private set; } = 1300;

        /// <summary>The tile under (or nearest) the focus.</summary>
        public static int FocusTile { get; private set; } = -1;

        /// <summary>
        /// The frontier has the screen: the camera looks at its lands, or is on its way into its view. The clock's title, key,
        /// track, number keys and names step aside while it is true, and its lines and surfaces step back
        /// (<see cref="Back"/>). A tour keeps the screen for itself.
        /// </summary>
        public static bool Here { get; private set; }

        /// <summary>
        /// How far the clock has stepped back, 0 to 1: nothing at the world's distance, where the lives of the past run into
        /// the lands, nearly all of it over one land, where its lines would only cross the mountains.
        /// </summary>
        public static float Back { get; private set; }

        /// <summary>
        /// How much there is of everything that stands round the lands and runs between them (walls, fleets, roads, stones, straits), 0 to 1: none
        /// of it where one sees all lands at once and asks how large each of them is, all of it from closer.
        /// </summary>
        public static float Between { get; private set; } = 1;

        /// <summary>
        /// How much of today's order holds in the year shown, 1 to 0: up to today all of it, ten years on none. Nobody knows the coasts of a
        /// later year, so nothing may stand on them as firm as a wall.
        /// </summary>
        public static float Firm => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FrontierState.Today, FrontierState.Today + 10, Year));

        /// <summary>How far what is told of today's states holds in the year shown: how their gates stand, what they buy for a person a day.</summary>
        public static float Known => 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2, 4, Mathf.Abs(Year - FrontierState.Today)));

        /// <summary>The view the present opens into.</summary>
        public const string View = "frontier";

        /// <summary>
        /// <see cref="Distance"/> as a 16:9 screen would have it for the same width of land: a narrower screen stands further
        /// back to show as much. Over a tall screen's map, which is looked at from the south-west and from nearer, as if it still
        /// stood where it saw the lands side by side.
        /// </summary>
        internal static float Across => Distance * Mathf.Clamp(ScreenLayout.Aspect * 9f / 16f, 0.25f, 1) *
            (ScreenLayout.IsPortrait && FrontierMode.Now == Mode.Where ? FrontierView.TallNearer : 1);

        // it takes the screen from nearer than the first distance and gives it back past the second; in its own view past the third
        const float NearFrom = 13f, FarFrom = 15f, OwnFrom = 22f;

        // the clock starts to step back here and has gone there; a trace of it stays
        const float BackFrom = 9f, BackTo = 4.5f, BackMost = 0.93f;

        // in the present's own view it stands back from the first: its shells and bands would shine through the words before them.
        // Seen from the south-west, on a tall screen, they would lie at the left right under the ruler: there nothing of it is left
        const float BackLeast = 0.5f, BackLeastTall = 1f;

        // behind the tree of causes nothing of it is left: the tree draws its own sign of where all this comes from
        const float BackWhy = 1f;

        // what runs between the lands is gone from here on and whole there
        const float QuietFrom = 8.5f, WholeTo = 5.5f;

        static readonly int BackId = Shader.PropertyToID("_WhyBack");

        /// <summary>Raised after the year changed what the land shows; places on the ground must be asked for again.</summary>
        public static int Version { get; private set; }

        // the lands' layout spans about x -5.7..6.4 and z -2.8..2.8 (land.py): centred on the streams' fan, its north coast just south of Now
        static readonly Vector3 Place = new Vector3(5.5f, 0f, -11.95f);

        static Transform[] tileSpaces;
        static float turned, asked = FrontierState.Today, lastGeoScale;   // the year that was asked for a frame ago

        /// <summary>
        /// The space of a tile: x and z are the files' u and v (world units at the 2025 size, from the tile's centre), y is
        /// a height in steps. It moves, grows and eases with the land, so what is built in it stays in place in every year
        /// and at every zoom. It knows nothing of true height: what is built in it fades as <see cref="True"/> rises, or its
        /// shader turns its heights (FrShown).
        /// </summary>
        public static Transform TileSpace(int tile) => tileSpaces[tile];

        /// <summary>A place of a tile (u, v at the 2025 size) at a height in steps, in world space.</summary>
        public static Vector3 WorldAt(int tile, float u, float v, float steps) =>
            ToWorld(Land.PointAt(tile, Land.Scaled(tile, u, v), steps));

        /// <summary>The ground at a place of a tile (u, v at the 2025 size), in world space.</summary>
        public static Vector3 WorldGround(int tile, float u, float v) => ToWorld(Land.Point(tile, Land.Scaled(tile, u, v)));

        public static void Create(Transform graph, FrontierLand land)
        {
            GameObject go = new GameObject("Frontier");
            go.transform.SetParent(graph, false);
            go.transform.localPosition = Place;
            Transform = go.transform;
            Land = land;
            FrontierWorldLands.Use(null);
            land.Stir = null;
            FrontierGlobe.Reset();
            Year = WantYear = asked = FrontierState.Today;
            Perch = null;
            Touch = null;
            Open = Presence = 0;
            Sea = Goal = True = turned = Back = 0;
            Between = 1;
            measure = Measure.Power;
            MeasureChanged = null;
            for (int m = 0; m < mix.Length; m++) mix[m] = mixWas[m] = m == 0 ? 1 : 0;
            turning = parted = 1;
            SinceBreak = float.NaN;
            home = -1;
            near = 1;
            shift = residue = Vector2.zero;
            owed = payTime = 0;
            jumped = false;
            liftWas = crowdHome = float.NaN;
            Here = false;
            shape = ScreenLayout.OrientationVersion;
            reshaping = null;
            Shader.SetGlobalFloat(BackId, 0);
            FocusTile = -1;
            FrontierView.Set();
            tileSpaces = new Transform[land.Tiles.Count];
            for (int i = 0; i < tileSpaces.Length; i++)
            {
                Transform t = new GameObject("Tile " + land.Tiles[i].id).transform;
                t.SetParent(go.transform, false);
                tileSpaces[i] = t;
            }

            PlaceTiles();
        }

        static void PlaceTiles()
        {
            for (int i = 0; i < tileSpaces.Length; i++)
            {
                Vector2 c = Land.Centre(i);
                float g = Land.Grow(i);
                tileSpaces[i].localPosition = new Vector3(c.x, 0, c.y);
                tileSpaces[i].localScale = new Vector3(g, FrontierLaw.StepHeight * Land.Lift, g);
            }
        }

        /// <summary>
        /// Lets the camera rest on what stands in the air: asked with a world point and the height of the ground there, it gives the
        /// height of what is above it. Set by the part that has bodies in the air; null: the ground.
        /// </summary>
        public static System.Func<Vector3, float, float> Perch;

        /// <summary>The same for a ray: what it meets before the ground (asked with the ground's point, null where it misses).</summary>
        public static System.Func<Ray, Vector3?, Vector3?> Touch;

        static readonly System.Func<Ray, Vector3?> hit = Hit;
        static readonly System.Func<Vector3, float> floor = FloorAt;

        /// <summary>Ground under a world ray while the frontier is there (<see cref="CameraRig.Ground"/>).</summary>
        static Vector3? Hit(Ray world)
        {
            if (Presence < 0.5f) return null;
            Ray r = new Ray(ToFrontier(world.origin), Transform.InverseTransformDirection(world.direction));
            Vector3? hit = Land.Raycast(r);
            // the sea beyond the lands is not a place to go
            Vector3? ground = !hit.HasValue || Mathf.Abs(hit.Value.x - 0.4f) > 9f || Mathf.Abs(hit.Value.z - 0.1f) > 6f ? (Vector3?)null : ToWorld(hit.Value);
            return Touch != null ? Touch(world, ground) : ground;
        }

        /// <summary>Height of the ground under a world point, NaN away from the frontier (<see cref="CameraRig.Floor"/>).</summary>
        static float FloorAt(Vector3 world)
        {
            if (Presence < 0.5f) return float.NaN;
            Vector3 p = ToFrontier(world);
            if (Mathf.Abs(p.x - 0.4f) > 9f || Mathf.Abs(p.z - 0.1f) > 6f) return float.NaN;
            float y = ToWorld(new Vector3(p.x, Land.GroundAt(new Vector2(p.x, p.z)), p.z)).y;
            return Perch != null ? Perch(world, y) : y;
        }

        // ---------------------------------------------------------------- near a land

        // An American has seven times the ground's side of an Indian. That is the message from afar, and there it is exact. Among people, where
        // one sees only one land, the whole map has drawn together or apart round that land so far that its people stand as close as ever:
        // everything that is drawn among people is made for that, and a person is as large as any other.
        const float NearStarts = 0.13f, NearWhole = 0.018f;

        /// <summary>How far the map has drawn together, 0 to 1: even in the logarithm of the distance and soft at both ends, so that coming closer always makes things larger.</summary>
        static float Nearness(float distance)
        {
            const float soft = 0.2f;
            float t = Mathf.InverseLerp(Mathf.Log(NearStarts), Mathf.Log(NearWhole), Mathf.Log(Mathf.Max(distance, 1e-5f)));
            return t < soft ? t * t / (2 * soft * (1 - soft)) : t < 1 - soft ? (t - 0.5f * soft) / (1 - soft) : 1 - (1 - t) * (1 - t) / (2 * soft * (1 - soft));
        }

        static int home = -1;                                 // the land the map draws together round
        static float near = 1, owed;                          // how large the map is against the far one, and (in its logarithm) what it still owes to a change of home
        static Vector2 shift, residue;
        static float payTime, paid, owedAll;                  // over a flight's length, how much of that is paid back, and what it all was
        static Vector2 residueAll;
        static bool jumped;

        /// <summary>How the map stands while the camera is so near to a tile.</summary>
        static float Stand(int tile, float distance, out Vector2 shift)
        {
            Vector2 at = Land.Lies(tile, out float side);
            float s = Mathf.Pow(Land.PersonSide / side, Nearness(distance));
            shift = at * (1 - s);
            return s;
        }

        /// <summary>
        /// Where a tile will lie once the camera has come so near to it and the years and sizes asked for are there: its centre, its growth
        /// against 2025.
        /// </summary>
        public static Vector2 Arrival(int tile, float distance, out float grow)
        {
            for (int m = 0; m < mixWant.Length; m++) mixWant[m] = m == (int)measure ? 1 : 0;
            Vector2 centre = Land.Will(tile, WantYear, mixWant, out grow, out float side);
            grow *= Mathf.Pow(Land.PersonSide / side, Nearness(distance));
            return centre;
        }

        /// <summary>
        /// Stands the map for a moment as it will stand once the camera has come so near to a tile, for whoever reckons there what is not
        /// drawn yet. <see cref="Restore"/> follows in the same frame.
        /// </summary>
        public static void Pretend(int tile, float distance)
        {
            if (float.IsNaN(liftWas)) liftWas = Land.Lift;
            float s = Stand(tile, distance, out Vector2 o);
            Land.Bring(s, o);
            Land.Lift = LiftAt(distance);
        }

        public static void Restore()
        {
            if (float.IsNaN(liftWas)) return;
            Land.Bring(near, shift);
            Land.Lift = liftWas;
            liftWas = float.NaN;
        }

        static float liftWas = float.NaN;

        /// <summary>
        /// Flies to a pose found among the lands as they stand now. They may stand otherwise once the camera is there: the pose goes to where
        /// its place will be, and is given back.
        /// </summary>
        public static CameraPose Fly(CameraRig rig, CameraPose pose, float seconds)
        {
            if (!Ready || FrontierMode.Now != Mode.Where)
            {
                Restore();
                rig.FlyTo(pose, seconds);
                return pose;
            }

            Vector3 p = ToFrontier(pose.Target);
            Vector2 at = new Vector2(p.x, p.z);
            int tile = Land.NearestTile(at);
            Vector2 c = Arrival(tile, pose.Distance, out float grow);
            at = c + (at - Land.Centre(tile)) * (grow / Land.Grow(tile));
            pose.Target = ToWorld(new Vector3(at.x, p.y * LiftAt(pose.Distance) / Mathf.Max(1e-4f, Land.Lift), at.y));
            Arrive(rig, pose, seconds, tile);
            return pose;
        }

        /// <summary>Flies to a pose that was found for the lands as they will stand there (<see cref="Pretend"/>), at a tile.</summary>
        public static void Arrive(CameraRig rig, CameraPose pose, float seconds, int tile)
        {
            rig.FlyTo(pose, seconds);
            Restore();
            home = tile;
            jumped = seconds <= 0;
            payTime = 0.9f * seconds;                         // all is in place a moment before the camera is
            Owe();
        }

        /// <summary>Flies back to a pose the camera once had, among the lands as they stood round it then.</summary>
        public static void Return(CameraRig rig, CameraPose pose, float seconds)
        {
            Vector3 p = ToFrontier(pose.Target);
            int tile = Mathf.Max(home, 0);
            for (int i = 0; i < Land.Tiles.Count; i++)
            {
                Pretend(i, pose.Distance);
                if (Land.NearestTile(new Vector2(p.x, p.z)) == i) tile = i;
            }

            Arrive(rig, pose, seconds, tile);
        }

        /// <summary>Draws the map together round the land the camera is near to, or lets it go again.</summary>
        static void Approach(CameraRig rig, float dt)
        {
            if (jumped || home < 0) owed = payTime = 0;
            if (jumped || home < 0) residue = Vector2.zero;
            int under = Land.NearestTile(new Vector2(Focus.x, Focus.z));
            bool pulls = Mouse.current != null && Mouse.current.leftButton.isPressed;
            if (home < 0) home = under;
            else if (under != home && !rig.Flying && !pulls && !jumped)
            {
                home = under;
                payTime = 0;
                Owe();
            }

            if (payTime > 0 && !rig.Flying) payTime = 0;
            if (payTime > 0)
            {
                paid = Mathf.Min(1, paid + dt / payTime);
                float still = 1 - Mathf.SmoothStep(0, 1, paid);
                owed = owedAll * still;
                residue = residueAll * still;
            }
            else
            {
                float ease = Mathf.Exp(-7 * dt);
                owed = Mathf.Abs(owed) < 1e-4f ? 0 : owed * ease;
                residue = residue.sqrMagnitude < 1e-10f ? Vector2.zero : residue * ease;
            }

            near = Stand(home, Distance, out Vector2 o) * Mathf.Exp(owed);
            shift = o + residue;
        }

        /// <summary>The map would jump to its new home: what is missing is paid back in a moment, or over the flight that goes there.</summary>
        static void Owe()
        {
            float s = Stand(home, Distance, out Vector2 o);
            owed = owedAll = Mathf.Log(near / s);
            residue = residueAll = shift - o;
            paid = 0;
        }

        /// <summary>The place one looks at, or while the wheel turns the one under the pointer, which is to stay where it is while the lands move.</summary>
        struct Hold
        {
            public int Tile;
            public Vector2 At;
            public float Steps;
            public Vector3 Was;
        }

        static Hold Held(CameraRig rig)
        {
            Vector3 p = ToFrontier(rig.Pose.Target);
            if (Mouse.current != null && rig.UserActive && Mathf.Abs(Mouse.current.scroll.ReadValue().y) > 0.01f && rig.XrOrigin == null)
            {
                Vector3? hit = Hit(rig.Cam.ScreenPointToRay(Mouse.current.position.ReadValue()));
                if (hit.HasValue) p = ToFrontier(hit.Value);
            }

            Hold h = new Hold { Was = p, Tile = Land.NearestTile(new Vector2(p.x, p.z)) };
            h.At = (new Vector2(p.x, p.z) - Land.Centre(h.Tile)) / Land.Grow(h.Tile);
            h.Steps = p.y / Mathf.Max(1e-4f, Land.Lift);
            return h;
        }

        /// <summary>Moves the camera along with the place it held; from the world's distance it stays where it is.</summary>
        static void Carry(CameraRig rig, in Hold h)
        {
            float with = 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(2.4f, 6, Distance));
            if (with <= 0) return;
            Vector2 at = Land.Centre(h.Tile) + h.At * Land.Grow(h.Tile);
            Vector3 by = with * (new Vector3(at.x, h.Steps * Land.Lift, at.y) - h.Was);
            Carried = Transform.TransformVector(by);
            if (Carried.sqrMagnitude < 1e-16f) return;
            CameraPose p = rig.Pose;
            p.Target += Carried;
            rig.SetPose(p);
        }

        /// <summary>How far the camera went along with the lands this frame (world space).</summary>
        public static Vector3 Carried { get; private set; }

        /// <summary>How high the lands are drawn from a camera's distance: whole mountains far off, a third as steep among people (a slope must be walkable to the eye).</summary>
        public static float LiftAt(float distance) =>
            Mathf.Lerp(0.34f, 1.3f, Mathf.Pow(Mathf.InverseLerp(Mathf.Log(0.3f), Mathf.Log(8f), Mathf.Log(distance)), 2.6f));

        public static Vector3 ToWorld(Vector3 frontier) => Transform.TransformPoint(frontier);
        public static Vector3 ToFrontier(Vector3 world) => Transform.InverseTransformPoint(world);

        static bool HasScreen(CameraRig rig)
        {
            if (CauseGraph.CgState.On || Director.Genesis.SpiralActive) return false;
            bool turned = shape != ScreenLayout.OrientationVersion;
            shape = ScreenLayout.OrientationVersion;
            GraphRoot root = GraphRoot.Instance;
            if (root == null || root.TourActive || Open < 0.5f) return false;
            // in the frame of a turn the camera still stands as the old shape wanted it: by that the present may keep the screen, but not take it
            if (turned && !Here) return false;
            bool own = root.CurrentPreset != null && root.CurrentPreset.Id == View;
            // a turned window: until the camera has arrived where the new shape is seen from, it stands as for the old one (upright, far off
            // to leave a card room). The present does not go for that, and what is picked stays; come by the wheel, one is not flown out
            if (turned && Here && !root.Leaves && !rig.Leaving) reshaping = root.CurrentPreset;
            else if (!rig.Flying) reshaping = null;
            if (reshaping != null && reshaping == root.CurrentPreset) return true;
            if (own && rig.Flying) return true;
            // passing by is no visit: the opening's camera rides over the lands, and so may a flight to another view
            if (GraphReveal.On || (!own && rig.Flying && !Here)) return false;
            // the other ways of seeing stand over the same place and are higher and deeper: they keep the screen in their own view
            // (what stood before the tree is seen from further off than the tree; the camera has only begun to come back when it goes)
            bool before = ChainScene.Before || Here && ChainScene.Since < 0.5f;
            if (own && FrontierMode.Now != Mode.Where) return (rig.Pose.Target - Transform.position).sqrMagnitude < 40f * 40f && Across < (before ? 1.6f : 1) * OwnFrom;
            // in a window nearly square, but still a wide one, the clock's first view (24 away) would by its breadth alone be near enough
            if (!own && !ScreenLayout.IsPortrait && Distance > (Here ? 22f : 20.5f)) return false;
            // upright the whole clock is narrow enough wherever its middle is moved to, as a stop of the tour moves it: it keeps the screen until somebody comes nearer
            if (!own && !Here && ScreenLayout.IsPortrait && root.CurrentPreset?.Id == "overview" && Distance > 0.85f * root.CurrentPreset.Pose().Distance) return false;
            return Mathf.Abs(Focus.x - 0.4f) < 9f && Mathf.Abs(Focus.z - 0.1f) < 6.5f &&
                   Across < (own ? OwnFrom : Here ? FarFrom : NearFrom);
        }

        /// <summary>The shape of the screen when that was last asked; and the view under which it turned, while the camera is under way to the new one.</summary>
        static int shape;

        static ViewPreset reshaping;

        static readonly Plane[] frame = new Plane[6];

        /// <summary>Whether any of the water can be in the frame: its mirror costs the card near a millisecond wherever it is on.</summary>
        static bool WaterInSight(Camera cam)
        {
            if (cam == null) return false;
            GeometryUtility.CalculateFrustumPlanes(cam, frame);
            // the sea's plane (FrontierGroundLayer), with room for the money it may stand at
            return GeometryUtility.TestPlanesAABB(frame, new Bounds(Place + new Vector3(0.4f, 0.6f, 0.1f), new Vector3(19, 1.6f, 8.6f)));
        }

        // ---------------------------------------------------------------- where nobody is

        /// <summary>So near that the sea can fill the whole picture; so long the wheel has rested before the eye goes on to people.</summary>
        const float AshoreFrom = 1.5f, Rested = 0.35f;

        static float nearer = float.NaN, rest = -1;

        /// <summary>Whether anybody stands in what the camera sees: there is land under one of a spread of places in the middle of the screen.</summary>
        public static bool Peopled(Camera cam)
        {
            if (cam == null || Land == null || Distance >= AshoreFrom) return true;
            for (int y = 0; y < 4; y++)
            {
                for (int x = 0; x < 5; x++)
                {
                    Vector3? hit = Hit(cam.ScreenPointToRay(new Vector2((0.2f + 0.15f * x) * cam.pixelWidth, (0.3f + 0.12f * y) * cam.pixelHeight)));
                    if (!hit.HasValue) continue;
                    Vector3 p = ToFrontier(hit.Value);
                    if (Land.TileAt(new Vector2(p.x, p.z), out _, out _) >= 0) return true;
                }
            }

            return false;
        }

        /// <summary>The wheel that has come down on the open sea goes on to the nearest people.</summary>
        static void Ashore(CameraRig rig)
        {
            float d = rig.Pose.Distance;
            if (rig.UserActive && !rig.Flying && d < nearer * 0.999f) rest = Rested;
            nearer = d;
            if (rest < 0 || Presence < 0.5f || FrontierMode.Now != Mode.Where || Mouse.current != null && Mouse.current.leftButton.isPressed) return;
            rest -= GraphTime.Delta;
            if (rest >= 0 || rig.Flying || Peopled(rig.Cam)) return;
            Vector2 from = new Vector2(Focus.x, Focus.z);
            // ring by ring outward, to the first on which there is land well inside its coast, so that it fills part of the picture
            float step = Mathf.Clamp(0.25f * Distance, 0.02f, 0.2f), inside = Mathf.Min(0.15f * Distance, 0.04f);
            for (float r = step; r < 8; r += step)
            {
                int ways = Mathf.Clamp(Mathf.CeilToInt(2 * Mathf.PI * r / step), 16, 64);
                Vector2 best = default;
                float deepest = inside;
                for (int i = 0; i < ways; i++)
                {
                    float a = 2 * Mathf.PI * i / ways;
                    Vector2 q = from + r * new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                    float coast = Land.Coast(q, out _);
                    if (coast <= deepest) continue;
                    deepest = coast;
                    best = q;
                }

                if (deepest <= inside) continue;
                CameraPose pose = rig.Pose;
                pose.Target = ToWorld(new Vector3(best.x, Land.GroundAt(best), best.y));
                rig.FlyTo(pose, 0.9f);
                return;
            }
        }

        /// <summary>One frame: the year glides, the focus follows the camera, the ground settles as the camera comes down.</summary>
        public static void Tick(CameraRig rig)
        {
            float dt = GraphTime.Delta;
            bool here = !CauseGraph.CgState.On && GraphWarp.Current.Unroll < 0.02f && (!GraphReveal.On || GraphReveal.Front > GraphReveal.Length), moves = false;   // while the graph grows, not before it has come to the present
            Open = Mathf.MoveTowards(Open, here ? 1 : 0, dt * (here ? 1.2f : 3f));
            FrontierMode.Tick();
            FrontierGlobe.Tick(dt);
            // G wraps/unwraps the West-to-East economic map into a 3D globe (model view state)
            if (Here && FrontierMode.Now == Mode.Where && !UI.HudKit.TypingInField() && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
                FrontierGlobe.Toggle();
            FrontierView.Set();
            bool gone = Presence <= 0;
            float mapShare = PersonDrivesLayer.CleanMode && PersonRoot.Open > 0.01f ? 0f
                : ChainRoot.Assembling ? 1f - Mathf.SmoothStep(0.28f, 0.88f, ChainRoot.Assemble) : FrontierMode.Shown(Mode.Where);
            Presence = Open * mapShare;
            Away = Presence <= 0 && gone;
            Carried = Vector3.zero;
            Focus = ToFrontier(rig.Pose.Target);
            Distance = Mathf.Max(1e-4f, rig.Pose.Distance);
            bool holds = Presence > 0.5f && !rig.Flying && !jumped && home >= 0 && !(Mouse.current != null && Mouse.current.leftButton.isPressed && rig.UserActive);
            Hold held = holds ? Held(rig) : default;
            // while the years run the lands go with them, so that the year one reads is the year one sees; to a year far off they glide
            float ran = Mathf.Abs(WantYear - asked);
            asked = WantYear;
            if (Mathf.Abs(Year - WantYear) > 1e-3f)
            {
                float was = Year, step = Mathf.Max(4f, 2.5f * Mathf.Abs(WantYear - Year)) * dt + (ran < 0.6f ? ran : 0);
                Year = Mathf.MoveTowards(Year, WantYear, step);
                if (was < Land.Until && Year >= Land.Until) SinceBreak = 0;
                if (Year < Land.Until) SinceBreak = float.NaN;
            }

            SinceBreak = SinceBreak > BreakShown ? float.NaN : SinceBreak + dt;
            float part = Year < Land.Until ? 0 : 1;
            if (jumped) parted = part;
            if (parted != part)
            {
                parted = Mathf.MoveTowards(parted, part, dt / BreakSeconds);
                moves = true;
            }

            if (turning < 1)
            {
                turning = jumped ? 1 : Mathf.MoveTowards(turning, 1, dt / TurnSeconds);
                float e = Mathf.SmoothStep(0, 1, turning);
                for (int m = 0; m < mix.Length; m++) mix[m] = Mathf.Lerp(mixWas[m], m == (int)measure ? 1 : 0, e);
                moves = true;
            }

            float glide = 1 - Mathf.Exp(-9f * dt);
            Sea = Mathf.Abs(FrontierState.Sea - Sea) < 1e-3f ? FrontierState.Sea : Mathf.Lerp(Sea, FrontierState.Sea, glide);
            Goal = FrontierState.Goal <= 0 ? 0 : Mathf.Lerp(Goal <= 0 ? FrontierState.Goal : Goal, FrontierState.Goal, glide);
            float turn = Mathf.MoveTowards(turned, FrontierState.TrueHeight ? 1 : 0, dt * 0.6f);
            bool turns = turn != turned;
            if (turns)
            {
                turned = turn;
                True = Mathf.SmoothStep(0, 1, turn);
            }

            moves |= FrontierWorldLands.Tick(Land, FrontierFutureLayer.World, Year, jumped ? 9 : dt);
            if (FrontierGlobe.GeoMoving || Mathf.Abs(FrontierGlobe.GeoScale - lastGeoScale) > 1e-4f)
            {
                lastGeoScale = FrontierGlobe.GeoScale;
                moves = true;
            }
            if (moves || Land.Year != Mathf.Clamp(Year, Land.FirstYear, Land.LastYear))
            {
                Land.Show(Year, mix, Mathf.SmoothStep(0, 1, parted));
                moves = true;
            }

            float nearWas = near;
            Vector2 shiftWas = shift;
            Approach(rig, dt);
            if (Mathf.Abs(near - nearWas) > 1e-6f * nearWas || (shift - shiftWas).sqrMagnitude > 1e-14f || jumped)
            {
                Land.Bring(near, shift);
                moves = true;
            }

            float lift = LiftAt(Distance) * Mathf.Lerp(0.02f, 1f, FrontierGlobe.Spikes);
            // where people stand far apart one is still among them from further off: there the ground bears the richest as well
            float among = Mathf.Log(Distance) + (float.IsNaN(crowdHome) ? 0 : Mathf.Log(Land.PersonSide) - crowdHome);
            float end = Mathf.Lerp(4.3f, 3.0f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Log(0.03f), Mathf.Log(0.6f), among)));
            float debt = Mathf.Lerp(1f, 0.10f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Log(0.15f), Mathf.Log(1.5f), Mathf.Log(Distance))));
            if (Mathf.Abs(lift - Land.Lift) > 1e-4f || Mathf.Abs(end - FrontierLaw.GroundEnd) > 1e-4f || Mathf.Abs(debt - FrontierLaw.DebtDepth) > 1e-4f)
            {
                Land.Lift = lift;
                FrontierLaw.GroundEnd = end;
                FrontierLaw.DebtDepth = debt;
                moves = true;
            }

            if (moves || turns)
            {
                Version++;
                PlaceTiles();
                if (holds) Carry(rig, held);
                Focus = ToFrontier(rig.Pose.Target);
            }

            Crowd(dt);
            Ashore(rig);
            jumped = false;
            rig.Ground = Presence > 0.5f ? hit : null;
            rig.Floor = Presence > 0.5f ? floor : null;
            Camera cam = rig.Cam;
            PixelsAtOne = cam != null ? cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f)) : 1300;
            FocusTile = Land.NearestTile(new Vector2(Focus.x, Focus.z));
            Here = HasScreen(rig);
            GraphRoot.Instance.Mirror = Presence > 0.02f && True < 0.98f && FrontierGlobe.Globe < 0.05f && (Here || Across < 2 * FarFrom) && WaterInSight(cam);
            Between = Mathf.MoveTowards(Between, 1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(WholeTo, QuietFrom, Across)), 1.5f * dt);
            bool own = GraphRoot.Instance.CurrentPreset != null && GraphRoot.Instance.CurrentPreset.Id == View;
            float over = Mathf.Max(!own ? 0 : ScreenLayout.IsPortrait ? BackLeastTall : BackLeast, BackMost * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(BackFrom, BackTo, Across)));
            float back = FrontierGlobe.Globe > 0.01f ? 1f : Here ? Mathf.Lerp(over, BackWhy, Mathf.Clamp01(FrontierMode.Shown(Mode.Why) + FrontierMode.Shown(Mode.Next))) : 0;
            if (FrontierGlobe.Globe > 0.01f)
            {
                Back = 1f;
                Shader.SetGlobalFloat(BackId, 1f);
            }
            else if (back != Back)
            {
                Back = Mathf.MoveTowards(Back, back, dt * 1.6f);
                Shader.SetGlobalFloat(BackId, Back);
            }
        }

        /// <summary>
        /// The side of a patch by which it is reckoned how many people a light stands for: the same for all lands, or a light in one would
        /// be more people than a light in the other. From afar that of the closest crowds, so that they are crowds and no glare; closer that
        /// of the land one has come to, whose people clothe its ground at every distance.
        /// </summary>
        public static float CrowdSide { get; private set; } = 1e-4f;

        // where all lands are seen together, and where one alone is
        const float CrowdFar = 0.42f, AllFrom = 9f, OneFrom = 1.8f;

        static float crowdHome = float.NaN;

        /// <summary>A new land under the camera has people of its own room: the number goes there in a moment.</summary>
        static void Crowd(float dt)
        {
            float mine = Mathf.Log(Land.Side(Mathf.Max(home, 0)));
            crowdHome = float.IsNaN(crowdHome) || jumped ? mine : Mathf.Lerp(crowdHome, mine, 1 - Mathf.Exp(-4 * dt));
            float one = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Log(AllFrom), Mathf.Log(OneFrom), Mathf.Log(Distance)));
            CrowdSide = Mathf.Exp(Mathf.Lerp(Mathf.Log(CrowdFar * Land.PersonSide), crowdHome, one));
        }

        /// <summary>
        /// Whether one is so near that each light where the camera looks is drawn as a head (FrPeople.shader, from 8 of its own pixels on).
        /// </summary>
        public static bool HeadsStand
        {
            get
            {
                if (Land == null || FocusTile < 0) return false;
                float dots = Mathf.Max(1, Mathf.Min(Screen.width, Screen.height) / 1080f);
                return Land.Side(FocusTile) * PixelsAtOne / (dots * Distance) > 11;
            }
        }

        /// <summary>People one light stands for where the camera looks: the finest level whose lights stand apart there.</summary>
        public static double PeoplePerLight
        {
            get
            {
                if (Land == null) return 0;
                float side = CrowdSide * PixelsAtOne / Distance;
                int level = 0;
                while (level < 12 && side * (1 << level) < 2.6f) level++;
                return System.Math.Pow(4, level);
            }
        }
    }
}
