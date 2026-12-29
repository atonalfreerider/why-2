using System.Collections.Generic;
using UnityEngine;

namespace Why
{
    /// <summary>How an unrolled preset frames its subject on a portrait (9:16) screen.</summary>
    public enum PortraitFraming
    {
        /// <summary>
        /// The camera turns 90 degrees to look along the timeline into the past: the past recedes to the top
        /// of the screen, the present is near at the bottom, and relevance (rho) spreads across. For views of a
        /// stretch of time with things splitting off outward, which is most of them.
        /// </summary>
        Turn,

        /// <summary>
        /// The landscape orientation stays and the time window is compressed to the narrow width (heights get
        /// a little more room): for views whose message is height - the strata of domination, lifelines
        /// rising and falling - which would collapse if the timeline ran down the screen.
        /// </summary>
        Narrow
    }

    /// <summary>
    /// A named way of looking at the graph: which period is unrolled and how, plus a camera pose. On a
    /// portrait screen (<see cref="ScreenLayout.IsPortrait"/>) the same preset frames its subject for the tall
    /// frame (see <see cref="PortraitFraming"/>); landscape framing is exactly the authored one, with a flat
    /// screen's own distance and height where the preset sets them (<see cref="ScreenDistance"/>).
    /// </summary>
    public sealed class ViewPreset
    {
        /// <summary>Aspect (width / height) the landscape framings were authored for.</summary>
        const float LandscapeAspect = 16f / 9f;

        /// <summary>
        /// Portrait: the screen band (normalized device y, -1 bottom .. 1 top) a turned timeline (or a polar arc's
        /// band of relevance) is fitted into, clear of the HUD on the 500x889 portrait canvas: the title block with
        /// a three-line subtitle ends at 0.76, the preset bar (four rows) and the legend reach up to -0.51 (the
        /// lifeline readout, while shown, to -0.42 at the left).
        /// </summary>
        const float PortraitTop = 0.76f, PortraitBottom = -0.48f;

        /// <summary>
        /// Portrait pitch range of turned views: steep enough that perspective does not crush the far (older)
        /// end of the timeline (at 50 degrees the far end still shows at ~0.6x the scale of the near end).
        /// </summary>
        const float TurnMinPitch = 50, TurnMaxPitch = 60;

        /// <summary>Narrow views step back this much from their landscape distance.</summary>
        const float NarrowPullback = 1.25f;

        /// <summary>Share of the screen width a narrowed time window fills.</summary>
        const float NarrowFill = 0.92f;

        /// <summary>Narrow views stretch heights this much: the tall frame has room for them.</summary>
        const float NarrowHeight = 1.5f;

        public string Id;
        public string Title;
        public string Subtitle;
        public KeyCode Key;

        /// <summary>Window in years ago (old to new). Ignored for polar presets except for framing.</summary>
        public double YaOld, YaNew;

        public bool Polar;
        public double LogOffset = 1e3;
        public float Length = 10;
        public float RhoScale = 1;
        public float YScale = 1;

        /// <summary>
        /// Emphasis (0..1) of the strata beneath the civilizations (livestock and crops, mineral extraction).
        /// Human-focused views keep them faint unless the director is pointing at them.
        /// </summary>
        public float StrataEmphasis = 1;

        /// <summary>
        /// Emphasis (0..1) of the matter (red) layer. Life-focused views dim it so the tree of life reads
        /// against it; whenever the director points at matter it comes back to full strength.
        /// </summary>
        public float MatterEmphasis = 1;

        // camera framing
        public float TargetRho = 0.5f;
        public float TargetY = GraphStyle.LifeY;
        public float Pitch = 50;
        public float Distance = 8;
        public float YawOffset;

        /// <summary>
        /// A flat landscape screen's own camera distance and target height (data units), where the authored ones run labels
        /// off the frame or under the HUD's bottom panels (0 and NaN: the authored ones). Portrait framing starts from the
        /// authored pose, and a headset, which has no frame edge and hangs its panels in the world, scales its world by the
        /// authored distance (<see cref="CameraRig.XrScale"/>): pulled back for a flat screen, the diorama would shrink.
        /// </summary>
        public float ScreenDistance;
        public float ScreenTargetY = float.NaN;

