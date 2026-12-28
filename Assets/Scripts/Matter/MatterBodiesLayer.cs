using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Why.Director;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// What our own matter once was: everything there is, the galaxy, the cloud that fell in, the Sun, the Earth, a village, one of us. Each floats as an icon at
    /// mid distance over the fan of the blades, above the blade of its own size or close to it (<see cref="SpaceChain"/> finds the places), and from each a thin
    /// line leads to the inner curve, to the moment our own matter was that (<see cref="SpaceLeads"/>). The size drawn is for the eye; the size written under the
    /// name and the moment the line leads to are measured. On the curve itself, small and at their true times, lie the cloud the Sun came from, the disc, the Sun
    /// and the first Earth.
    /// </summary>
    public sealed class MatterBodiesLayer : GraphLayer
    {
        public override int Order => 8;
        public override IEnumerable<string> RequiredTexts => new[] { MatterLayer.DataPath };

        /// <summary>From the largest size to the smallest; after them what lies on our own line, and what rides along.</summary>
        enum Look
        {
            Sky,
            Web,
            Galaxy,
            Nebula,
            Planets,
            Rocky,
            Sun,
            Earth,
            YoungEarth,
            Village,
            You,

            /// <summary>On our own line, small: the cloud, the disc, the Sun, and the Earth just formed, where Theia strikes it.</summary>
            FirstCloud,
            FirstDisc,
            FirstSun,
            FirstEarth,
            Moon
        }

        /// <summary>A body in a view: its radius in pixels at 1080p from the view's own camera, how far that camera looks down on its
        /// plane (degrees; 90 from straight above its pole) and how it leans to the side.</summary>
        readonly struct Spot
        {
            public readonly string View;
            public readonly Look Look;
            public readonly float Px, Above, Roll;

            public Spot(string view, Look look, float px, float above, float roll = 0)
            {
                View = view;
                Look = look;
                Px = px;
                Above = above;
                Roll = roll;
            }
        }

        static readonly Spot[] Spots =
        {
            new Spot("overview", Look.Sky, 34, 40),
            new Spot("overview", Look.Web, 36, 40, 14),
            new Spot("overview", Look.Galaxy, 38, 32, 20),
            new Spot("overview", Look.Nebula, 30, 32, -6),
            new Spot("overview", Look.Rocky, 30, 33),
            new Spot("overview", Look.Sun, 24, 20),
            new Spot("overview", Look.Earth, 24, 22, 16),
            new Spot("overview", Look.Village, 27, 38),
            new Spot("overview", Look.You, 27, 10),
            new Spot("overview", Look.Moon, 6, 14),
            new Spot("overview", Look.FirstCloud, 13, 32, -6),
            new Spot("overview", Look.FirstSun, 5, 20),

            new Spot("cosmos", Look.Sky, 62, 42),
            new Spot("cosmos", Look.Web, 62, 40, -6),
            new Spot("cosmos", Look.Galaxy, 66, 32, 12),
            new Spot("cosmos", Look.Nebula, 52, 32, -6),
            new Spot("cosmos", Look.Rocky, 48, 33),
            new Spot("cosmos", Look.Sun, 36, 20),
            new Spot("cosmos", Look.YoungEarth, 34, 22, 16),
            new Spot("cosmos", Look.FirstCloud, 22, 32, -6),
            new Spot("cosmos", Look.FirstSun, 8, 20),
            new Spot("cosmos", Look.FirstEarth, 6, 22, 16),

            new Spot("stars", Look.Nebula, 80, 32, -6),
            new Spot("stars", Look.Planets, 62, 33),
            new Spot("stars", Look.Rocky, 66, 33),
            new Spot("stars", Look.Sun, 54, 20),
            new Spot("stars", Look.YoungEarth, 50, 22, 16),
            new Spot("stars", Look.Moon, 13, 14),
            new Spot("stars", Look.FirstCloud, 46, 28, -6),
            new Spot("stars", Look.FirstDisc, 30, 28),
            new Spot("stars", Look.FirstSun, 15, 20),
            new Spot("stars", Look.FirstEarth, 13, 22, 16),

            new Spot("earth", Look.Rocky, 74, 33),
            new Spot("earth", Look.Sun, 62, 20),
            new Spot("earth", Look.YoungEarth, 78, 22, 16),
            new Spot("earth", Look.Moon, 27, 12),
            new Spot("earth", Look.FirstCloud, 34, 28, -6),
            new Spot("earth", Look.FirstSun, 15, 20),
            new Spot("earth", Look.FirstEarth, 20, 22, 16)
        };

        /// <summary>The part of the screen a view's icons may stand in, in it what others have, where no icon stands, and the words no line runs through (shares, from
        /// the bottom left).</summary>
        static (Rect keep, Rect[] clear, Rect[] words) Room(string view, bool tall)
        {
            Rect Box(float x0, float y0, float x1, float y1) => Rect.MinMaxRect(x0, y0, x1, y1);
            if (view == "overview")
                // (the rules and their strand to the Big Bang have the lower left)
                return tall
                    ? (Box(0.03f, 0.30f, 0.97f, 0.88f), new[] { Box(0.24f, 0.3f, 0.65f, 0.6f) }, new[] { Box(0.28f, 0.48f, 0.39f, 0.5f) })
                    : (Box(0.06f, 0.36f, 0.94f, 0.92f), new[] { Box(0.36f, 0.36f, 0.58f, 0.72f), Box(0.30f, 0.36f, 0.42f, 0.54f) },
                        new[] { Box(0.365f, 0.58f, 0.402f, 0.605f) });
            if (view == "cosmos")
                // (on a tall screen the line of time and its dates run down the lower left)
                return tall
                    ? (Box(0.01f, 0.185f, 0.99f, 0.88f), new[] { Box(0.42f, 0.79f, 1, 0.86f), Box(0, 0.15f, 0.27f, 0.46f), Box(0.19f, 0.745f, 0.36f, 0.77f) }, new[] { Box(0.19f, 0.745f, 0.35f, 0.77f) })
                    : (Box(0.02f, 0.14f, 0.98f, 0.91f), new[] { Box(0, 0.59f, 0.20f, 0.80f), Box(0.20f, 0.72f, 0.45f, 0.80f), Box(0, 0.84f, 0.30f, 1) },
                        new[] { Box(0.19f, 0.56f, 0.23f, 0.58f), Box(0.64f, 0.27f, 0.72f, 0.295f) });
            // (the moments of our line are named to the right of it on a tall screen)
            if (tall)
                return view == "stars"
                    ? (Box(0.01f, 0.20f, 0.99f, 0.88f), new[] { Box(0.19f, 0.64f, 0.36f, 0.71f) }, new[] { Box(0.21f, 0.685f, 0.36f, 0.705f), Box(0.2f, 0.645f, 0.36f, 0.67f) })
                    : (Box(0.01f, 0.20f, 0.99f, 0.88f), new[] { Box(0.2f, 0.835f, 0.56f, 0.88f) }, new[] { Box(0.32f, 0.845f, 0.56f, 0.865f) });
            // (in Early Earth the collision is named beside the line's beginning, where no icon may stand)
            Rect title = Box(0, 0.84f, 0.30f, 1), buttons = Box(0.76f, 0.91f, 1, 1);
            return view == "earth"
                ? (Box(0.02f, 0.14f, 0.98f, 0.91f), new[] { title, buttons, Box(0.18f, 0.55f, 0.37f, 0.72f) }, new[] { Box(0.225f, 0.615f, 0.34f, 0.64f), Box(0.255f, 0.68f, 0.35f, 0.7f) })
                : (Box(0.02f, 0.14f, 0.98f, 0.91f), new[] { title, buttons }, Array.Empty<Rect>());
        }

        /// <summary>Lies on our own line, at its own time, instead of floating over the fan.</summary>
        static bool OnLine(Look look) => look is Look.FirstCloud or Look.FirstDisc or Look.FirstSun or Look.FirstEarth;

        /// <summary>
        /// When our own matter was that (years ago), where the data says it: the start of the item, the Holocene for a village (matter.json has no date for the first
        /// village; the source of that epoch says that its steady climate made farming, and so villages, possible), the first people for one of us.
        /// </summary>
        static double WasYa(Look look, MatterBand band, List<MatterEpoch> epochs)
        {
            switch (look)
            {
                case Look.Rocky or Look.FirstDisc: return EpochYa(epochs, "solar_system_forms", 4.568e9);
                case Look.Village: return EpochYa(epochs, "holocene", 11_700);
                case Look.You: return SpaceLaw.PeopleYa;
                case Look.FirstEarth: return FirstEarthYa;
                case Look.Sky: return MatterLayout.AgeYears;
                default: return band != null ? band.Item.StartYa : SpaceLaw.EarthYa;
            }
        }

        /// <summary>The first Earth stands where Theia is about to strike it, a little before the Moon came of that.</summary>
        const double FirstEarthYa = 4.508e9;

        /// <summary>Which icons a view shows, by the key of the thing, and at which arc the line of each ends.</summary>
        public static IEnumerable<(string view, string thing, float u)> Ends(MatterFile file)
        {
            MatterLayout layout = MatterLayout.Build(file);
            foreach (Spot spot in Spots)
            {
                if (OnLine(spot.Look) || spot.Look == Look.Moon) continue;
                string item = ItemOf(spot.Look);
                yield return (spot.View, BladeOf(spot.Look) ?? BetweenOf(spot.Look), DeepTime.Arc(WasYa(spot.Look, item != null ? layout.Find(item) : null, file.Epochs)));
            }
        }

        static double EpochYa(List<MatterEpoch> epochs, string id, double otherwise)
        {
            foreach (MatterEpoch epoch in epochs)
                if (epoch.Id == id) return epoch.Ya;
            return otherwise;
        }

        /// <summary>How near the pointer has to come to the line of an icon (px at 1080p).</summary>
        const float LeadPx = 7;

        /// <summary>The icon a look falls on first, if any, or else the one whose line runs under the pointer: what it is, and where to come to it: its place and its
        /// radius (world units), the Earth's for the Moon, which does not wait.</summary>
        public static bool Under(CameraRig rig, Vector2 pointer, out SpaceShell thing, out Vector3 at, out float radius)
        {
            thing = null;
            at = default;
            radius = 0;
            if (current == null || rig == null || rig.Cam == null) return false;
            Camera cam = rig.Cam;
            Ray look = cam.ScreenPointToRay(pointer);
            float nearest = float.MaxValue;
            Body found = null;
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
                found = body;
            }

            if (found == null)
            {
                float least = LeadPx * LabelSystem.UiScale;
                foreach (Body body in current.bodies)
                {
                    if (!body.Now.HasValue || !body.Leads || body.Alpha < 0.5f) continue;
                    Vector3 a = cam.WorldToScreenPoint(body.Place.position), b = cam.WorldToScreenPoint(body.End);
                    if (a.z <= 0 || b.z <= 0) continue;
                    float off = SpaceChain.FromSegment(pointer, a, b);
                    if (off >= least) continue;
                    least = off;
                    found = body;
                }
            }

            if (found == null) return false;
            thing = found.Shell;
            Body seat = found.Look == Look.Moon && current.earth != null ? current.earth : found;
            at = seat.Place.position;
            radius = seat.Drawn;
            return true;
        }

        /// <summary>The thing whose name a label is, or null; <paramref name="says"/>: the HUD has no card of its own for it.</summary>
        public static SpaceShell Named(LabelSpec label, out bool says)
        {
            says = false;
            if (current == null || label == null) return null;
            foreach (Body body in current.bodies)
            {
                if (body.Name != label) continue;
                says = label.AnchorKey == null;
                return body.Shell;
            }

            return null;
        }

        static MatterBodiesLayer current;

        void OnDestroy()
        {
            if (current != this) return;
            current = null;
            leads.Destroy();
            FastFlight.Reset();
        }

        /// <summary>The views in which a body stands for an item of the red layer: the item's own name stays away there.</summary>
        public static string[] StandsIn(string item)
        {
            List<string> views = new List<string>();
            foreach (Spot spot in Spots)
                if (ItemOf(spot.Look) == item && !views.Contains(spot.View)) views.Add(spot.View);

            return views.ToArray();
        }

        /// <summary>The blade each body stands on, or null where it lies between two.</summary>
        static string BladeOf(Look look) => look switch
        {
            Look.Sky => "everything",
            Look.Web => "supercluster",
            Look.Galaxy => "milky_way",
            Look.Nebula or Look.FirstCloud => "cloud",
            Look.Rocky => "rocky",
            Look.Sun or Look.FirstSun => "sun",
            Look.Village => "village",
            Look.You => "you",
            _ => null
        };

        /// <summary>The thing of those between the blades that a body is, where it is not on a blade.</summary>
        static string BetweenOf(Look look) => look switch
        {
            Look.Planets or Look.FirstDisc => "solar_system",
            Look.Moon => "moon",
            _ => "earth"
        };

        /// <summary>How wide a body truly is (log10 of the metres): as the data has it, where it has none as said here. It floats over the
        /// blade of this size or close to it.</summary>
        static double SizeOf(Look look, SpaceShell shell, MatterBand band) => look switch
        {
            Look.Moon => SpaceShells.Moon.Size,
            Look.You => SpaceLaw.PersonSize,
            _ => band != null ? band.Size : shell.Size
        };

        /// <summary>The item of the red layer a body is, or null where the data has none.</summary>
        static string ItemOf(Look look) => look switch
        {
            Look.Sky => "universe",
            Look.Web => "virgo_supercluster",
            Look.Galaxy => "milky_way",
            Look.Nebula or Look.FirstCloud => "solar_nebula",
            Look.Planets or Look.FirstDisc => "other_planets",
            Look.Sun or Look.FirstSun => "sun",
            Look.Moon => "moon",
            Look.Rocky or Look.Village or Look.You => null,
            _ => "earth"
        };

        /// <summary>A thing drawn in one plane, to be looked down on: the others are balls.</summary>
        static bool Flat(Look look) => look is not (Look.Sun or Look.FirstSun or Look.Earth or Look.YoungEarth or Look.FirstEarth or Look.Moon or Look.You);

        /// <summary>How far out its rim lies, in its own radius.</summary>
        static float Edge(Look look) => look switch
        {
            Look.Sky or Look.Web => 1.09f,
            Look.Galaxy or Look.Nebula or Look.Planets => 1.04f,
            Look.Rocky => 1.12f, // the splinters of the belt stand out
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
        const float EarthSpin = 1f / 40, SunSpin = 1f / 90, MoonSpin = 1f / 60;

        /// <summary>A body stands this many of its radii before the shells behind it.</summary>
        const float Lift = 1.1f;

        /// <summary>A name lies so far from the eye, in shares of the way to its body: no disc beside it hides a letter.</summary>
        const float Forward = 0.7f;

        /// <summary>An icon that is pointed at, or its line, is drawn so much larger; how fast it takes the light and lets go.</summary>
        const float Pointed = 0.1f, PointSpeed = 6;

        const float Ease = 2.6f, FadeSpeed = 2f;

        /// <summary>On a flight from one view to another, as shares of its time: the old view's bodies go out where they stand, then nothing
        /// of them is there while the picture moves under them, and the new ones come up one after the other, the last as the camera arrives.</summary>
        const float GoneBy = 0.2f, ComesFrom = 0.6f, ComesOver = 0.26f, Grows = 0.14f;

        /// <summary>While the graph grows: a body kindles in the soft light ahead of the growing edge (at this share of its width) and rides out so far behind the
        /// edge of its blade (units of the path); just born it has this share of its size, once the edge has gone so far on.</summary>
        const float Kindles = 0.7f, RidesBehind = 0.15f, Seed = 0.34f, SeedBy = 0.9f;

        sealed class Body
        {
            public Look Look;

            /// <summary>What it is called and, on a blade, which; how wide it truly is; and the band of matter it is (null where the data
            /// has none).</summary>
            public SpaceShell Shell;
            public double Size;
            public MatterBand Band;

            /// <summary>The arc at which our own matter was that: there its line ends, and there one on our line lies. Whether it has a line at all.</summary>
            public float Was;
            public bool Leads;

            /// <summary>Where its line ends in the world, and how much it is pointed at (0 to 1).</summary>
            public Vector3 End;
            public float Lit;

            public int Id;
            public FacetMesh Facets, Finer;

            /// <summary>One of us is a head with the mind in it, as everywhere (Heads/Head.cs); its facets are only the dusk behind.</summary>
            public Head Head;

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
            public SpaceChain.Place To;
            public float ToRadius;

            /// <summary>Where the view's own camera sees it (pixels, depth) and how large.</summary>
            public Vector3 Seen, SeenEnd;
            public float SeenPx;

            /// <summary>At the start of a flight: how much of it was there, where on the screen and how large (pixels, depth); and its place
            /// in the order in which the new view's come up.</summary>
            public float WasThere, WasPx, Turnup;
            public Vector3 From;

            /// <summary>The side its name goes (0 under it, 1 right, 2 left, 3 over).</summary>
            public int Side;

            /// <summary>Where it floats now: over the blade of which size, how many e-folds out on it, how high; its radius, that drawn, how much of it there is.</summary>
            public double Over;
            public float S, High, Radius, Drawn, Alpha;
            public Quaternion Turn = Quaternion.identity;
        }

        static readonly int SpinId = Shader.PropertyToID("_Spin"), LightId = Shader.PropertyToID("_Light"),
            AtId = Shader.PropertyToID("_At"), FrontId = Shader.PropertyToID("_WhyReveal"), LiftId = Shader.PropertyToID("_Lift");

        readonly List<Body> bodies = new List<Body>();
        readonly SpaceLeads leads = new SpaceLeads();

        /// <summary>Where the icons of a view float, by look, for a screen.</summary>
        readonly Dictionary<(string, int, int), SpaceChain.Place[]> chains = new Dictionary<(string, int, int), SpaceChain.Place[]>();
        string lastView;
        bool travels;
        float fromDistance;
        readonly ViewNames names = new ViewNames();
        ViewWatch watch;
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
            foreach (Look look in (Look[])Enum.GetValues(typeof(Look)))
            {
                string item = ItemOf(look), blade = BladeOf(look);
                SpaceShell shell = blade != null ? blades.Find(x => x.Key == blade) : between.Find(x => x.Key == BetweenOf(look));
                if (shell == null) continue;
                MatterBand band = item != null ? layout.Find(item) : null;
                Body body = new Body
                {
                    Look = look, Shell = shell, Size = SizeOf(look, shell, band), Band = look == Look.Moon ? layout.Find("earth") : band, Leads = !OnLine(look) && look != Look.Moon,
                    Facets = new FacetMesh()
                };
                body.Id = band != null ? band.Id : shell.Id;
                body.Was = DeepTime.Arc(WasYa(look, band, file.Epochs));
                float id = body.Id;
                switch (look)
                {
                    case Look.Sky: MatterBodies.Sky(body.Facets, id, 8); break;
                    case Look.Web: MatterBodies.Web(body.Facets, id, 24); break;
                    case Look.Galaxy: MatterBodies.Galaxy(body.Facets, id, 7); break;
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
                    case Look.YoungEarth:
                        MatterBodies.World(body.Facets, id, WorldFace.Young, 2, 2);
                        MatterBodies.World(body.Finer = new FacetMesh(), id, WorldFace.Young, 2, 3);
                        break;
                    case Look.Village: MatterBodies.Village(body.Facets, id, 3); break;
                    case Look.You: MatterBodies.Dusk(body.Facets, id, 9); break;
                    case Look.FirstCloud or Look.FirstDisc or Look.FirstSun or Look.FirstEarth: break; // the same thing once more (Twin)
                    default: MatterBodies.World(body.Facets, id, WorldFace.Moon, 4, 2); break;
                }

                foreach (Spot spot in Spots)
                {
                    if (spot.Look != look || OnLine(look) || spot.Px < NamelessPx) continue;
                    LabelSpec label = new LabelSpec
                    {
                        Text = look == Look.Moon ? shell.Name : SpaceNames.Lines(shell.Name, shell.Width), Fixed = true, Priority = 60, SizePx = NamePx, Color = ViewNames.Bright,
                        AnchorKey = band != null ? KeyOf(body) : null, Ids = IdRange.Single(body.Id), Hidden = true, Tier = GlanceTier.Sizes,
                        Glance = (byte)(look == Look.Sky ? 4 : look == Look.Galaxy ? 5 : look == Look.Sun ? 6 : look == Look.Village ? 7 : 0)
                    };
                    if (label.AnchorKey == null) label.OnClick = () => Come(body);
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

        /// <summary>What one on our own line is cut like.</summary>
        static Look Twin(Look look) => look switch
        {
            Look.FirstCloud => Look.Nebula,
            Look.FirstDisc => Look.Planets,
            Look.FirstSun => Look.Sun,
            _ => Look.YoungEarth
        };

        /// <summary>The camera comes to an icon.</summary>
        static void Come(Body body)
        {
            CameraRig rig = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            if (rig != null && body.Now.HasValue) SpacePointer.Come(rig, body.Place.position, body.Drawn);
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
                body.Coarse = OnLine(body.Look) ? bodies.Find(b => b.Look == Twin(body.Look)).Coarse : body.Facets.ToMesh("Body" + body.Look, bounds);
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
            leads.Build(AddMesh);
            current = this;
            FastFlight.Reset();
        }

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
                Look.Sun or Look.FirstSun => SunSpin,
                Look.Moon => MoonSpin,
                _ => 0
            });
            // flat things are painted in the order they are made: what lies in a plane would only fight for the depth (what stands up out of it
            // hides what is behind it)
            bool stands = body.Look == Look.Village;
            if (flat && !stands) m.SetFloat("_ZWrite", 0);
            // a light runs outward through the galaxy and the cloud, and down the threads of the web
            m.SetVector("_Run", flat && !stands && body.Look is not (Look.Planets or Look.FirstDisc) ? new Vector4(0.09f, 0.8f, 0, 0.55f) : new Vector4(0, 0, 0, 0));
            if (flat) m.SetFloat("_Self", 0.7f);
            if (body.Look is Look.Sun or Look.FirstSun)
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
        static int Queue(Look look, bool front) => look == Look.You ? GraphMaterials.QueueHumans + 60 : GraphMaterials.QueueMatter + 4 + (look switch
        {
            Look.FirstCloud => -1,
            Look.Sky or Look.Web or Look.Galaxy or Look.Nebula or Look.Planets or Look.Rocky or Look.Village or Look.FirstDisc => 0,
            Look.Sun or Look.FirstSun => 1,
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
            // a flight to another view: the old icons go out where they stand, the new ones grow as the camera arrives
            CameraRig flight = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            travels = lastView != null && view != lastView && preset.Id != "lens" && cam != null && !Xr.XrSession.Active && flight != null && flight.Flying;
            if (travels)
            {
                fromDistance = flight.Pose.Distance;
                foreach (Body body in bodies)
                {
                    body.WasThere = body.Renderer != null ? body.Alpha : 0;
                    if (body.WasThere <= 0) continue;
                    body.From = cam.WorldToScreenPoint(body.Place.position);
                    body.WasPx = body.Drawn * flight.PixelsPerUnit(body.Place.position);
                }
            }

            lastView = view;
            SpaceChain.Place[] chain = Chain(preset, view, wide, high);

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

                    SpaceChain.Place place = OnLine(body.Look) ? new SpaceChain.Place { Screen = Vector3.forward } : chain != null ? chain[(int)body.Look] : default;
                    if (place.Screen.z <= 0) break;
                    body.Now = spot;
                    body.To = place;
                    Vector3 at = OnLine(body.Look) ? GraphWarp.ToWorld(body.Was, GraphStyle.MatterY, 0, warp)
                        : GraphWarp.OnPath(SpaceLaw.Ahead.Along(place.Size, place.S), SpaceLaw.Ahead.Outward(place.S), GraphStyle.MatterY + place.High, warp);
                    float depth = pose.Distance + Vector3.Dot(at - pose.Target, ahead);
                    body.ToRadius = spot.Px * Standing.Narrow * depth * 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
                    body.Seen = SpaceChain.Project(at, pose, wide, high);
                    body.SeenEnd = SpaceChain.Project(GraphWarp.ToWorld(body.Was, GraphStyle.MatterY, 0, warp), pose, wide, high);
                    body.SeenPx = spot.Px * Standing.Narrow * high / 1080f;
                    if (body.Look is Look.Earth or Look.YoungEarth) earth = body;
                    if (tour && body.Thing != null) body.Thing.Fixed = at; // what the tour speaks of is seen there, not on our line where it was born
                    break;
                }
            }

            // the largest first, as they are made
            int stand = 0;
            foreach (Body body in bodies)
                if (body.Now.HasValue && body.Look != Look.Moon && !OnLine(body.Look)) stand++;
            int turn = 0;
            foreach (Body body in bodies)
            {
                if (!body.Now.HasValue) continue;
                body.Turnup = stand > 1 ? Mathf.Min(turn, stand - 1) / (float)(stand - 1) : 0;
                if (body.Look != Look.Moon && !OnLine(body.Look)) turn++;
            }

            if (moon?.Now != null && earth != null) moon.ToRadius = earth.ToRadius * moon.Now.Value.Px / earth.Now.Value.Px;
            earth ??= before; // a view without an Earth: the old one carries the Moon while both go out
            Sides(wide, high, SpaceChain.Line(SpaceLaw.Ahead, warp, pose, wide, high));
        }

        /// <summary>Where the icons of a view float: found once for each view and screen.</summary>
        SpaceChain.Place[] Chain(ViewPreset preset, string view, int wide, int high)
        {
            if (chains.TryGetValue((view, wide, high), out SpaceChain.Place[] found)) return found;
            ViewPreset own = preset;
            if (preset.Id != view)
                foreach (ViewPreset p in ViewPresets.All)
                    if (p.Id == view) own = p;
            if (own.Id != view) return null;

            WarpState warp = own.Warp();
            float scale = Standing.Narrow * high / 1080f;
            List<SpaceChain.Body> all = new List<SpaceChain.Body>();
            List<Look> looks = new List<Look>();
            foreach (Body body in bodies)
                foreach (Spot spot in Spots)
                {
                    if (spot.View != view || spot.Look != body.Look || !body.Leads) continue;
                    // the Moon rides round its Earth and wants the room too
                    float room = body.Look is Look.Earth or Look.YoungEarth ? 1.45f : Edge(body.Look);
                    all.Add(new SpaceChain.Body { Size = body.Size, Radius = spot.Px * scale * room, ToU = body.Was });
                    looks.Add(body.Look);
                }

            found = new SpaceChain.Place[Enum.GetValues(typeof(Look)).Length];
            SpaceChain.Place[] places = new SpaceChain.Place[all.Count];
            (Rect keep, Rect[] clear, Rect[] words) = Room(view, high > wide);
            SpaceChain.Solve(all, SpaceLaw.For(view, warp, high > wide), warp, own.Pose(), wide, high, keep, clear, words, places);
            for (int i = 0; i < places.Length; i++) found[(int)looks[i]] = places[i];
            chains[(view, wide, high)] = found;
            return found;
        }

        /// <summary>The breadth of a letter of a name, about (px at 1080p).</summary>
        const float LetterPx = 8.5f;

        /// <summary>Each name goes where no line runs and nothing else stands, and on the screen.</summary>
        void Sides(int wide, int high, List<Vector2> line)
        {
            Vector2[] ways = { Vector2.down, Vector2.right, Vector2.left, Vector2.up };
            foreach (Body body in bodies)
            {
                if (!body.Now.HasValue || !body.Leads) continue;
                float best = float.MaxValue;
                for (int side = 0; side < ways.Length; side++)
                {
                    // the middle of its two lines, and half their breadth
                    float half = 0.5f * (body.Shell?.Name.Length ?? 0) * LetterPx * LabelSystem.UiScale, lines = 0.018f * high;
                    Vector2 way = ways[side], at = (Vector2)body.Seen + way * (body.SeenPx + (side is 1 or 2 ? half + 0.012f * high : 0.03f * high));
                    float cost = side == 0 ? 0 : side == 3 ? 0.25f : 0.35f;
                    foreach (Body other in bodies)
                    {
                        if (!other.Now.HasValue || !other.Leads) continue;
                        for (int i = -2; i <= 2; i++)
                        {
                            float off = SpaceChain.FromSegment(at + new Vector2(0.5f * i * half, 0), other.Seen, other.SeenEnd);
                            if (off < lines) cost += 1.2f * (1.5f - off / lines);
                        }

                        if (other == body) continue;
                        // (another icon, and its own name under it)
                        float room = other.SeenPx + 0.008f * high, dx = Mathf.Max(Mathf.Abs(other.Seen.x - at.x) - half, 0), dy = Mathf.Max(Mathf.Abs(other.Seen.y - at.y) - lines, 0),
                            apart = Mathf.Sqrt(dx * dx + dy * dy);
                        if (apart < room) cost += 3 + 3 * (1 - apart / room);
                    }

                    foreach (Vector2 p in line)
                    {
                        if (Mathf.Abs(p.x - at.x) > half || Mathf.Abs(p.y - at.y) > 0.035f * high) continue;
                        cost += 1.5f;
                        break;
                    }

                    if (at.x < half || at.x > wide - half || at.y < 0.14f * high || at.y > 0.92f * high) cost += 4;
                    if (cost >= best) continue;
                    best = cost;
                    body.Side = side;
                }
            }
        }

        /// <summary>While the graph grows (Genesis) an icon comes to be when its time has come and its blade is there, and rides out on that to its place; what lies on
        /// our line lights up there.</summary>
        static void Ride(Body body, float front, float width)
        {
            float was = GraphWarp.BasePath.Sigma(body.Was, (float)DeepTime.YearsAgo(body.Was)), since = front + Kindles * width - was;
            body.Alpha = 0;
            if (body.Leads)
            {
                body.Over = body.To.Size;
                float starts = Mathf.Max(was, (float)SpaceLaw.Now.Comes(body.Over, 0));
                since = front + Kindles * width - starts;
                body.S = Mathf.Clamp((front - RidesBehind - starts) / SpaceSight.Late, 0, body.To.S);
                body.High = body.To.High * body.S / body.To.S;
            }

            if (since <= 0) return;
            body.Radius = body.ToRadius * Mathf.Lerp(Seed * Mathf.SmoothStep(0, 1, since / SeedBy), 1, body.Leads ? body.S / body.To.S : since / SeedBy);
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

            // how much of a flight's time is up; while it is under way the icons go out and come up by that
            float share = travels ? rig.FlightShare : 1;
            if (share >= 1 || grows) travels = false;
            bool leaving = travels && share < GoneBy;
            Camera cam = rig.Cam;
            float tan = 2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(cam.pixelHeight, 1);
            leads.Begin();
            foreach (Body body in bodies)
            {
                bool here = body.Now.HasValue && (body.Look != Look.Moon || earth != null), lights = here && body.Alpha <= 0;
                float alpha, grown = 1;
                if (grows && here)
                {
                    if (body.Look != Look.Moon) Ride(body, front.x, front.y);
                    else body.Alpha = earth.Alpha > 0 && front.x > GraphWarp.BasePath.Sigma(DeepTime.Arc(MoonYa), (float)MoonYa) ? Mathf.MoveTowards(body.Alpha, 1, dt * FadeSpeed) : 0;
                    moved = true;
                    alpha = body.Alpha;
                }
                else if (leaving)
                {
                    alpha = body.WasThere * (1 - Mathf.SmoothStep(0, 1, share / GoneBy));
                    moved = true;
                }
                else if (travels)
                {
                    float from = ComesFrom + ComesOver * body.Turnup;
                    grown = here ? Mathf.SmoothStep(0, 1, (share - from) / Grows) : 0;
                    alpha = Mathf.Clamp01(3 * grown);
                    if (here) Settle(body, body.ToRadius * grown);

                    moved = true;
                }
                else
                {
                    if (lights)
                    {
                        // it lights up where it belongs instead of sliding in from the last view
                        Settle(body, body.ToRadius);
                    }

                    alpha = Mathf.MoveTowards(body.Alpha, here ? 1 : 0, dt * FadeSpeed);
                }

                moved |= alpha != body.Alpha;
                body.Alpha = alpha;
                bool shown = alpha > 0.002f;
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
                    body.Material.SetVector(AtId, new Vector4(body.Was, GraphStyle.MatterY, 0, -1));
                    GraphMaterials.SetAlpha(body.Material, alpha);
                    ShowHead(body, cam, alpha);
                    continue;
                }

                if (here && !grows && !travels && body.Look != Look.Moon)
                {
                    float r = Mathf.Abs(body.ToRadius - body.Radius) < 1e-5f * body.ToRadius ? body.ToRadius : Mathf.Lerp(body.Radius, body.ToRadius, k);
                    moved |= r != body.Radius || body.Over != body.To.Size;
                    body.Radius = r;
                    body.Over = Math.Abs(body.To.Size - body.Over) < 1e-4 ? body.To.Size : body.Over + (body.To.Size - body.Over) * k;
                    body.S = Mathf.Lerp(body.S, body.To.S, k);
                    body.High = Mathf.Lerp(body.High, body.To.High, k);
                }

                if (body.Look == Look.Moon) continue;
                body.End = GraphWarp.ToWorld(body.Was, GraphStyle.MatterY, 0);
                Vector3 at = body.Leads ? SpaceChain.At(SpaceLaw.Now, body.Over, body.S, body.High) : body.End;
                body.Lit = Mathf.MoveTowards(body.Lit, body.Leads && SpacePointer.Over == body.Shell ? 1 : 0, dt * PointSpeed);
                body.Drawn = body.Radius * (1 + Pointed * body.Lit);
                if (here) body.Turn = Quaternion.Slerp(body.Turn, Standing.Facing(at - eye, head, body.Now.Value.Above, body.Now.Value.Roll), lights || travels ? 1 : k);
                Set(body, at, rig.Cam);
                if (body.Leads)
                {
                    float edge = body.Drawn * Edge(body.Look), there = alpha * (grows ? Mathf.Clamp01(3 * body.S / body.To.S - 2) : 1);
                    if (Flat(body.Look)) leads.Add(at + Vector3.ProjectOnPlane(body.End - at, body.Turn * Vector3.up).normalized * edge, 0, body.End, there, body.Lit);
                    else leads.Add(at, edge, body.End, there, body.Lit);
                }

                if (body.Fine != null)
                {
                    Mesh cut = body.Drawn * rig.PixelsPerUnit(at) / LabelSystem.UiScale > FinePx ? body.Fine : body.Coarse;
                    if (body.Cut.sharedMesh != cut) body.Cut.sharedMesh = cut;
                }

                // while the graph grows it glows from its own birth on, and cools as it rides out
                // a body a view shows belongs to no moment of the graph: it does not go out where the view's time does
                body.Material.SetVector(AtId, new Vector4(body.Was, GraphStyle.MatterY, 0, here && !grows ? -1 : 0));
                GraphMaterials.SetAlpha(body.Material, alpha);
                ShowHead(body, cam, alpha);
            }

            leads.Show();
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
                    moon.Radius = earth.Radius * (moon.ToRadius / Mathf.Max(earth.ToRadius, 1e-6f));
                    moon.Drawn = earth.Drawn * (moon.ToRadius / Mathf.Max(earth.ToRadius, 1e-6f));
                    if (moon.Now.HasValue) moon.Turn = Standing.Facing(earth.Place.position - eye, head, moon.Now.Value.Above, 0);
                    Vector3 off = moon.Turn * new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * (MoonWay * earth.Drawn);
                    Set(moon, earth.Place.position + off, rig.Cam);
                    moon.Material.SetVector(AtId, new Vector4(DeepTime.Arc(MoonYa), GraphStyle.MatterY, 0, moon.Now.HasValue && !grows ? -1 : 0));
                    moon.Material.SetVector(LightId, new Vector4(light.x, light.y, light.z, 0.72f));
                    moon.Material.renderQueue = Queue(Look.Moon, Mathf.Sin(turn) < 0);
                    moonHid = MoonWay * Mathf.Abs(Mathf.Cos(turn)) < (Mathf.Sin(turn) > 0 ? HidBehind : HidBefore);
                    GraphMaterials.SetAlpha(moon.Material, moon.Alpha);
                }
            }

            FastFlight.Tick(ctx, rig);
            Names(ctx, rig, moved);
            names.Tick(ctx, rig);
        }

        /// <summary>Sets a body in its place of the view.</summary>
        static void Settle(Body body, float radius)
        {
            body.Over = body.To.Size;
            body.S = body.To.S;
            body.High = body.To.High;
            body.Radius = radius;
        }

        /// <summary>A head is so many radii of its body high; it looks out of the picture and a little to where it came from, so
        /// that one sees a face and not a skull.</summary>
        const float HeadHigh = 2.15f, HeadTurn = 38;

        void ShowHead(Body body, Camera cam, float alpha)
        {
            Head head = body.Head;
            if (head?.Shape == null) return;
            HeadShape shape = head.Shape;
            Transform eye = cam.transform;
            Vector3 at = body.Frame.position, toward = (eye.position - at).normalized;
            // our own line, where people begin, is what it looks to
            float side = Vector3.Dot(body.End - at, eye.right) >= 0 ? 1 : -1;
            Quaternion facing = Quaternion.LookRotation(Vector3.RotateTowards(toward, side * eye.right, HeadTurn * Mathf.Deg2Rad, 0), eye.up);
            float size = HeadHigh * body.Drawn / Mathf.Max(shape.Top - shape.Foot, 1e-3f);
            Vector3 middle = new Vector3(0, 0.5f * (shape.Top + shape.Foot), 0.5f * (shape.Front + shape.Back));
            head.Root.SetPositionAndRotation(at - facing * middle * size, facing);
            head.Root.localScale = Vector3.one * size;
            head.Alpha = alpha;
            head.Bright = 1.15f;
            head.Tick();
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
                Vector3 data = Vector3.LerpUnclamped(rig.Cam.transform.position, (body == moon ? earth : body).Place.position, Forward);
                moved |= (data - body.Name.Data).sqrMagnitude > 1e-8f;
                body.Name.Data = data;

                // a flat body is as high as it is seen from above
                float s = Vector3.Dot(body.Turn * Vector3.right, head), t = Vector3.Dot(body.Turn * Vector3.forward, head);
                float high = Flat(body.Look) ? r * Edge(body.Look) * Mathf.Sqrt(s * s + t * t) : r * Edge(body.Look);
                float half = r * Edge(body.Look);
                if (body.Head != null) high = (half = 0.5f * HeadHigh * r) + 14;
                // two lines of a name: the lower hangs under the point the label stands at
                int side = body == moon ? 0 : body.Side;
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
