using UnityEngine;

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

        /// <summary>The view the present opens into.</summary>
        public const string View = "frontier";

        /// <summary>
        /// <see cref="Distance"/> as a 16:9 screen would have it for the same width of land: a narrower screen stands further
        /// back to show as much.
        /// </summary>
        static float Across => Distance * Mathf.Clamp(ScreenLayout.Aspect * 9f / 16f, 0.25f, 1);

        // it takes the screen from nearer than the first distance and gives it back past the second; in its own view past the third
        const float NearFrom = 13f, FarFrom = 15f, OwnFrom = 22f;

        // the clock starts to step back here and has gone there; a trace of it stays
        const float BackFrom = 9f, BackTo = 4.5f, BackMost = 0.93f;

        // in the present's own view it stands back from the first: its shells and bands would shine through the words before them
        const float BackLeast = 0.5f;

        // behind the mountain of causes there is only the trace of it: the mountain draws its own sign of where all this comes from
        const float BackWhy = 0.985f;

        static readonly int BackId = Shader.PropertyToID("_WhyBack");

        /// <summary>Raised after the year changed what the land shows; places on the ground must be asked for again.</summary>
        public static int Version { get; private set; }

        // the lands' layout spans x -5.9..6.7 and z -2.9..3.2 (land.py): centred on the streams' fan, its north coast just south of Now
        static readonly Vector3 Place = new Vector3(5.5f, 0f, -11.95f);

        static Transform[] tileSpaces;
        static float turned;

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
            Year = WantYear = FrontierState.Today;
            Perch = null;
            Touch = null;
            Open = Presence = 0;
            Sea = Goal = True = turned = Back = 0;
            Here = false;
            Shader.SetGlobalFloat(BackId, 0);
            FocusTile = -1;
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

        /// <summary>How high the lands are drawn from a camera's distance: whole mountains far off, a third as steep among people (a slope must be walkable to the eye).</summary>
        public static float LiftAt(float distance) =>
            Mathf.Lerp(0.34f, 1.3f, Mathf.Pow(Mathf.InverseLerp(Mathf.Log(0.3f), Mathf.Log(8f), Mathf.Log(distance)), 2.6f));

        public static Vector3 ToWorld(Vector3 frontier) => Transform.TransformPoint(frontier);
        public static Vector3 ToFrontier(Vector3 world) => Transform.InverseTransformPoint(world);

        static bool HasScreen(CameraRig rig)
        {
            GraphRoot root = GraphRoot.Instance;
            if (root == null || root.TourActive || Open < 0.5f) return false;
            bool own = root.CurrentPreset != null && root.CurrentPreset.Id == View;
            if (own && rig.Flying) return true;
            // passing by is no visit: the opening's camera rides over the lands, and so may a flight to another view
            if (GraphReveal.On || (!own && rig.Flying && !Here)) return false;
            // the other ways of seeing stand over the same place and are higher and deeper: they keep the screen in their own view
            if (own && FrontierMode.Now != Mode.Where) return (rig.Pose.Target - Transform.position).sqrMagnitude < 18f * 18f && Across < 1.6f * OwnFrom;
            return Mathf.Abs(Focus.x - 0.4f) < 9f && Mathf.Abs(Focus.z - 0.1f) < 6.5f &&
                   Across < (own ? OwnFrom : Here ? FarFrom : NearFrom);
        }

        static readonly Plane[] frame = new Plane[6];

        /// <summary>Whether any of the water can be in the frame: its mirror costs the card near a millisecond wherever it is on.</summary>
        static bool WaterInSight(Camera cam)
        {
            if (cam == null) return false;
            GeometryUtility.CalculateFrustumPlanes(cam, frame);
            // the sea's plane (FrontierGroundLayer), with room for the money it may stand at
            return GeometryUtility.TestPlanesAABB(frame, new Bounds(Place + new Vector3(0.4f, 0.6f, 0.1f), new Vector3(19, 1.6f, 8.6f)));
        }

        /// <summary>One frame: the year glides, the focus follows the camera, the ground settles as the camera comes down.</summary>
        public static void Tick(CameraRig rig)
        {
            float dt = GraphTime.Delta;
            int before = Version;
            bool here = GraphWarp.Current.Unroll < 0.02f && (!GraphReveal.On || GraphReveal.Front > GraphReveal.Length);   // while the graph grows, not before it has come to the present
            Open = Mathf.MoveTowards(Open, here ? 1 : 0, dt * (here ? 1.2f : 3f));
            FrontierMode.Tick();
            Presence = Open * FrontierMode.Shown(Mode.Where);
            if (Mathf.Abs(Year - WantYear) > 1e-3f)
            {
                float step = Mathf.Max(4f, 2.5f * Mathf.Abs(WantYear - Year)) * dt;
                Year = Mathf.MoveTowards(Year, WantYear, step);
                Version++;
            }

            float glide = 1 - Mathf.Exp(-9f * dt);
            Sea = Mathf.Abs(FrontierState.Sea - Sea) < 1e-3f ? FrontierState.Sea : Mathf.Lerp(Sea, FrontierState.Sea, glide);
            Goal = FrontierState.Goal <= 0 ? 0 : Mathf.Lerp(Goal <= 0 ? FrontierState.Goal : Goal, FrontierState.Goal, glide);
            float turn = Mathf.MoveTowards(turned, FrontierState.TrueHeight ? 1 : 0, dt * 0.6f);
            if (turn != turned)
            {
                turned = turn;
                True = Mathf.SmoothStep(0, 1, turn);
                Version++;
            }

            Land.Show(Year);
            rig.Ground = Presence > 0.5f ? hit : null;
            rig.Floor = Presence > 0.5f ? floor : null;
            Focus = ToFrontier(rig.Pose.Target);
            Distance = Mathf.Max(1e-4f, rig.Pose.Distance);
            Camera cam = rig.Cam;
            PixelsAtOne = cam != null ? cam.pixelHeight / (2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * 0.5f)) : 1300;
            FocusTile = Land.NearestTile(new Vector2(Focus.x, Focus.z));
            Here = HasScreen(rig);
            GraphRoot.Instance.Mirror = Presence > 0.02f && True < 0.98f && (Here || Across < 2 * FarFrom) && WaterInSight(cam);
            bool own = GraphRoot.Instance.CurrentPreset != null && GraphRoot.Instance.CurrentPreset.Id == View;
            float near = Mathf.Max(own ? BackLeast : 0, BackMost * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(BackFrom, BackTo, Across)));
            float back = Here ? Mathf.Lerp(near, 1, FrontierMode.Shown(Mode.Next)) : 0;
            if (Here) back = Mathf.Lerp(back, Mathf.Max(BackWhy, near), FrontierMode.Shown(Mode.Why));
            if (back != Back)
            {
                Back = Mathf.MoveTowards(Back, back, dt * 1.6f);
                Shader.SetGlobalFloat(BackId, Back);
            }

            float lift = LiftAt(Distance);
            float end = Mathf.Lerp(4.3f, 3.0f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Log(0.03f), Mathf.Log(0.6f), Mathf.Log(Distance))));
            float debt = Mathf.Lerp(1f, 0.10f, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Log(0.15f), Mathf.Log(1.5f), Mathf.Log(Distance))));
            if (Mathf.Abs(lift - Land.Lift) > 1e-4f || Mathf.Abs(end - FrontierLaw.GroundEnd) > 1e-4f || Mathf.Abs(debt - FrontierLaw.DebtDepth) > 1e-4f)
            {
                Land.Lift = lift;
                FrontierLaw.GroundEnd = end;
                FrontierLaw.DebtDepth = debt;
                Version++;
            }

            if (Version != before) PlaceTiles();
        }

        /// <summary>People one light stands for where the camera looks: the finest level whose lights stand apart there.</summary>
        public static double PeoplePerLight
        {
            get
            {
                if (Land == null) return 0;
                float side = Land.PersonSide * PixelsAtOne / Distance;
                int level = 0;
                while (level < 12 && side * (1 << level) < 3.2f) level++;
                return System.Math.Pow(4, level);
            }
        }
    }
}