        /// <summary>
        /// A flat landscape screen's own direction, and how far out and at which calendar year it looks (NaN: the authored ones):
        /// the shells of space are seen into from beside them, where the authored pose, made for a tall screen that looks along time,
        /// would look along their walls.
        /// </summary>
        public float ScreenYawOffset = float.NaN, ScreenPitch = float.NaN, ScreenTargetRho = float.NaN;
        public double ScreenTargetYear = double.NaN;

        /// <summary>The target's height (data units) of a <see cref="PortraitFraming.Narrow"/> view on a portrait screen, whose key stands higher (NaN: <see cref="TargetY"/>).</summary>
        public float NarrowTargetY = float.NaN;

        /// <summary>The scale of heights of a <see cref="PortraitFraming.Narrow"/> view on a portrait screen, whose title takes more room (0: <see cref="YScale"/>).</summary>
        public float NarrowYScale;

        /// <summary>For polar presets: the arc the camera looks at (0.5 = 12 o'clock); &lt;0 = whole clock.</summary>
        public float PolarArc = -1;

        /// <summary>How an unrolled preset frames its subject on a portrait screen.</summary>
        public PortraitFraming Portrait = PortraitFraming.Turn;

        /// <summary>
        /// Polar presets on a portrait screen keep their orientation and step back until this many world units
        /// across the target fit the narrow width (unless <see cref="PortraitRho"/> frames them).
        /// </summary>
        public float PortraitWidth = 10;

        /// <summary>
        /// Polar presets that look at one arc of the clock, on a portrait screen: the band of relevance (data rho,
        /// x = inner .. y = outer) fitted between the title block and the bottom bar, so it fills the tall frame
        /// instead of shrinking to fit <see cref="PortraitWidth"/> across. Unused while y &lt;= x.
        /// </summary>
        public Vector2 PortraitRho;

        /// <summary>
        /// Turned views: the inner edge of the frame's narrowest (nearest) row stays this many world units inside
        /// the base path, room for the time axis and its labels; the rest of the width shows relevance.
        /// </summary>
        public float PortraitMargin = 0.4f;

        /// <summary>Pitch on a portrait screen for polar presets (0 = <see cref="Pitch"/>).</summary>
        public float PortraitPitch;

        /// <summary>
        /// The United States population (1950 - now) is drawn in full detail (1 line = 100,000 people) in this
        /// view, whatever its size on screen.
        /// </summary>
        public bool PopulationDetail;

        /// <summary>
        /// A view of something that stands beside the timeline in plain world space (a diagram of the economy
        /// scene) rather than on it: the camera looks at this world point from <see cref="FixedYaw"/> (degrees,
        /// 0 = looking along +z), <see cref="Pitch"/> and <see cref="Distance"/>; the warp is still
        /// <see cref="Warp"/>, so the timeline stays where it was.
        /// </summary>
        public Vector3? FixedTarget;

        /// <summary>The stretch of time a <see cref="PortraitFraming.Turn"/> view shows on a portrait screen between its title and its foot, in years ago (0: all that the
        /// landscape view shows): shorter where what matters lies close together.</summary>
        public double PortraitOld, PortraitNew;

        /// <summary>The same place on a portrait screen, where something at the side needs room (null: <see cref="FixedTarget"/>).</summary>
        public Vector3? PortraitTarget;
        /// <summary>A fixed target seen from another side on a portrait screen (NaN: as on a wide one; its tilt is <see cref="PortraitPitch"/>).</summary>
        public float PortraitYaw = float.NaN;

        /// <summary>A <see cref="FixedTarget"/> view as wide as the screen: on a screen squarer than 16:9 it steps back until its width fits.</summary>
        public bool FitWidth;

        /// <summary>Camera yaw of a <see cref="FixedTarget"/> view (degrees, 0 = looking along +z).</summary>
        public float FixedYaw;

        /// <summary>
        /// Calendar year the camera looks at instead of the middle of the window (NaN): a log window's middle can lie
        /// decades before its subject (the present moment's lay in 1971). The window and its lens stay as they are.
        /// </summary>
        public double TargetYear = double.NaN;

