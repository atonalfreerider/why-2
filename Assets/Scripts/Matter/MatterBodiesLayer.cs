using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Why.Director;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// What the strands of matter lead to: the great clusters, the Milky Way, the cloud that fell in, the Sun, the Earth with its
    /// Moon, each standing on the rim of the shell of its own size (<see cref="SpaceLaw"/>), a while after it formed.
    /// Which moment of its shell it stands at, and how large it is drawn, is the view's choice (<see cref="Spots"/>): the size drawn is for
    /// the eye, the place says the size measured. Its strand is bright up to it and runs on faintly to the present behind it.
    /// </summary>
    public sealed class MatterBodiesLayer : GraphLayer
    {
        public override int Order => 8;
        public override IEnumerable<string> RequiredTexts => new[] { MatterLayer.DataPath };

        /// <summary>From the largest size to the smallest; after them what rides along.</summary>
        enum Look
        {
            Sky,
            Web,
            Galaxy,
            Stars,
            Nebula,
            Planets,
            Rocky,
            Sun,
            Earth,
            YoungEarth,
            Country,
            Village,
            You,

            /// <summary>Just formed, still on our own line: where Theia strikes it.</summary>
            FirstEarth,
            Moon
        }

        /// <summary>A body in a view: its radius in pixels at 1080p from the view's own camera, how far that camera looks down on its
        /// plane (degrees; 90 from straight above its pole) and how it leans to the side. Where along its blade it stands, and on which
        /// side its name goes, is found (<see cref="SpaceChain"/>), except for one that has a time of its own.</summary>
        readonly struct Spot
        {
            public readonly string View;
            public readonly Look Look;
            public readonly float Px, Above, Roll;

            /// <summary>The years ago it stands at, 0 where its place is found.</summary>
            public readonly double Ya;

            public Spot(string view, Look look, float px, float above, float roll = 0, double ya = 0)
            {
                View = view;
                Look = look;
                Px = px;
                Above = above;
                Roll = roll;
                Ya = ya;
            }
        }

        // one body for every blade a view shows: together they are the way down the sizes. The Solar System, the Earth and the Moon
        // lie between two blades and stand there, beside that way
        static readonly Spot[] Spots =
        {
            new Spot("overview", Look.Sky, 31, 40),
            new Spot("overview", Look.Web, 34, 40, 14),
            new Spot("overview", Look.Galaxy, 35, 32, 20),
            new Spot("overview", Look.Stars, 27, 28),
            new Spot("overview", Look.Nebula, 27, 32, -6),
            new Spot("overview", Look.Planets, 20, 33),
            new Spot("overview", Look.Rocky, 27, 33),
            new Spot("overview", Look.Sun, 25, 20),
            new Spot("overview", Look.Earth, 20, 22, 16),
            new Spot("overview", Look.Country, 25, 46),
            new Spot("overview", Look.Village, 25, 38),
            new Spot("overview", Look.You, 27, 10),
            new Spot("overview", Look.Moon, 5, 14),

            new Spot("cosmos", Look.Sky, 68, 42),
            new Spot("cosmos", Look.Web, 68, 40, -6),
            new Spot("cosmos", Look.Galaxy, 70, 32, 12),
            new Spot("cosmos", Look.Stars, 54, 28),
            new Spot("cosmos", Look.Nebula, 54, 32, -6),
            new Spot("cosmos", Look.Planets, 28, 33),
            new Spot("cosmos", Look.Rocky, 48, 33),
            new Spot("cosmos", Look.Sun, 36, 20),
            new Spot("cosmos", Look.YoungEarth, 24, 22, 16),

            new Spot("stars", Look.Galaxy, 100, 30, 20),
            new Spot("stars", Look.Stars, 90, 28),
            new Spot("stars", Look.Nebula, 88, 32, -6),
            new Spot("stars", Look.Planets, 50, 33),
            new Spot("stars", Look.Rocky, 80, 33),
            new Spot("stars", Look.Sun, 60, 20),
            new Spot("stars", Look.YoungEarth, 34, 22, 16),
            new Spot("stars", Look.Moon, 9, 14),

            // at the birth of the Earth there is nobody yet: the way down ends at the Sun, and the Earth stands beside it
            new Spot("earth", Look.Rocky, 84, 33),
            new Spot("earth", Look.Sun, 80, 20),
            new Spot("earth", Look.YoungEarth, 86, 22, 16),
            new Spot("earth", Look.FirstEarth, 20, 22, 16, 4.508e9),
            new Spot("earth", Look.Moon, 30, 12),
        };

        /// <summary>The part of the screen a view's bodies may stand in, and in it what words have (shares, from the bottom left).</summary>
        static (Rect keep, Rect[] clear) Room(string view, bool tall)
        {
            Rect Box(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);
            if (view == "overview")
                return tall
                    ? (Box(0.03f, 0.30f, 0.97f, 0.88f), new[] { Box(0.35f, 0.3f, 0.65f, 0.6f) })
                    : (Box(0.06f, 0.36f, 0.94f, 0.92f), new[] { Box(0.36f, 0.36f, 0.58f, 0.72f) });
            if (view == "cosmos")
                // (on a tall screen the line of time and its dates run down the lower left: the last steps of the way keep to the right of them)
                return tall
                    ? (Box(0.01f, 0.185f, 0.99f, 0.88f), new[] { Box(0.42f, 0.79f, 1, 0.86f), Box(0, 0.15f, 0.27f, 0.46f) })
                    : (Box(0.02f, 0.14f, 0.98f, 0.91f), new[] { Box(0, 0.59f, 0.20f, 0.80f), Box(0.20f, 0.72f, 0.45f, 0.80f), Box(0, 0.84f, 0.30f, 1) });
            if (tall) return (Box(0.01f, 0.20f, 0.99f, 0.88f), Array.Empty<Rect>());
            // (in Early Earth the collision is named beside the line's beginning, where no body may stand)
            Rect title = Box(0, 0.84f, 0.30f, 1), buttons = Box(0.76f, 0.91f, 1, 1);
            return (Box(0.02f, 0.14f, 0.98f, 0.91f), view == "earth" ? new[] { title, buttons, Box(0.18f, 0.55f, 0.37f, 0.69f) } : new[] { title, buttons });
        }

        /// <summary>Where the Earth of this view stands, and its radius (world units): what falls on it ends there. False where none stands.</summary>
        public static bool EarthStands(out Vector3 at, out float radius)
        {
            Body body = current != null ? current.earth : null;
            bool stands = body != null && body.Now.HasValue && body.Alpha > 0;
            at = stands ? body.Place.position : default;
            radius = stands ? body.Drawn : 0;
            return stands;
        }

        /// <summary>The body a look falls on first, if any: what it is and how large, and where to come to it: its place and its radius
        /// (world units), the Earth's for the Moon, which does not wait.</summary>
        public static bool Under(Ray look, out SpaceShell thing, out Vector3 at, out float radius)
        {
            thing = null;
            at = default;
            radius = 0;
            if (current == null) return false;
            float nearest = float.MaxValue;
            foreach (Body body in current.bodies)
            {
                if (!body.Now.HasValue || body.Alpha < 0.5f) continue;
                Vector3 middle = body.Place.position;
                bool flat = Flat(body.Look);
                Vector3 across = flat ? body.Turn * Vector3.up : look.direction;
                float lean = Vector3.Dot(look.direction, across);
                if (Mathf.Abs(lean) < 1e-3f) continue;
                float far = Vector3.Dot(middle - look.origin, across) / lean;
                if (far <= 0 || far >= nearest || (look.GetPoint(far) - middle).sqrMagnitude > body.Drawn * body.Drawn) continue;
                nearest = far;
                thing = body.Shell;
                Body seat = body.Look == Look.Moon && current.earth != null ? current.earth : body;
                at = seat.Place.position;
                radius = seat.Drawn;
            }

            return nearest < float.MaxValue;
        }

        static MatterBodiesLayer current;

        void OnDestroy()
        {
            if (current != this) return;
            current = null;
            SpaceStop.Reset();
        }

        /// <summary>The views in which a body stands for an item of the red layer: the item's own name stays away there.</summary>
        public static string[] StandsIn(string item)
        {
            List<string> views = new List<string>();
            foreach (Spot spot in Spots)
                if (ItemOf(spot.Look) == item && !views.Contains(spot.View)) views.Add(spot.View);

            return views.ToArray();
        }

        /// <summary>True where a view shows bodies, and so the wedges between them.</summary>
        public static bool HasWedges(string view)
        {
            foreach (Spot spot in Spots)
                if (spot.View == view) return true;
            return false;
        }

        /// <summary>How much of a wedge is on the screen now (0 to 1).</summary>
        public static float Wedged => current != null ? current.wedges.Seen : 0;

        /// <summary>True where a view shows a body as large as a blade: the blade's name then stands by the body.</summary>
        public static bool HasBody(string view, string blade)
        {
            foreach (Spot spot in Spots)
                if (spot.View == view && BladeOf(spot.Look) == blade) return true;
            return false;
        }

        /// <summary>The blade each body stands on, or null where it lies between two.</summary>
        static string BladeOf(Look look) => look switch
        {
            Look.Sky => "everything",
            Look.Web => "supercluster",
            Look.Galaxy => "milky_way",
            Look.Stars => "stars",
            Look.Nebula => "cloud",
            Look.Rocky => "rocky",
            Look.Sun => "sun",
            Look.Country => "country",
            Look.Village => "village",
            Look.You => "you",
            _ => null
        };

        /// <summary>The thing of those between the blades that a body is, where it is not on a blade.</summary>
        static string BetweenOf(Look look) => look switch
        {
            Look.Planets => "solar_system",
            Look.Moon => "moon",
            _ => "earth"
        };

        /// <summary>How wide a body truly is (log10 of the metres): as the data has it, where it has none as said here. It stands on the
        /// shell of this size, on its blade or close to it.</summary>
        static double SizeOf(Look look, SpaceShell shell, MatterBand band) => look switch
        {
            Look.Moon => SpaceShells.Moon.Size,
            Look.Stars => 17.976, // a hundred light-years
            Look.You => SpaceLaw.PersonSize,
            _ => band != null ? band.Size : shell.Size
        };

        /// <summary>The item of the red layer a body is, or null where the data has none.</summary>
        static string ItemOf(Look look) => look switch
        {
            Look.Sky => "universe",
            Look.Web => "virgo_supercluster",
            Look.Galaxy => "milky_way",
            Look.Nebula => "solar_nebula",
            Look.Planets => "other_planets",
            Look.Sun => "sun",
            Look.Moon => "moon",
            Look.Stars or Look.Rocky or Look.Country or Look.Village or Look.You => null,
            _ => "earth"
        };

        /// <summary>A thing drawn in one plane, to be looked down on: the others are balls.</summary>
        static bool Flat(Look look) => look is not (Look.Sun or Look.Earth or Look.YoungEarth or Look.FirstEarth or Look.Moon or Look.You);

        /// <summary>How far out its rim lies, in its own radius.</summary>
        static float Edge(Look look) => look switch
        {
            Look.Sky or Look.Web => 1.09f,
            Look.Galaxy or Look.Stars or Look.Nebula or Look.Planets => 1.04f,
            Look.Rocky => 1.12f, // the splinters of the belt stand out
            Look.Country => 1.09f,
            Look.Village => 1.08f,
            Look.Sun => 1.12f,
            Look.You => 1.07f,
            _ => 1.03f
        };

        /// <summary>The size of a body's name, and the radius below which a body goes without one.</summary>
        const float NamePx = 16, NamelessPx = 20;

        /// <summary>The Moon's way round the Earth, in Earth radii (its true distance would be sixty), and a round of it.</summary>
        const float MoonWay = 1.95f, MoonSeconds = 34;
        const double MoonYa = 4.51e9;

        /// <summary>So near the Earth's middle (Earth radii to the side) the Moon goes without its name: behind the Earth, where the name
        /// would run over its face, and before it, where it would come upon the Earth's own.</summary>
        const float HidBehind = 1.5f, HidBefore = 0.6f;

        /// <summary>Turns a second.</summary>
        const float EarthSpin = 1f / 40, SunSpin = 1f / 90, MoonSpin = 1f / 60, StarsSpin = 1f / 110;

        /// <summary>The share of a strand's light that runs on past its body, and the arc over which it lets go.</summary>
        const float RunsOn = 0.30f, LetGoArc = 0.012f;

        /// <summary>A body stands this many of its radii before the shells behind it.</summary>
        const float Lift = 1.1f;

        const float Ease = 2.6f, FadeSpeed = 2f;

        /// <summary>On a flight from one view to another, as shares of its time: the old view's bodies go out where they stand, then nothing
        /// of the chain is there while the picture moves under it, and the new ones come up one after the other, each growing out of its
        /// blade, the last as the camera arrives.</summary>
        const float GoneBy = 0.2f, ComesFrom = 0.6f, ComesOver = 0.26f, Grows = 0.14f;

        /// <summary>While the graph grows: a body kindles in the soft light ahead of the growing edge (at this share of its width) and rides out so far behind the
        /// edge of its shell (units of the path), swelling with the shell's distance from our line; just born it has this share of its size, once the edge
        /// has gone so far on.</summary>
        const float Kindles = 0.7f, RidesBehind = 0.15f, Seed = 0.34f, SeedBy = 0.9f;

        sealed class Body
        {
            public Look Look;

            /// <summary>What it is called and, on a blade, which; how wide it truly is; and the band of matter it is (null where the data
            /// has none). <see cref="Rank"/> is its blade's place from the smallest, -1 where it lies between two.</summary>
            public SpaceShell Shell;
            public double Size;
            public MatterBand Band;
            public int Rank, Id;
            public FacetMesh Facets, Finer;

            /// <summary>One of us is a head with the mind in it, as everywhere (Heads/Head.cs); its facets are only the dusk behind.</summary>
            public Head Head;

            /// <summary>The place on it that the next smaller size is, in its own space; a ball shows it on the side toward the eye.</summary>
            public Vector3 Home;

            /// <summary>Its ball cut coarse (320 facets), and cut fine for where it stands large (1,280).</summary>
            public Mesh Coarse, Fine;
            public MeshFilter Cut;
            public Transform Place, Frame;
            public MeshRenderer Renderer;
            public Material Material;

            /// <summary>Its name in each view that has it (a label keeps the side it is written on), and the one of this view.</summary>
            public readonly Dictionary<string, LabelSpec> Names = new Dictionary<string, LabelSpec>();
            public LabelSpec Name;

            /// <summary>What its name says, there where the body stands: a click on the name comes to it. And the thing's own anchor, on our line.</summary>
            public Anchor Here, Thing;

            /// <summary>The view's spot (null: not in this view) and its radius in world units there.</summary>
            public Spot? Now;
            public float ToU, ToRadius;

            /// <summary>Where the view's own camera sees it (pixels, depth) and how large.</summary>
            public Vector3 Seen;
            public float SeenPx;

            /// <summary>At the start of a flight: how much of it was there, where on the screen and how large (pixels, depth); and its place
            /// in the order in which the new view's come up.</summary>
            public float Was, WasPx, Turnup;
            public Vector3 From;

            /// <summary>The side its name goes (0 under it, 1 right, 2 left, 3 over).</summary>
            public int Side;

            public float U = -1, Rho, Radius, Drawn, Alpha;
            public Quaternion Turn = Quaternion.identity;
        }

        static readonly int SpinId = Shader.PropertyToID("_Spin"), LightId = Shader.PropertyToID("_Light"),
            AtId = Shader.PropertyToID("_At"), FrontId = Shader.PropertyToID("_WhyReveal"), LiftId = Shader.PropertyToID("_Lift");

        readonly List<Body> bodies = new List<Body>();
        readonly SpaceWedges wedges = new SpaceWedges();
        readonly SpaceWedges.End[] ends = new SpaceWedges.End[ExpansionGridLayer.Most];
        readonly float[] carried = new float[ExpansionGridLayer.Most];

        /// <summary>Where along their blades the bodies of a view stand, by look, for a screen (NaN: its blade is not in the picture).</summary>
        readonly Dictionary<(string, int, int), float[]> chains = new Dictionary<(string, int, int), float[]>();
        string lastView;
        bool travels;
        float viewDistance, fromDistance;
        int framed = -1;
        CameraPose framedPose;
        readonly ViewNames names = new ViewNames();
        ViewWatch watch;
        readonly Vector4[] tips = new Vector4[12];
        MatterLayout layout;
        Body earth, sun, moon;
        DirectorMode director;
        bool moonHid;
        Vector3 eyeRight = Vector3.right;
        Quaternion look = Quaternion.identity;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            MatterFile file = MatterFile.Parse(ctx.Text(MatterLayer.DataPath), out _);
            if (file == null) return; // MatterLayer says why
            layout = MatterLayout.Build(file);
            if (layout.IsEmpty) return;

            int facets = 0;
            List<SpaceShell> blades = SpaceShells.All(layout), between = SpaceShells.Between(layout);
            between.Add(SpaceShells.Moon);
            wedges.Prepare(ctx, SpaceShells.Gaps(blades));
            foreach (Look look in (Look[])Enum.GetValues(typeof(Look)))
            {
                string item = ItemOf(look), blade = BladeOf(look);
                int rank = blade == null ? -1 : blades.FindIndex(x => x.Key == blade);
                SpaceShell shell = rank >= 0 ? blades[rank] : between.Find(x => x.Key == BetweenOf(look));
                if (shell == null) continue;
                MatterBand band = item != null ? layout.Find(item) : null;
                Body body = new Body
                {
                    Look = look, Shell = shell, Size = SizeOf(look, shell, band), Rank = rank, Band = look == Look.Moon ? layout.Find("earth") : band,
                    Facets = new FacetMesh()
                };
                body.Id = band != null ? band.Id : shell.Id;
                float id = body.Id;
                switch (look)
                {
                    case Look.Sky: body.Home = MatterBodies.Sky(body.Facets, id, 8); break;
                    case Look.Web: body.Home = MatterBodies.Web(body.Facets, id, 24); break;
                    case Look.Galaxy: MatterBodies.Galaxy(body.Facets, id, 7); break;
                    case Look.Stars: MatterBodies.Stars(body.Facets, id, 15); break;
                    case Look.Nebula: MatterBodies.Nebula(body.Facets, id, 5); break;
                    case Look.Planets: MatterBodies.Planets(body.Facets, id, 12); break;
                    case Look.Rocky: MatterBodies.Rocky(body.Facets, id, 21); break;
                    case Look.Sun:
                        MatterBodies.Sun(body.Facets, id, 3, 2);
                        MatterBodies.Sun(body.Finer = new FacetMesh(), id, 3, 3);
                        break;
                    case Look.Earth:
                        MatterBodies.World(body.Facets, id, WorldFace.Today, 1, 2);
                        MatterBodies.World(body.Finer = new FacetMesh(), id, WorldFace.Today, 1, 3);
                        break;
                    case Look.YoungEarth or Look.FirstEarth:
                        MatterBodies.World(body.Facets, id, WorldFace.Young, 2, 2);
                        MatterBodies.World(body.Finer = new FacetMesh(), id, WorldFace.Young, 2, 3);
                        break;
                    case Look.Country:
                        MatterBodies.Country(body.Facets, id, 6);
                        body.Home = MatterBodies.CountryHome;
                        break;
                    case Look.Village: MatterBodies.Village(body.Facets, id, 3); break;
                    case Look.You: MatterBodies.Dusk(body.Facets, id, 9); break;
                    default: MatterBodies.World(body.Facets, id, WorldFace.Moon, 4, 2); break;
                }

                foreach (Spot spot in Spots)
                {
                    if (spot.Look != look || look == Look.FirstEarth || spot.Px < NamelessPx) continue;
                    LabelSpec label = new LabelSpec
                    {
                        Text = look == Look.Moon ? shell.Name : SpaceNames.Lines(shell.Name, shell.Width), Fixed = true, Priority = 60, SizePx = NamePx, Color = ViewNames.Bright,
                        AnchorKey = band != null ? KeyOf(body) : null, Ids = IdRange.Single(body.Id), Hidden = true, Tier = GlanceTier.Sizes,
                        Glance = (byte)(look == Look.Sky ? 4 : look == Look.Galaxy ? 5 : look == Look.Sun ? 6 : look == Look.Village ? 7 : 0)
                    };
                    names.Watch(ctx, label);
                    body.Names[spot.View] = label;
                }

                facets += body.Facets.Facets + (body.Finer?.Facets ?? 0);
                bodies.Add(body);
                if (look == Look.Sun) sun = body;
                if (look == Look.Moon) moon = body;
            }

            Debug.Log($"[Why] MatterBodiesLayer.Prepare {sw.ElapsedMilliseconds} ms: {bodies.Count} bodies, {facets} triangles");
        }

        static string KeyOf(Body body) => ThingOf(body) + "@" + body.Look;

        /// <summary>The anchor of the item it is: the Moon stands by the Earth's shell but is a thing of its own.</summary>
        static string ThingOf(Body body) => "matter:" + ItemOf(body.Look);

        public override void Upload(GraphContext ctx)
        {
            foreach (Body body in bodies)
            {
                if (body.Names.Count > 0 && body.Band != null && Anchors.TryGet(ThingOf(body), out Anchor thing))
                {
                    if (body.Look != Look.Moon) body.Thing = thing;
                    body.Here = new Anchor
                    {
                        Key = KeyOf(body), Label = thing.Label, Blurb = thing.Blurb, Level = thing.Level, YearsAgo = thing.YearsAgo, EndYearsAgo = thing.EndYearsAgo,
                        Y = thing.Y, Ids = thing.Ids, Tier = thing.Tier, Fixed = Vector3.zero
                    };
                    Anchors.Register(body.Here);
                }

                body.Material = FacetMesh.Material(Queue(body.Look, true));
                if (body.Material == null) return;
                Dress(body);
                Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 6);
                body.Coarse = body.Facets.ToMesh("Body" + body.Look, bounds);
                body.Fine = body.Finer?.ToMesh("Body" + body.Look + " fine", bounds);
                body.Renderer = AddMesh("Body" + body.Look, body.Coarse, body.Material);
                body.Cut = body.Renderer.GetComponent<MeshFilter>();
                body.Place = body.Renderer.transform;
                body.Frame = new GameObject("Frame" + body.Look).transform;
                body.Frame.SetParent(body.Place.parent, false);
                body.Place.SetParent(body.Frame, false);
                body.Renderer.enabled = false;
                body.Facets = body.Finer = null;
                if (body.Look != Look.You) continue;
                body.Head = new Head(body.Frame.parent, "man", PeoplesData.Blue, Queue(Look.You, true) + 1, "You at the end of the way") { Id = body.Id, Lives = true };
            }

            names.ShadeWith(AddMesh, "NamesOfBodies", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);
            wedges.Build(AddMesh);
            for (int i = 0; i < ends.Length; i++) ends[i] = new SpaceWedges.End();
            MoteMaterials.SetTips(tips, 0);
            Frontier.FrontierShots.Setting("wedge", Frame);
            current = this;
            SpaceStop.Reset();
        }

        /// <summary>
        /// The camera comes to one wedge: the one that opens to the blade named (the list of a film says wedge=sun). The view stays, so
        /// everything keeps its place.
        /// </summary>
        void Frame(string blade)
        {
            Body small = bodies.Find(b => b.Rank >= 0 && b.Shell.Key == blade && b.Now.HasValue);
            Body large = small == null ? null : bodies.Find(b => b.Rank == small.Rank + 1 && b.Now.HasValue);
            CameraRig rig = GraphRoot.Instance.Rig;
            if (large == null || rig == null)
            {
                Debug.LogError($"[Why] no wedge opens to '{blade}' in this view");
                return;
            }

            CameraPose pose = rig.Pose;
            Vector3 a = large.Place.position, b = small.Place.position, way = new Vector3(b.x - a.x, 0, b.z - a.z);
            // the camera goes round until the two stand side by side, the larger on the left (on a tall screen above), so that the wedge
            // is as long as they are far apart and its ribs face the eye
            bool tall = Screen.height > Screen.width;
            if (way.sqrMagnitude > 1e-8f) pose.Yaw = (tall ? Mathf.Atan2(-way.x, -way.z) : Mathf.Atan2(-way.z, way.x)) * Mathf.Rad2Deg;
            pose.Pitch = tall ? 62 : 46;
            // both bodies whole (each a quarter of the way between them) across two thirds of the picture, measured in the world, for what
            // is out of the picture now has no true place on the screen
            Transform eye = rig.Cam.transform;
            float depth = Vector3.Dot(rig.Pose.Target - eye.position, eye.forward), per = rig.PixelsPerUnit(rig.Pose.Target) * depth;
            float across = way.magnitude * (tall ? Mathf.Sin(pose.Pitch * Mathf.Deg2Rad) : 1) * (1 + 2 * StopShare);
            float far = per * across / (tall ? 0.50f * Screen.height : 0.66f * Screen.width);
            float most = viewDistance > 0 ? viewDistance : pose.Distance;
            pose.Target = Vector3.Lerp(a, b, 0.5f);
            pose.Distance = Mathf.Clamp(far, 0.06f * most, most);
            rig.FlyTo(pose, FrameSeconds);
            framed = small.Rank;
            framedPose = pose;
        }

        /// <summary>A person who has come this close (a share of the view's distance) and has one wedge before the eye is at a stop.</summary>
        const float CloseBy = 0.72f;

        /// <summary>The wedge the camera is at: the one it was sent to while it stays about there, else the one a hand has brought it to.</summary>
        int Stop(CameraRig rig)
        {
            GraphRoot root = GraphRoot.Instance;
            if (travels || GraphReveal.On || Xr.XrSession.Active || root == null || root.TourActive || root.CurrentPreset == null) return -1;
            if (lastView == null || !HasWedges(lastView) || ViewNames.Like(root.CurrentPreset) != lastView) return -1;
            CameraPose goal = rig.Goal;
            if (framed >= 0)
            {
                bool there = (goal.Target - framedPose.Target).magnitude < 0.3f * framedPose.Distance &&
                             Mathf.Abs(Mathf.Log(goal.Distance / framedPose.Distance)) < 0.3f;
                if (there) return framed;
                framed = -1;
            }

            return goal.Distance < CloseBy * viewDistance && !rig.Flying ? wedges.Looked(SpaceStop.Rank) : -1;
        }

        /// <summary>What may still be read at a stop: the names of its two bodies, its count and its tens.</summary>
        void Keep(int stop)
        {
            if (stop < 0) return;
            foreach (Body body in bodies)
                if (body.Now.HasValue && body.Name != null && (body.Rank == stop || body.Rank == stop + 1))
                    SpaceStop.Keep(body.Name);
            wedges.Keep(stop);
        }

        const float FrameSeconds = 1.8f;

        /// <summary>How each body takes the light and moves.</summary>
        static void Dress(Body body)
        {
            Material m = body.Material;
            bool flat = Flat(body.Look);
            m.SetFloat(LiftId, Lift);
            if (body.Look == Look.You) m.SetFloat("_ZWrite", 0);
            // a ball of many small facets shows their edges hardly at all, or it becomes a net
            if (!flat && body.Look != Look.You) m.SetVector("_Edge", new Vector4(1.15f, 0.022f, 0.55f, 0.07f));
            m.SetFloat(SpinId, body.Look switch
            {
                Look.Earth or Look.YoungEarth or Look.FirstEarth => EarthSpin,
                Look.Sun => SunSpin,
                Look.Moon => MoonSpin,
                Look.Stars => StarsSpin,
                _ => 0
            });
            // flat things are painted in the order they are made: what lies in a plane would only fight for the depth (what stands up out of it
            // hides what is behind it)
            bool stands = body.Look is Look.Stars or Look.Country or Look.Village;
            if (flat && !stands) m.SetFloat("_ZWrite", 0);
            // a light runs outward through the galaxy and the cloud, and down the threads of the web
            m.SetVector("_Run", flat && !stands && body.Look != Look.Planets ? new Vector4(0.09f, 0.8f, 0, 0.55f) : new Vector4(0, 0, 0, 0));
            if (flat) m.SetFloat("_Self", 0.7f);
            if (body.Look == Look.Sun)
            {
                m.SetFloat("_Self", 0.85f);
                m.SetVector("_Boil", new Vector4(0.34f, 0.28f, 0, 0));
            }

            // lava in the seams of the young Earth
            if (body.Look is Look.YoungEarth or Look.FirstEarth)
            {
                m.SetColor("_Crack", new Color(1.5f, 0.30f, 0.07f));
                m.SetVector("_Run", new Vector4(0.16f, 0.7f, 0, 0.6f));
            }
        }

        /// <summary>Where a ball stands larger than this many pixels across the middle, it is cut four times finer.</summary>
        const float FinePx = 100;

        /// <summary>
        /// Sets a body down as it stands now. A flat screen draws a ball toward its edge as an egg that points away from the middle; there it is drawn as much
        /// narrower, so that it looks as round as in the middle.
        /// </summary>
        static void Set(Body body, Vector3 at, Camera cam)
        {
            Vector3 ahead = cam.transform.forward, sight = (at - cam.transform.position).normalized;
            float straight = Mathf.Clamp(Vector3.Dot(ahead, sight), 0.5f, 1);
            Vector3 off = ahead - sight * straight;
            bool egg = !Xr.XrSession.Active && off.sqrMagnitude > 1e-6f;
            Quaternion frame = egg ? Quaternion.FromToRotation(Vector3.right, off) : Quaternion.identity;
            body.Frame.SetPositionAndRotation(at, frame);
            body.Frame.localScale = new Vector3(egg ? straight : 1, 1, 1);
            body.Place.localRotation = Quaternion.Inverse(frame) * body.Turn;
            body.Place.localScale = Vector3.one * body.Drawn;
        }

        /// <summary>Far to near; the Moon passes behind the Earth and before it. One of us stands where the river of people begins, and
        /// is drawn over it: the smallest of all, and the one that is looked for.</summary>
        static int Queue(Look look, bool front) => look == Look.You ? GraphMaterials.QueueHumans + 60 : GraphMaterials.QueueMatter + 3 + (look switch
        {
            Look.Sky or Look.Web or Look.Galaxy or Look.Stars or Look.Nebula or Look.Planets or Look.Rocky or Look.Country or Look.Village => 0,
            Look.Sun => 1,
            Look.Moon => front ? 4 : 2,
            _ => 3
        });

        /// <summary>Sets every body on its way to its place in the view, sized for the view's own camera.</summary>
        public override void OnFocus(ViewPreset preset)
        {
            if (layout == null || preset == null) return;
            names.OnFocus(preset);
            SpaceLaw.Head(preset);
            WarpState warp = preset.Warp();
            CameraPose pose = preset.Pose();
            look = Standing.Look(pose);
            Vector3 ahead = look * Vector3.forward;
            string view = ViewNames.Like(preset);
            bool tour = GraphRoot.Instance != null && GraphRoot.Instance.TourActive;
            if (tour && director == null)
                foreach (GraphModule module in GraphRoot.Instance.Modules)
                    if (module is DirectorMode found) director = found;
            eyeRight = Quaternion.Euler(0, pose.Yaw, 0) * Vector3.right;
            Body before = earth;
            earth = null;

            Camera cam = GraphRoot.Instance != null && GraphRoot.Instance.Rig != null ? GraphRoot.Instance.Rig.Cam : null;
            int wide = cam != null ? cam.pixelWidth : Screen.width, high = cam != null ? cam.pixelHeight : Screen.height;
            // a flight to another view: the old chain goes out where it stands, the new one grows as the camera arrives
            CameraRig flight = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            travels = lastView != null && view != lastView && preset.Id != "lens" && cam != null && !Xr.XrSession.Active && flight != null && flight.Flying;
            if (travels)
            {
                fromDistance = flight.Pose.Distance;
                foreach (Body body in bodies)
                {
                    body.Was = body.Renderer != null ? body.Alpha : 0;
                    if (body.Was <= 0) continue;
                    body.From = cam.WorldToScreenPoint(body.Place.position);
                    body.WasPx = body.Drawn * flight.PixelsPerUnit(body.Place.position);
                }
            }

            if (view != lastView) framed = -1;
            lastView = view;
            viewDistance = pose.Distance;
            float[] chain = Chain(preset, view, wide, high);

            foreach (Body body in bodies)
                if (body.Thing != null) body.Thing.Fixed = null;
            foreach (Body body in bodies)
            {
                body.Now = null;
                if (body.Name != null) body.Name.Hidden = true;
                body.Names.TryGetValue(view, out body.Name);
                foreach (Spot spot in Spots)
                {
                    if (spot.View != view || spot.Look != body.Look) continue;
                    if (body.Look == Look.Moon)
                    {
                        body.Now = spot;
                        break;
                    }

                    float u = spot.Ya > 0 ? DeepTime.Arc(spot.Ya) : chain != null ? chain[(int)body.Look] : float.NaN;
                    if (float.IsNaN(u)) break;
                    body.Now = spot;
                    body.ToU = u;
                    Vector3 at = GraphWarp.ToWorld(u, GraphStyle.MatterY, SpaceLaw.Ahead.Rho(u, body.Size), warp);
                    float depth = pose.Distance + Vector3.Dot(at - pose.Target, ahead);
                    body.ToRadius = spot.Px * Standing.Narrow * depth * 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
                    body.Seen = SpaceChain.Project(at, pose, wide, high);
                    body.SeenPx = spot.Px * Standing.Narrow * high / 1080f;
                    if (body.Look is Look.Earth or Look.YoungEarth) earth = body;
                    if (tour && body.Thing != null) body.Thing.Fixed = at; // what the tour speaks of is seen there, not on our line where it was born
                    break;
                }
            }

            // the largest first, as they are made
            int stand = 0;
            foreach (Body body in bodies)
                if (body.Now.HasValue && body.Look is not (Look.Moon or Look.FirstEarth)) stand++;
            int turn = 0;
            foreach (Body body in bodies)
            {
                if (!body.Now.HasValue) continue;
                body.Turnup = stand > 1 ? Mathf.Min(turn, stand - 1) / (float)(stand - 1) : 0;
                if (body.Look is not (Look.Moon or Look.FirstEarth)) turn++;
            }

            if (moon?.Now != null && earth != null) moon.ToRadius = earth.ToRadius * moon.Now.Value.Px / earth.Now.Value.Px;
            earth ??= before; // a view without an Earth: the old one carries the Moon while both go out
            Sides(wide, high, SpaceChain.Line(SpaceLaw.Ahead, warp, pose, wide, high));
        }

        /// <summary>Where the bodies of a view stand along their blades: found once for each view and screen.</summary>
        float[] Chain(ViewPreset preset, string view, int wide, int high)
        {
            if (chains.TryGetValue((view, wide, high), out float[] found)) return found;
            ViewPreset own = preset;
            if (preset.Id != view)
                foreach (ViewPreset p in ViewPresets.All)
                    if (p.Id == view) own = p;
            if (own.Id != view) return null;

            WarpState warp = own.Warp();
            CameraPose pose = own.Pose();
            SpaceLaw law = SpaceLaw.For(view, warp);
            float scale = Standing.Narrow * high / 1080f;
            List<SpaceChain.Body> line = new List<SpaceChain.Body>();
            List<Look> looks = new List<Look>();
            foreach (Body body in bodies) // the largest first, as they are made
                foreach (Spot spot in Spots)
                {
                    if (spot.View != view || spot.Look != body.Look || spot.Ya > 0 || body.Look == Look.Moon) continue;
                    // the Moon rides round its Earth and wants the room too
                    float room = body.Look is Look.Earth or Look.YoungEarth ? 1.45f : Edge(body.Look);
                    line.Add(new SpaceChain.Body
                    {
                        // a person is as near to our line as a size can be: it may lie over the line, where it is drawn on top
                        Size = body.Size, Radius = spot.Px * scale * room, Clear = body.Look != Look.You && (high > wide || body.Look == Look.Village),
                        Aside = body.Rank < 0
                    });
                    looks.Add(body.Look);
                }

            found = new float[Enum.GetValues(typeof(Look)).Length];
            for (int i = 0; i < found.Length; i++) found[i] = float.NaN;
            SpaceChain.Place[] places = new SpaceChain.Place[line.Count];
            (Rect keep, Rect[] clear) = Room(view, high > wide);
            Vector2? hub = null;
            if (own.Polar) hub = SpaceChain.Project(GraphWarp.ToWorld(layout.BigBangArc, GraphStyle.MatterY, 0, warp), pose, wide, high);
            float ends = Mathf.Lerp(BladeForm.EndsInLens, BladeForm.EndsOnClock, law.OnTheClock);
            SpaceChain.Solve(line, law, warp, pose, wide, high, ends, keep, clear, hub, places);
            for (int i = 0; i < places.Length; i++) found[(int)looks[i]] = places[i].U;
            chains[(view, wide, high)] = found;
            return found;
        }

        /// <summary>Each name goes where no wedge comes in: away from the body before and the body after, and on the screen.</summary>
        void Sides(int wide, int high, List<Vector2> line)
        {
            Vector2[] ways = { Vector2.down, Vector2.right, Vector2.left, Vector2.up };
            foreach (Body body in bodies)
            {
                if (!body.Now.HasValue || body.Look == Look.Moon) continue;
                float best = float.MaxValue;
                for (int side = 0; side < ways.Length; side++)
                {
                    Vector2 way = ways[side], at = (Vector2)body.Seen + way * (body.SeenPx + (side is 1 or 2 ? 0.07f : 0.035f) * high);
                    float cost = side == 0 ? 0 : side == 3 ? 0.25f : 0.35f;
                    foreach (Body other in bodies)
                    {
                        if (other == body || !other.Now.HasValue || other.Look is Look.Moon or Look.FirstEarth) continue;
                        float room = other.SeenPx + 0.05f * high, apart = ((Vector2)other.Seen - at).magnitude;
                        if (apart < room) cost += 3 * (1 - apart / room);
                        if (other.Rank >= 0 && body.Rank >= 0 && Mathf.Abs(other.Rank - body.Rank) <= 1) cost += 2 * Mathf.Max(0, Vector2.Dot(way, ((Vector2)other.Seen - (Vector2)body.Seen).normalized));
                    }

                    foreach (Vector2 p in line)
                    {
                        if (Mathf.Abs(p.x - at.x) > 0.06f * high || Mathf.Abs(p.y - at.y) > 0.035f * high) continue;
                        cost += 1.5f;
                        break;
                    }

                    if (at.x < 0.06f * wide || at.x > 0.94f * wide || at.y < 0.14f * high || at.y > 0.92f * high) cost += 4;
                    if (cost >= best) continue;
                    best = cost;
                    body.Side = side;
                }
            }
        }

        /// <summary>How far the growing edge of a body's shell has to come along the path for the shell to end at an arc.</summary>
        static float Comes(float u, double size) => GraphWarp.BasePath.Sigma(u, (float)DeepTime.YearsAgo(u)) + SpaceSight.Late * SpaceLaw.Now.Rho(u, size);

        /// <summary>The arc at which the thing came to be: where the data has no date, where the size of its blade leaves our line.</summary>
        static float Born(Body body) => body.Band != null ? DeepTime.Arc(body.Band.Item.StartYa)
            : (float)SpaceLaw.Now.ArcAt(Math.Max(SpaceLaw.Now.Born(body.Size), SpaceLaw.Now.TableFrom));

        /// <summary>While the graph grows (Genesis) a body comes to be as the edge passes its time, there where its shell is by then, and rides out on it to its place.</summary>
        static void Ride(Body body, float front, float width)
        {
            double size = body.Size;
            float from = Born(body), to = body.ToU, born = SpaceLaw.Now.Rho(from, size);
            float since = front + Kindles * width - Comes(from, size), edge = front - RidesBehind;
            body.Alpha = 0;
            if (since <= 0) return;
            if (edge >= Comes(to, size)) body.U = to;
            else
            {
                for (int i = 0; i < 18; i++)
                {
                    float mid = 0.5f * (from + to);
                    if (Comes(mid, size) < edge) from = mid;
                    else to = mid;
                }

                body.U = 0.5f * (from + to);
            }

            float swollen = body.U == body.ToU ? 1 : Mathf.InverseLerp(born, SpaceLaw.Now.Rho(body.ToU, size), SpaceLaw.Now.Rho(body.U, size));
            body.Radius = body.ToRadius * Mathf.Lerp(Seed * Mathf.SmoothStep(0, 1, since / SeedBy), 1, swollen);
            body.Alpha = 1;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (layout == null || rig == null || bodies.Count == 0 || bodies[0].Renderer == null) return;
            SpaceLaw.Tick();
            if (watch.Again() is ViewPreset view) OnFocus(view);
            float dt = GraphTime.Delta, k = 1 - Mathf.Exp(-Ease * dt);
            Vector3 eye = Standing.Eye(rig, look), head = look * Vector3.up;
            bool moved = false, grows = GraphReveal.On;
            Vector4 front = grows ? Shader.GetGlobalVector(FrontId) : default;
            int count = 0;

            // how much of a flight's time is up; while it is under way the chain goes out and comes up by that
            float share = travels ? rig.FlightShare : 1;
            if (share >= 1 || grows) travels = false;
            bool leaving = travels && share < GoneBy;
            Camera cam = rig.Cam;
            float tan = 2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(cam.pixelHeight, 1);
            StopRound(cam);
            foreach (Body body in bodies)
            {
                bool here = body.Now.HasValue && (body.Look != Look.Moon || earth != null), lights = here && body.Alpha <= 0;
                float alpha, grown = 1;
                if (grows && here)
                {
                    if (body.Look != Look.Moon) Ride(body, front.x, front.y);
                    else body.Alpha = earth.Alpha > 0 && front.x - RidesBehind > Comes(DeepTime.Arc(MoonYa), earth.Band.Size) ? Mathf.MoveTowards(body.Alpha, 1, dt * FadeSpeed) : 0;
                    moved = true;
                    alpha = body.Alpha;
                }
                else if (leaving)
                {
                    alpha = body.Was * (1 - Mathf.SmoothStep(0, 1, share / GoneBy));
                    moved = true;
                }
                else if (travels)
                {
                    float from = ComesFrom + ComesOver * body.Turnup;
                    grown = here ? Mathf.SmoothStep(0, 1, (share - from) / Grows) : 0;
                    alpha = Mathf.Clamp01(3 * grown);
                    if (here)
                    {
                        body.U = body.ToU;
                        body.Radius = body.ToRadius * grown;
                    }

                    moved = true;
                }
                else
                {
                    if (lights)
                    {
                        // it lights up where it belongs instead of sliding in from the last view
                        body.U = body.ToU;
                        body.Radius = body.ToRadius;
                    }

                    alpha = Mathf.MoveTowards(body.Alpha, here ? 1 : 0, dt * FadeSpeed);
                }

                moved |= alpha != body.Alpha;
                body.Alpha = alpha;
                float there = alpha * StopLight(body.Rank);
                bool shown = there > 0.002f;
                if (body.Renderer.enabled != shown) body.Renderer.enabled = shown;
                if (body.Head != null) body.Head.Shown = shown;
                if (body.Name != null && body.Name.Hidden == (here && !leaving && alpha > 0.5f && names.There && !(moonHid && body == moon) && !Said(body)))
                {
                    body.Name.Hidden = !body.Name.Hidden;
                    moved = true;
                }

                if (!shown) continue;
                if (leaving)
                {
                    // where it stood on the screen, as deep as it lay
                    float depth = body.From.z * rig.Pose.Distance / Mathf.Max(fromDistance, 1e-3f);
                    Vector3 held = cam.ScreenToWorldPoint(new Vector3(body.From.x, body.From.y, depth));
                    body.Drawn = body.WasPx * depth * tan;
                    Set(body, held, cam);
                    body.Material.SetVector(AtId, new Vector4(body.U, GraphStyle.MatterY, body.Rho, -1));
                    GraphMaterials.SetAlpha(body.Material, there);
                    ShowHead(body, cam, there);
                    continue;
                }

                if (here && !grows && !travels && body.Look != Look.Moon)
                {
                    float u = Mathf.Abs(body.ToU - body.U) < 1e-6f ? body.ToU : Mathf.Lerp(body.U, body.ToU, k);
                    float r = Mathf.Abs(body.ToRadius - body.Radius) < 1e-5f * body.ToRadius ? body.ToRadius : Mathf.Lerp(body.Radius, body.ToRadius, k);
                    moved |= u != body.U || r != body.Radius;
                    body.U = u;
                    body.Radius = r;
                }

                if (body.Look == Look.Moon) continue;
                body.Rho = SpaceLaw.Now.Rho(body.U, body.Size);
                Vector3 at = GraphWarp.ToWorld(body.U, GraphStyle.MatterY, body.Rho);
                body.Drawn = AtStop(body, at, rig);
                if (here) body.Turn = Quaternion.Slerp(body.Turn, Standing.Facing(at - eye, head, body.Now.Value.Above, body.Now.Value.Roll), lights || travels ? 1 : k);
                Set(body, at, rig.Cam);
                if (body.Fine != null)
                {
                    Mesh cut = body.Drawn * rig.PixelsPerUnit(at) / LabelSystem.UiScale > FinePx ? body.Fine : body.Coarse;
                    if (body.Cut.sharedMesh != cut) body.Cut.sharedMesh = cut;
                }

                // while the graph grows it glows from its own birth on, and cools as it rides out
                // a body a view shows belongs to no moment of the graph: it does not go out where the view's time does
                body.Material.SetVector(AtId, new Vector4(grows ? Born(body) : body.U, GraphStyle.MatterY, grows ? 0 : body.Rho, here && !grows ? -1 : 0));
                GraphMaterials.SetAlpha(body.Material, there);
                ShowHead(body, cam, there);
                // the strand of the cloud leads on, to the Sun and the Earth, and that of the first Earth to the grown one
                if (body.Band != null && body.Look is not (Look.Planets or Look.Nebula or Look.FirstEarth) && count < tips.Length)
                    tips[count++] = new Vector4(body.Band.Id, body.U, LetGoArc, Mathf.Lerp(1, RunsOn, alpha));
            }

            if (!leaving && earth != null && earth.Alpha > 0)
            {
                // daylight from the Sun where it is on the graph, or from the upper left
                Vector3 light = sun != null && sun.Alpha > 0
                    ? sun.Place.position - earth.Place.position + Vector3.up * (0.6f * (sun.Place.position - earth.Place.position).magnitude)
                    : Vector3.up - eyeRight;
                earth.Material.SetVector(LightId, new Vector4(light.x, light.y, light.z, 0.72f));
                if (moon.Alpha > 0)
                {
                    float turn = (float)(FlowClock.Seconds / MoonSeconds % 1.0) * 2 * Mathf.PI;
                    moon.U = earth.U;
                    moon.Rho = earth.Rho;
                    moon.Radius = earth.Radius * (moon.ToRadius / Mathf.Max(earth.ToRadius, 1e-6f));
                    moon.Drawn = earth.Drawn * (moon.ToRadius / Mathf.Max(earth.ToRadius, 1e-6f));
                    if (moon.Now.HasValue) moon.Turn = Standing.Facing(earth.Place.position - eye, head, moon.Now.Value.Above, 0);
                    Vector3 off = moon.Turn * new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * (MoonWay * earth.Drawn);
                    Set(moon, earth.Place.position + off, rig.Cam);
                    moon.Material.SetVector(AtId, new Vector4(grows ? DeepTime.Arc(MoonYa) : moon.U, GraphStyle.MatterY, grows ? 0 : moon.Rho, moon.Now.HasValue && !grows ? -1 : 0));
                    moon.Material.SetVector(LightId, new Vector4(light.x, light.y, light.z, 0.72f));
                    moon.Material.renderQueue = Queue(Look.Moon, Mathf.Sin(turn) < 0);
                    moonHid = MoonWay * Mathf.Abs(Mathf.Cos(turn)) < (Mathf.Sin(turn) > 0 ? HidBehind : HidBefore);
                    GraphMaterials.SetAlpha(moon.Material, moon.Alpha);
                }
            }

            MoteMaterials.SetTips(tips, count);
            Ends(rig, leaving);
            wedges.Tick(ctx, rig, ends);
            int stop = Stop(rig);
            Keep(stop);
            SpaceStop.Tick(ctx, rig, stop);
            Names(ctx, rig, moved);
            names.Tick(ctx, rig);
        }

        /// <summary>At a stop only the two bodies of the wedge are there, and both of them as large as the way between them asks:
        /// that share of the distance between their middles. The rest give way.</summary>
        const float StopShare = 0.25f;

        /// <summary>The radius (pixels) of the two bodies of the stop one is at, or was at last.</summary>
        float round;

        void StopRound(Camera cam)
        {
            int rank = SpaceStop.Rank;
            if (rank < 0 || rank + 1 >= ends.Length || ends[rank] == null || !ends[rank].Here || !ends[rank + 1].Here) return;
            Vector3 a = cam.WorldToScreenPoint(ends[rank].Centre), b = cam.WorldToScreenPoint(ends[rank + 1].Centre);
            if (a.z > 0 && b.z > 0) round = StopShare * Mathf.Min(((Vector2)a - (Vector2)b).magnitude, 0.9f * Mathf.Min(cam.pixelWidth, cam.pixelHeight));
        }

        static float OfStop(int rank) => rank < 0 ? 0 : Mathf.Clamp01(1.5f - Mathf.Abs(rank - (SpaceStop.At + 0.5f)));

        /// <summary>The share of itself a body of a rank keeps at a stop.</summary>
        static float StopLight(int rank) => SpaceStop.Shown <= 0 ? 1 : Mathf.Lerp(1, OfStop(rank), SpaceStop.Shown);

        /// <summary>The radius of a body as it is drawn: its view's own, or at its stop the stop's.</summary>
        float AtStop(Body body, Vector3 at, CameraRig rig)
        {
            float mine = SpaceStop.Shown * OfStop(body.Rank), per = rig.PixelsPerUnit(at);
            if (mine <= 0 || round <= 0 || per <= 0) return body.Radius;
            return Mathf.Lerp(body.Radius, Mathf.Clamp(round / per, 0.35f * body.Radius, 3.5f * body.Radius), mine);
        }

        /// <summary>A head is so many radii of its body high; it looks out of the picture and a little back to where it came from, so
        /// that one sees a face and not a skull.</summary>
        const float HeadHigh = 2.15f, HeadTurn = 38;

        void ShowHead(Body body, Camera cam, float alpha)
        {
            Head head = body.Head;
            if (head?.Shape == null) return;
            HeadShape shape = head.Shape;
            Transform eye = cam.transform;
            Vector3 at = body.Frame.position, toward = (eye.position - at).normalized;
            // the next larger body is what it looks back to
            Vector3 whole = body.Rank + 1 < ends.Length && ends[body.Rank + 1] != null && ends[body.Rank + 1].Here ? ends[body.Rank + 1].Centre : at - eye.right;
            float side = Vector3.Dot(whole - at, eye.right) >= 0 ? 1 : -1;
            Quaternion facing = Quaternion.LookRotation(Vector3.RotateTowards(toward, side * eye.right, HeadTurn * Mathf.Deg2Rad, 0), eye.up);
            float size = HeadHigh * body.Drawn / Mathf.Max(shape.Top - shape.Foot, 1e-3f);
            Vector3 middle = new Vector3(0, 0.5f * (shape.Top + shape.Foot), 0.5f * (shape.Front + shape.Back));
            head.Root.SetPositionAndRotation(at - facing * middle * size, facing);
            head.Root.localScale = Vector3.one * size;
            head.Alpha = alpha;
            head.Bright = 1.15f;
            head.Tick();
        }

        /// <summary>What the wedges are drawn between: each body as it stands now, by the rank of its blade.</summary>
        void Ends(CameraRig rig, bool leaving)
        {
            foreach (SpaceWedges.End end in ends)
            {
                end.Here = false;
                end.Alpha = 0;
            }

            Vector3 eye = rig.Cam.transform.position, right = rig.Cam.transform.right, up = rig.Cam.transform.up;
            Array.Clear(carried, 0, carried.Length);
            foreach (Body body in bodies)
            {
                if (body.Alpha <= 0 || body.Rank >= ends.Length) continue;
                if (body.Rank < 0)
                {
                    // what lies between two blades ends no wedge, but no word lies on it
                    if (StopLight(body.Rank) > 0.3f) wedges.Covers(body.Place.position, body.Drawn * Edge(body.Look));
                    continue;
                }

                carried[body.Rank] = Mathf.Max(carried[body.Rank], body.Alpha);

                SpaceWedges.End end = ends[body.Rank];
                // a body that goes does not push away one that stands. The bodies of the view one is leaving keep their wedges while they go
                // out
                bool stands = leaving || body.Now.HasValue;
                if (end.Here && !stands) continue;
                if (!end.Here && end.Alpha > body.Alpha && !stands) continue;
                end.Here = stands;
                end.Alpha = body.Alpha;
                end.Rank = body.Rank;
                end.U = body.U;
                end.Size = body.Size;
                end.Centre = body.Place.position;
                // the stars stand up out of their plane: a ball as high as they reach
                if (body.Look == Look.Stars) wedges.Covers(end.Centre, 1.0f * body.Drawn);
                float edge = Edge(body.Look), r = body.Drawn;
                if (Flat(body.Look))
                {
                    Vector3 home = body.Look == Look.Galaxy ? MatterBodies.GalaxyHome(FlowClock.Seconds) : body.Home;
                    end.Diamond = body.Place.TransformPoint(home);
                    for (int i = 0; i < SpaceWedges.OutlinePoints; i++)
                    {
                        float a = i * 2 * Mathf.PI / SpaceWedges.OutlinePoints;
                        end.Outline[i] = body.Place.TransformPoint(new Vector3(Mathf.Cos(a) * edge, 0, Mathf.Sin(a) * edge));
                    }
                }
                else
                {
                    // a ball shows its spot on the face it turns to us, a little to one side of the middle
                    end.Diamond = end.Centre + (eye - end.Centre).normalized * r + (right * 0.30f - up * 0.16f) * r;
                    for (int i = 0; i < SpaceWedges.OutlinePoints; i++)
                    {
                        float a = i * 2 * Mathf.PI / SpaceWedges.OutlinePoints;
                        end.Outline[i] = end.Centre + (right * Mathf.Cos(a) + up * Mathf.Sin(a)) * (r * edge);
                    }
                }
            }

            if (ExpansionGridLayer.Current != null) ExpansionGridLayer.Current.Carry(carried);
        }

        /// <summary>The arrow of the tour says the name of what it points at: the body does not say it again.</summary>
        bool Said(Body body) => director != null && body.Thing != null && director.AttentionTarget == body.Thing;

        /// <summary>The names keep beside their bodies while these and the camera move.</summary>
        void Names(GraphContext ctx, CameraRig rig, bool moved)
        {
            Vector3 head = rig.Cam.transform.up;
            foreach (Body body in bodies)
            {
                if (body.Name == null || body.Name.Hidden || !body.Now.HasValue) continue;
                Vector2 way = default;
                if (body == moon)
                {
                    // the name rides with it round the Earth; a click on it comes to the two of them, for it does not wait
                    if (earth == null) continue;
                    way = (Vector2)(rig.Cam.WorldToScreenPoint(moon.Place.position) - rig.Cam.WorldToScreenPoint(earth.Place.position)) / LabelSystem.UiScale;
                }

                if (body.Here != null) body.Here.Fixed = (body == moon ? earth : body).Place.position;
                float r = body.Drawn * rig.PixelsPerUnit(body.Place.position) / LabelSystem.UiScale;
                // before every body, at the same place on the screen: no disc beside it hides a letter
                Vector3 data = Vector3.LerpUnclamped(rig.Cam.transform.position, (body == moon ? earth : body).Place.position, SpaceWedges.Forward);
                moved |= (data - body.Name.Data).sqrMagnitude > 1e-8f;
                body.Name.Data = data;

                // a flat body is as high as it is seen from above
                float s = Vector3.Dot(body.Turn * Vector3.right, head), t = Vector3.Dot(body.Turn * Vector3.forward, head);
                float high = Flat(body.Look) ? r * Edge(body.Look) * Mathf.Sqrt(s * s + t * t) : r * Edge(body.Look);
                float half = r * Edge(body.Look);
                if (body.Head != null) high = (half = 0.5f * HeadHigh * r) + 14;
                // two lines of a name: the lower hangs under the point the label stands at. At a stop the wedge runs across (on a tall
                // screen down), and each name keeps to the far side of it
                bool stopped = SpaceStop.Rank >= 0 && (body.Rank == SpaceStop.Rank || body.Rank == SpaceStop.Rank + 1);
                int side = body == moon ? 0 : !stopped ? body.Side : ScreenLayout.IsPortrait && body.Rank == SpaceStop.Rank + 1 ? 3 : 0;
                // (a body close before the eye stands out further toward it than its measure across says: the name keeps clear of its rim)
                if (stopped) high += (body.Look == Look.Stars ? 0.34f : 0.14f) * half + 6;
                moved |= Standing.Beside(body.Name, side, way + side switch
                {
                    1 => new Vector2(half + 12, 0),
                    2 => new Vector2(-half - 12, 0),
                    3 => new Vector2(0, high + 28),
                    _ => new Vector2(0, -high - 22)
                }, body == moon ? 0 : 1.5f);
                // a name of the first picture must stand: where its place is cut by the edge or taken, it slides to a side, or goes over
                if (body.Name.Glance > 0 && side is 0 or 3)
                {
                    Vector2[] others = body.Name.Fallbacks ??= new Vector2[3];
                    others[0] = new Vector2(0.5f * body.Name.Width, -high - 22);
                    others[1] = new Vector2(-0.5f * body.Name.Width, -high - 22);
                    others[2] = new Vector2(0, high + 28);
                }
            }

            if (moved) names.Moved(ctx);
        }
    }
}