        /// <summary>The names that stand while this view is at rest and nobody has come nearer (<see cref="FirstGlance"/>), in the order in which they get their places, and how
        /// many of them, from the first, stand on every screen (null: the view keeps all its names).</summary>
        public string[] FirstNames;

        public int FirstAlways;

        /// <summary>A warp worked out by its owner instead of the window's own (null: the window's).</summary>
        public WarpState? Unrolled;

        public WarpState Warp()
        {
            if (Unrolled is WarpState own) return own;

            if (Polar)
            {
                WarpState s = WarpState.Polar;
                s.FocusArc = PolarArc >= 0 ? PolarArc : 0.5f;
                s.RhoScale = RhoScale;
                s.YScale = YScale;
                return s;
            }

            if (ScreenLayout.IsPortrait && Portrait == PortraitFraming.Narrow)
            {
                // the stretch of time the landscape view shows, squeezed into the portrait width
                float narrow = Length * Mathf.Min(1f, NarrowExtent() / LandscapeExtent());
                return WarpState.Window(YaOld, YaNew, LogOffset, narrow, 1, RhoScale, (NarrowYScale > 0 ? NarrowYScale : YScale) * NarrowHeight);
            }

            return WarpState.Window(YaOld, YaNew, LogOffset, Length, 1, RhoScale, YScale);
        }

        /// <summary>Camera pose for this preset evaluated against its final warp.</summary>
        public CameraPose Pose()
        {
            WarpState w = Warp();
            bool portrait = ScreenLayout.IsPortrait;
            bool flat = !portrait && !Xr.XrSession.Active; // a flat landscape screen (see ScreenDistance)
            float distance = flat && ScreenDistance > 0 ? ScreenDistance : Distance;
            float yawOffset = flat && !float.IsNaN(ScreenYawOffset) ? ScreenYawOffset : YawOffset;
            float pitch = flat && !float.IsNaN(ScreenPitch) ? ScreenPitch : Pitch;
            float targetRho = flat && !float.IsNaN(ScreenTargetRho) ? ScreenTargetRho : TargetRho;
            double targetYear = flat && !double.IsNaN(ScreenTargetYear) ? ScreenTargetYear : TargetYear;
            float targetY = flat && !float.IsNaN(ScreenTargetY) ? ScreenTargetY
                : portrait && Portrait == PortraitFraming.Narrow && !float.IsNaN(NarrowTargetY) ? NarrowTargetY : TargetY;
            if (FixedTarget.HasValue)
            {
                // a diagram beside the timeline: on a portrait screen step back until its width fits
                if (portrait) distance = Mathf.Max(Distance, PortraitWidth / (2f * TanHalfFov * PortraitAspect));
                else if (FitWidth) distance *= Mathf.Max(1, LandscapeAspect / Mathf.Max(1, ScreenLayout.Aspect));
                return new CameraPose { Target = portrait && PortraitTarget.HasValue ? PortraitTarget.Value : FixedTarget.Value, Yaw = portrait && !float.IsNaN(PortraitYaw) ? PortraitYaw : FixedYaw, Pitch = portrait && PortraitPitch > 0 ? PortraitPitch : Pitch, Distance = distance };
            }

            // how much squarer than 16:9 a flat screen is (0.33 at 4:3)
            float squarer = flat ? Mathf.Max(0, LandscapeAspect / Mathf.Max(1, ScreenLayout.Aspect) - 1) : 0;
            if (Polar && PolarArc < 0)
            {
                // the whole graph (clock, human branch and the present it opens into), seen from the south so the clock
                // reads like a clock face; on a portrait screen the branch hangs down toward the viewer, so only the
                // width needs room: the clock right of the middle and high, for the fan of the blades opens to the left and
                // the rules stand under it. A squarer screen steps back a little and moves the picture to the right, so that
                // the land and the rules at the lower left do not meet
                return new CameraPose
                {
                    Target = portrait ? new Vector3(0.1f, targetY, -3.82f) : new Vector3(3.9f - 3.75f * squarer, 0.35f, -6.2f),
                    Yaw = 0 + YawOffset,
                    Pitch = portrait && PortraitPitch > 0 ? PortraitPitch : Pitch,
                    Distance = portrait ? PolarPortraitDistance() : distance * (1 + 0.35f * squarer)
                };
            }

            double targetYearsAgo = double.IsNaN(targetYear) ? w.FocusYearsAgo : System.Math.Max(DeepTime.NowYear - targetYear, 1e-6);
            float u = Polar ? PolarArc : DeepTime.Arc(targetYearsAgo);
            Vector3 target = GraphWarp.ToWorld(u, targetY, targetRho, w);
            // look outward from inside the path: past on the left, present on the right
            Vector3 n = GraphWarp.NormalAt(u, w);
            float yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg + yawOffset;
            // (what a window of time shows from end to end on 16:9 a squarer screen shows from farther back)
            CameraPose pose = new CameraPose { Target = target, Yaw = yaw, Pitch = pitch, Distance = distance * (Polar ? 1 : 1 + squarer) };
            if (!portrait) return pose;

            if (Polar) PolarArcPortrait(ref pose);
            else if (Portrait == PortraitFraming.Narrow) pose.Distance = Distance * NarrowPullback;
            else Turn(ref pose);
            return pose;
        }

        static float TanHalfFov => Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad);

        /// <summary>Portrait aspect used for framing (clamped: a near-square window still frames sensibly).</summary>
        static float PortraitAspect => Mathf.Clamp(ScreenLayout.Aspect, 0.4f, 1f);

        /// <summary>World units of the timeline the landscape view shows across the screen (at most the window).</summary>
        float LandscapeExtent() => Mathf.Min(Length, 2f * Distance * TanHalfFov * LandscapeAspect);

        /// <summary>World units of the timeline a narrow view fits across the portrait width.</summary>
        float NarrowExtent()
        {
            float across = 2f * Distance * NarrowPullback * TanHalfFov * PortraitAspect;
            return NarrowFill * across / Mathf.Max(0.3f, Mathf.Cos(YawOffset * Mathf.Deg2Rad));
        }

        /// <summary>Polar presets on a portrait screen: step back until <see cref="PortraitWidth"/> fits across.</summary>
        float PolarPortraitDistance() => Mathf.Max(Distance, PortraitWidth / (2f * TanHalfFov * PortraitAspect));

        /// <summary>
        /// A polar preset that looks at one arc of the clock, on a portrait screen: it keeps its orientation and,
        /// with <see cref="PortraitRho"/> set, looks down more steeply with its band of relevance filling the frame
        /// between the bars (stepping back until the arc's landscape width fits would show the far side of the
        /// clock in the tall frame). Without it, the view steps back until <see cref="PortraitWidth"/> fits across.
        /// </summary>
        void PolarArcPortrait(ref CameraPose pose)
        {
            if (PortraitPitch > 0) pose.Pitch = PortraitPitch;
            if (PortraitRho.y <= PortraitRho.x)
            {
                pose.Distance = PolarPortraitDistance();
                return;
            }

            // the camera looks outward, so the band runs up the screen from its inner to its outer edge
            float extent = (PortraitRho.y - PortraitRho.x) * RhoScale;
            float middle = ((PortraitRho.x + PortraitRho.y) * 0.5f - TargetRho) * RhoScale;
            FitAlongView(ref pose, extent, middle);
        }

        /// <summary>
        /// Portrait framing of an unrolled window: look along the timeline into the past (the present is near,
        /// at the bottom of the screen), steep enough that the far end is not crushed by perspective, and far
        /// enough that the stretch of time the landscape view showed fits between the title block and the
        /// bottom bar. Relevance (rho) then runs across the screen, outward to the right: the view slides
        /// outward until the narrowest (nearest) row starts just inside the base path, so the width shows what
        /// splits off rather than the empty inside of the path.
        /// </summary>
        void Turn(ref CameraPose pose)
        {
            pose.Yaw -= 90;
            pose.Pitch = Mathf.Clamp(Pitch, TurnMinPitch, TurnMaxPitch);
            float extent = LandscapeExtent(), middle = 0;
            if (PortraitOld > 0)
            {
                WarpState w = Warp();
                float old = GraphWarp.UnrolledS(DeepTime.Arc(PortraitOld), w), young = GraphWarp.UnrolledS(DeepTime.Arc(PortraitNew), w);
                extent = young - old;
                middle = -0.5f * (old + young);
            }

            float nearEnd = FitAlongView(ref pose, extent, middle);

            float cos = Mathf.Cos(pose.Pitch * Mathf.Deg2Rad);
            float halfWidthNear = (pose.Distance + nearEnd * cos) * TanHalfFov * PortraitAspect;
            float outward = Mathf.Max(0, halfWidthNear - PortraitMargin - TargetRho * RhoScale);
            pose.Target += Quaternion.Euler(0, pose.Yaw, 0) * Vector3.right * outward;
        }

        /// <summary>
        /// The pose of a whole view with what it shows between two heights (normalized device y, x the lower) fitted between two others: moved along the view and
        /// farther off or nearer, not turned.
        /// </summary>
        public static CameraPose Refit(CameraPose pose, Vector2 shown, Vector2 into)
        {
            float sin = Mathf.Sin(pose.Pitch * Mathf.Deg2Rad), cos = Mathf.Cos(pose.Pitch * Mathf.Deg2Rad), t = TanHalfFov;
            float near = Ahead(shown.x), far = Ahead(shown.y);
            FitAlongView(ref pose, far - near, 0.5f * (far + near), into.x, into.y);
            return pose;

            float Ahead(float y) => y * t * pose.Distance / (sin - y * t * cos);
        }

        /// <summary>
        /// Fits a stretch of the target's height plane that runs along the view (extent world units, its middle
        /// middleAhead units in front of the target) between two heights of the screen (normalized device y): sets the distance
        /// and moves the target along the view. Returns where the stretch's near end lies relative to the new
        /// target (world units in front of it; negative, toward the camera).
        /// </summary>
        static float FitAlongView(ref CameraPose pose, float extent, float middleAhead, float bottom = PortraitBottom, float top = PortraitTop)
        {
            float t = TanHalfFov;
            float sin = Mathf.Sin(pose.Pitch * Mathf.Deg2Rad), cos = Mathf.Cos(pose.Pitch * Mathf.Deg2Rad);

            // a point r world units further along the view than the target projects to
            // y = r sin / ((D + r cos) t); solve for the distance D and the target that put the ends of the
            // extent at the bottom and the top
            float kTop = top / (sin - top * t * cos);
            float kBottom = bottom / (sin - bottom * t * cos);
            float distance = extent / (t * (kTop - kBottom));
            float targetToFarEnd = kTop * t * distance;
            Vector3 ahead = Quaternion.Euler(0, pose.Yaw, 0) * Vector3.forward;
            pose.Target += ahead * (middleAhead + extent * 0.5f - targetToFarEnd);
            pose.Distance = distance;
            return kBottom * t * distance;
        }
    }

    public struct CameraPose
    {
        public Vector3 Target;
        public float Yaw;      // degrees, 0 = looking along +z
        public float Pitch;    // degrees down from horizontal
        public float Distance;
    }

    /// <summary>
    /// The preset catalog of the current scene (<see cref="GraphScene"/>). Ids are referenced by the director's
    /// tour.json; every catalog has an "overview", the first view and the end of its tour.
    /// </summary>
    public static class ViewPresets
    {
        /// <summary>Matter emphasis of the life-focused views: the red layer recedes behind the tree of life.</summary>
        const float LifeMatterEmphasis = 0.45f;

        static readonly Dictionary<string, List<ViewPreset>> catalogs = new Dictionary<string, List<ViewPreset>>();

        public static IReadOnlyList<ViewPreset> All
        {
            get
            {
                string scene = GraphScene.Current;
                if (!catalogs.TryGetValue(scene, out List<ViewPreset> list))
                {
                    list = scene == GraphScene.Economy ? Economy.EconomyPresets.Build()
                         : scene == GraphScene.Personal ? Personal.PersonalPresets.Build()
                         : Build();
                    catalogs[scene] = list;
                }

                return list;
            }
        }

        /// <summary>The view a scene opens with: its overview.</summary>
        public static ViewPreset Initial => Get("overview");

        /// <summary>
        /// Drops the cached catalogs (the economy presets are framed on the timeline as it is laid out, see
        /// <c>EconomyPresets</c>).
        /// </summary>
        public static void Invalidate() => catalogs.Clear();

        public static ViewPreset Get(string id)
        {
            IReadOnlyList<ViewPreset> all = All;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].Id == id) return all[i];
            }

            return all[0];
        }

        static double Ya(double calendarYear) => DeepTime.NowYear - calendarYear;

        static List<ViewPreset> Build()
        {
            return new List<ViewPreset>
            {
                new ViewPreset
                {
                    Id = "overview", Title = "Everything", Subtitle = "From the Big Bang to this moment",
                    Key = KeyCode.Alpha1, Polar = true, Pitch = 43, Distance = 24f, TargetY = GraphStyle.LifeY, StrataEmphasis = 0.6f,
                    PortraitWidth = 13.5f, PortraitPitch = 62,
                    FirstNames = new[]
                    {
                        "Big Bang", "The present", "Everything we can see", "Milky Way", "The Sun", "Earth", "Life begins", "You", "The rules",
                        "Each blade is a thousand times wider than the next.", "United States", "European Union", "China"
                    },
                    FirstAlways = 10
                },
                new ViewPreset
                {
                    // the whole fan from the axis in the lower third to the horizon at the top: half the usual opening, so that
                    // every shell runs in frame from where it leaves our line to its horizon. A flat screen stands turned toward the
                    // Big Bang's end and lower, so that one sees into the shells as they open, and far enough back that the first
                    // moments stacked at that end stand in frame and the Earth's end comes in too; a headset, with no frame edge to
                    // clear, keeps the authored world size
                    Id = "cosmos", Title = "Cosmos", Subtitle = "Big Bang to the Sun",
                    Key = KeyCode.Alpha2, YaOld = 13.8e9, YaNew = 4.5e9, LogOffset = 2e8, Length = 12, RhoScale = 0.5f,
                    TargetRho = 5.2f, TargetY = GraphStyle.MatterY, Pitch = 55, Distance = 10,
                    ScreenYawOffset = -26, ScreenPitch = 40, ScreenDistance = 15, ScreenTargetRho = 4.3f, ScreenTargetYear = DeepTime.NowYear - 7.2e9
                },
                new ViewPreset
                {
                    // from the galaxy at the top through the cloud that fell in to the Sun and the Earth over the axis
                    Id = "stars", Title = "Stars", Subtitle = "Galaxy, solar nebula, Sun",
                    YaOld = 4.70e9, YaNew = 4.38e9, LogOffset = 1e7, Length = 10, RhoScale = 0.42f,
                    TargetRho = 4.1f, TargetY = GraphStyle.MatterY, Pitch = 50, Distance = 8, ScreenYawOffset = -38, ScreenPitch = 38, ScreenDistance = 9.2f,
                    PortraitMargin = 0.65f // (our own thread is broad here)
                },
                new ViewPreset
                {
                    // the young Earth in the middle, the Sun's icon above it, its grey line to our own thread, the axis with the first life below
                    Id = "earth", Title = "Early Earth", Subtitle = "4.6 to 3.5 billion years ago",
                    YaOld = 4.62e9, YaNew = 3.6e9, LogOffset = 1e7, Length = 10, RhoScale = 0.7f,
                    TargetRho = 2.05f, TargetY = GraphStyle.MatterY, Pitch = 55, Distance = 7,
                    ScreenYawOffset = -40, ScreenPitch = 39, ScreenDistance = 8, ScreenTargetRho = 1.85f,
                    PortraitOld = 4.62e9, PortraitNew = 3.95e9, PortraitMargin = 0.65f
                },
                new ViewPreset
                {
                    Id = "life", Title = "Life", Subtitle = "4.2 billion years of evolution",
                    Key = KeyCode.Alpha3, Polar = true, PolarArc = 0.49f, TargetRho = 0.42f, RhoScale = 1.6f,
                    TargetY = GraphStyle.LifeY, Pitch = 55, Distance = 8.1f, MatterEmphasis = LifeMatterEmphasis,
                    PortraitPitch = 70, PortraitRho = new Vector2(-1.2f, 3f)
                },
                new ViewPreset
                {
                    Id = "complex_life", Title = "Complex life", Subtitle = "The last billion years",
                    // it ends where life dissolves before the human branch
                    YaOld = 1.0e9, YaNew = 5e6, LogOffset = 2e6, Length = 14.7f, RhoScale = 2.3f,
                    TargetRho = 0.87f, TargetY = GraphStyle.LifeY, Pitch = 56, Distance = 10.5f, MatterEmphasis = LifeMatterEmphasis
                },
                new ViewPreset
                {
                    // the end-Permian collapse, its 75-million-year rebound and the end-Triassic inside it: on the complex
                    // life lens that whole rebound spans about a twentieth of the screen, here about half of it
                    Id = "permian_triassic", Title = "The Great Dying",
                    Subtitle = "300 to 170 million years ago · the tree narrows with the species lost, then regrows",
                    YaOld = 3.0e8, YaNew = 1.7e8, LogOffset = 1e6, Length = 14, RhoScale = 3.4f,
                    TargetRho = 0.59f, TargetY = GraphStyle.LifeY, Pitch = 56, Distance = 10.5f, MatterEmphasis = LifeMatterEmphasis
                },
                new ViewPreset
                {
                    Id = "mammals", Title = "Mammals", Subtitle = "The last 250 million years",
                    YaOld = 2.5e8, YaNew = 4e6, LogOffset = 1e6, Length = 14, RhoScale = 2.3f,
                    TargetRho = 0.87f, TargetY = GraphStyle.LifeY, Pitch = 56, Distance = 10.5f, MatterEmphasis = LifeMatterEmphasis
                },
                new ViewPreset
                {
                    // the end-Cretaceous collapse and its 10-million-year rebound: 3% of the mammals lens's length, 14% of
                    // this one's
                    Id = "kpg", Title = "The asteroid",
                    Subtitle = "100 to 30 million years ago · the tree narrows with the species lost, then regrows",
                    YaOld = 1.0e8, YaNew = 3.0e7, LogOffset = 1e6, Length = 14, RhoScale = 2.7f,
                    TargetRho = 0.74f, TargetY = GraphStyle.LifeY, Pitch = 56, Distance = 10.5f, MatterEmphasis = LifeMatterEmphasis
                },
                new ViewPreset
                {
                    // the family (HomininLayer): height is brain size, so it is seen from low and stretched upward; portrait keeps
                    // the orientation, since height is the message, and stands back, so that heads and years clear its taller bars
                    Id = "hominins", Title = "Hominins", Subtitle = "The last 9 million years",
                    Key = KeyCode.Alpha4, YaOld = 9e6, YaNew = 4e3, LogOffset = 2e5, Length = 10, YScale = 3.5f,
                    TargetRho = 0, TargetY = 0.342f, ScreenTargetY = 0.455f, Pitch = 22, Distance = 7.7f, ScreenDistance = 7, MatterEmphasis = 0.15f, StrataEmphasis = 0,
                    Portrait = PortraitFraming.Narrow
                },
                new ViewPreset
                {
                    // the peoples (MigrationLayer): a fan that opens from our one line, seen from above, west nearest
                    Id = "prehistory", Title = "Prehistory", Subtitle = "300,000 years of Homo sapiens",
                    YaOld = 3.1e5, YaNew = 2e3, LogOffset = 4e3, Length = 8.6f, StrataEmphasis = 0,
                    TargetRho = 1.38f, TargetY = 0.33f, ScreenTargetY = 0.45f, Pitch = 54, Distance = 7
                },
                new ViewPreset
                {
                    // the human branch time mapping (near linear), as a lens so the rest of the clock straightens away
                    Id = "civilizations", Title = "Civilizations",
                    Subtitle = "3000 BCE to now \u00B7 a stream's width is its share of power \u00B7 streams run west to east",
                    Key = KeyCode.Alpha5, YaOld = Ya(-3000), YaNew = 0, LogOffset = 400, Length = 10.1f, YScale = 0.35f, StrataEmphasis = 0f,
                    TargetRho = 1.85f, TargetY = GraphStyle.HumansY, Pitch = 64, Distance = 8.15f, TargetYear = 1095,
                    Portrait = PortraitFraming.Narrow
                },
                new ViewPreset
                {
                    Id = "modern", Title = "Modern era",
                    Subtitle = "1776 to now \u00B7 width: share of power (of world GDP from 1949) \u00B7 streams run west to east",
                    Key = KeyCode.Alpha6, YaOld = Ya(1770), YaNew = 0, LogOffset = 400, Length = 8.9f, YScale = 0.6f, StrataEmphasis = 0f,
                    TargetRho = 1.72f, TargetY = GraphStyle.HumansY, NarrowTargetY = 0.55f, Pitch = 56, Distance = 7.3f, TargetYear = 1924,
                    Portrait = PortraitFraming.Narrow
                },
                new ViewPreset
                {
                    // three bodies seen from the side: people above the life they farm above the matter they dig (FootprintLayer)
                    Id = "footprint", Title = "Human footprint",
                    Subtitle = "People above the life they farm, above the matter they dig \u00B7 each against its size today",
                    Key = KeyCode.Alpha9, YaOld = Ya(-3100), YaNew = 0, LogOffset = 160, Length = 12f, YScale = 6f,
                    TargetRho = 0.25f, TargetY = 0.36f, NarrowTargetY = 0.344f, NarrowYScale = 5.4f, Pitch = 4, Distance = 9.6f, YawOffset = -15, TargetYear = 1590,
                    Portrait = PortraitFraming.Narrow
                },
                new ViewPreset
                {
                    // two bands of lives, women near and men far, that lean back to face this very camera (SmvStage)
                    Id = "smv", Title = "Women and men",
                    Subtitle = "Women and men \u00B7 each line is a life, rising and falling with its social market value",
                    Key = KeyCode.Alpha7, YaOld = Ya(1938), YaNew = 0, LogOffset = 600, Length = 10.735f, PopulationDetail = true,
                    RhoScale = 4f, YScale = 0.5f, StrataEmphasis = 0f,
                    TargetRho = 0.475f, TargetY = GraphStyle.HumansY, NarrowTargetY = 0.47f, Pitch = 60, Distance = 8.6f, TargetYear = 1986,
                    Portrait = PortraitFraming.Narrow
                },
                new ViewPreset
                {
                    Id = "present", Title = "Lives today", Subtitle = "Where every line arrives",
                    Key = KeyCode.Alpha8, YaOld = Ya(1900), YaNew = 0, LogOffset = 80, Length = 6.8f, YScale = 0.8f, StrataEmphasis = 0f,
                    TargetRho = 1.4f, TargetY = GraphStyle.HumansY, NarrowTargetY = 0.59f, Pitch = 48, Distance = 6.4f, TargetYear = 1991,
                    Portrait = PortraitFraming.Narrow
                },
                new ViewPreset
                {
                    // where every line arrives: the present opened up as land, seen from the south with the past behind it
                    Id = "frontier", Title = "The present",
                    Subtitle = "Why it is as it is, where everyone stands, and what may come",
                    Key = KeyCode.Alpha0, Polar = true, FixedTarget = new Vector3(5.45f, 0.1f, -11.7f), FixedYaw = 0,
                    Pitch = 46, Distance = 11.1f, FitWidth = true, StrataEmphasis = 0.1f, MatterEmphasis = 0.7f,
                    PortraitWidth = 15.6f, PortraitTarget = new Vector3(4.05f, 0.1f, -11.7f) // the ruler stands at the left
                },
                new ViewPreset
                {
                    // under the Big Bang the rules that have held ever since, one white E8 and its branches (Laws/Roots); all that came later, the
                    // blades too, is out of the picture
                    Id = Laws.RootsFrame.View, Title = "The rules", Subtitle = "There was no before. In its place stand the rules that have held ever since.",
                    YaOld = 13.8e9, YaNew = 12.4e9, Unrolled = Laws.RootsFrame.Warp(), FitWidth = true, StrataEmphasis = 0, MatterEmphasis = 0,
                    FixedTarget = Laws.RootsFrame.Target(false), PortraitTarget = Laws.RootsFrame.Target(true), FixedYaw = Laws.RootsFrame.Yaw,
                    Pitch = Laws.RootsFrame.Pitch, Distance = Laws.RootsFrame.Distance, PortraitWidth = Laws.RootsFrame.PortraitWidth
                },
            };
        }
    }
}
