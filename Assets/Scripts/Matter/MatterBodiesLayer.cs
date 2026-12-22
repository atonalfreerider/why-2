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

        enum Look
        {
            Web,
            Galaxy,
            Nebula,
            Planets,
            Sun,
            Earth,
            YoungEarth,

            /// <summary>Just formed, still on our own line: where Theia strikes it.</summary>
            FirstEarth,
            Moon
        }

        /// <summary>A body in a view: the years ago it stands at on its strand, its radius in pixels at 1080p from the view's own
        /// camera, how far that camera looks down on its plane (degrees; 90 from straight above its pole) and how it leans to the
        /// side, and where its name goes, clear of the strands (0 under it, 1 right, 2 left, 3 over, 4 under it to the left, 5
        /// further under it). A narrow screen shows other stretches of a strand: there it stands at another time of it (0: the
        /// same, below 0: it has no room), its name maybe on another side of it.</summary>
        readonly struct Spot
        {
            public readonly string View;
            public readonly Look Look;
            public readonly double Ya, NarrowYa;
            public readonly float Px, Above, Roll;
            readonly int name, narrowName;

            /// <summary>Where its name goes on this screen.</summary>
            public int Name => ScreenLayout.IsPortrait ? narrowName : name;

            /// <summary>The time it stands at on this screen.</summary>
            public double At => ScreenLayout.IsPortrait ? NarrowYa : Ya;

            public Spot(string view, Look look, double ya, float px, float above, float roll = 0, int name = 0, double narrow = 0, int narrowName = -1)
            {
                View = view;
                Look = look;
                Ya = ya;
                NarrowYa = narrow != 0 ? narrow : ya;
                Px = px;
                Above = above;
                Roll = roll;
                this.name = name;
                this.narrowName = narrowName < 0 ? name : narrowName;
            }
        }

        // clockwise in the order they came to be, large to small: what falls together ends smaller, denser and nearer to us
        static readonly Spot[] Spots =
        {
            new Spot("overview", Look.Web, 4.35e9, 58, 40, 16, narrow: 11.3e9),
            new Spot("overview", Look.Galaxy, 6.95e9, 54, 32, 20, 3, narrow: 8.2e9, narrowName: 0),
            new Spot("overview", Look.Sun, 1.35e9, 36, 20, 0, 3),
            new Spot("overview", Look.Earth, 0.35e9, 25, 22, 16, 3),
            new Spot("overview", Look.Moon, 0, 6.5f, 14),

            new Spot("cosmos", Look.Web, 9.15e9, 100, 40, -6),
            new Spot("cosmos", Look.Galaxy, 6.6e9, 104, 32, 12, narrow: 6.95e9),
            new Spot("cosmos", Look.Nebula, 4.6e9, 66, 32, -6, 3, narrow: 5.3e9, narrowName: 0),
            new Spot("cosmos", Look.Sun, 4.36e9, 44, 20, 0, 3, narrow: -1),
            new Spot("cosmos", Look.YoungEarth, 3.84e9, 24, 22, 16, 3, narrow: -1),

            new Spot("stars", Look.Galaxy, 4.685e9, 122, 28, 20, 3, narrow: -1),
            new Spot("stars", Look.Nebula, 4.585e9, 176, 32, -6, 3, narrowName: 3),
            new Spot("stars", Look.Planets, 4.46e9, 262, 33),
            new Spot("stars", Look.Sun, 4.46e9, 54, 20, 0, 5, narrowName: 1),
            new Spot("stars", Look.YoungEarth, 4.40e9, 32, 22, 16, narrow: 4.42e9),
            new Spot("stars", Look.Moon, 0, 8.5f, 14),

            new Spot("earth", Look.Sun, 3.90e9, 138, 20, narrow: 3.99e9),
            new Spot("earth", Look.FirstEarth, 4.508e9, 20, 22, 16),
            new Spot("earth", Look.YoungEarth, 3.99e9, 122, 22, 16),
            new Spot("earth", Look.Moon, 0, 34, 12),
        };

        /// <summary>Where the Earth of this view stands, and its radius (world units): what falls on it ends there. False where none stands.</summary>
        public static bool EarthStands(out Vector3 at, out float radius)
        {
            Body body = current != null ? current.earth : null;
            bool stands = body != null && body.Now.HasValue && body.Alpha > 0;
            at = stands ? body.Place.position : default;
            radius = stands ? body.Radius : 0;
            return stands;
        }

        /// <summary>The body a look falls on first, if any: how large it is (log10 of its diameter in metres), and where to come to it: its place and its radius
        /// (world units), the Earth's for the Moon, which does not wait.</summary>
        public static bool Under(Ray look, out double size, out Vector3 at, out float radius)
        {
            size = 0;
            at = default;
            radius = 0;
            if (current == null) return false;
            float nearest = float.MaxValue;
            foreach (Body body in current.bodies)
            {
                if (body.Look == Look.Planets || !body.Now.HasValue || body.Alpha < 0.5f) continue;
                Vector3 middle = body.Place.position;
                bool flat = body.Look is Look.Web or Look.Galaxy or Look.Nebula;
                Vector3 across = flat ? body.Turn * Vector3.up : look.direction;
                float lean = Vector3.Dot(look.direction, across);
                if (Mathf.Abs(lean) < 1e-3f) continue;
                float far = Vector3.Dot(middle - look.origin, across) / lean;
                if (far <= 0 || far >= nearest || (look.GetPoint(far) - middle).sqrMagnitude > body.Radius * body.Radius) continue;
                nearest = far;
                size = body.Look == Look.Moon ? SpaceShells.Moon.Size : body.Band.Size;
                Body seat = body.Look == Look.Moon && current.earth != null ? current.earth : body;
                at = seat.Place.position;
                radius = seat.Radius;
            }

            return nearest < float.MaxValue;
        }

        static MatterBodiesLayer current;

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        /// <summary>The views in which a body stands for an item of the red layer: the item's own name stays away there.</summary>
        public static string[] StandsIn(string item)
        {
            List<string> views = new List<string>();
            foreach (Spot spot in Spots)
            {
                string stands = spot.Look == Look.Moon ? "moon" : spot.Look == Look.Planets ? "other_planets" : ItemOf(spot.Look);
                if (stands == item && !views.Contains(spot.View)) views.Add(spot.View);
            }

            return views.ToArray();
        }

        /// <summary>The item each body is, or is part of: it stands on the shell of that size.</summary>
        static string ItemOf(Look look) => look switch
        {
            Look.Web => "laniakea",
            Look.Galaxy => "milky_way",
            Look.Nebula => "solar_nebula",
            Look.Planets or Look.Sun => "sun",
            _ => "earth"
        };

        static string NameOf(Look look) => look switch
        {
            Look.Web => "Our supercluster",
            Look.Galaxy => "Milky Way",
            Look.Nebula => "Cloud of gas and dust",
            Look.Planets or Look.FirstEarth => "",
            Look.Sun => "The Sun",
            Look.Moon => "The Moon",
            _ => "Earth"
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

        /// <summary>The share of a strand's light that runs on past its body, and the arc over which it lets go.</summary>
        const float RunsOn = 0.30f, LetGoArc = 0.012f;

        /// <summary>A body stands this many of its radii before the shells behind it.</summary>
        const float Lift = 1.1f;

        const float Ease = 2.6f, FadeSpeed = 1.5f;

        /// <summary>While the graph grows: a body kindles in the soft light ahead of the growing edge (at this share of its width) and rides out so far behind the
        /// edge of its shell (units of the path), swelling with the shell's distance from our line; just born it has this share of its size, once the edge
        /// has gone so far on.</summary>
        const float Kindles = 0.7f, RidesBehind = 0.15f, Seed = 0.34f, SeedBy = 0.9f;

        sealed class Body
        {
            public Look Look;
            public MatterBand Band;
            public FacetMesh Facets, Finer;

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

            public float U = -1, Rho, Radius, Alpha;
            public Quaternion Turn = Quaternion.identity;
        }

        static readonly int SpinId = Shader.PropertyToID("_Spin"), LightId = Shader.PropertyToID("_Light"),
            AtId = Shader.PropertyToID("_At"), FrontId = Shader.PropertyToID("_WhyReveal"), LiftId = Shader.PropertyToID("_Lift");

        readonly List<Body> bodies = new List<Body>();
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
            foreach (Look look in (Look[])Enum.GetValues(typeof(Look)))
            {
                MatterBand band = layout.Find(ItemOf(look));
                if (band == null) continue;
                Body body = new Body { Look = look, Band = band, Facets = new FacetMesh() };
                float id = look == Look.Moon ? (layout.Find("moon") ?? band).Id : look == Look.Planets ? (layout.Find("other_planets") ?? band).Id : band.Id;
                switch (look)
                {
                    case Look.Web: MatterBodies.Web(body.Facets, id, 24); break;
                    case Look.Galaxy: MatterBodies.Galaxy(body.Facets, id, 7); break;
                    case Look.Nebula: MatterBodies.Nebula(body.Facets, id, 5); break;
                    case Look.Planets: MatterBodies.Planets(body.Facets, id, 12); break;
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
                    default: MatterBodies.World(body.Facets, id, WorldFace.Moon, 4, 2); break;
                }

                string name = NameOf(look);
                foreach (Spot spot in Spots)
                {
                    if (spot.Look != look || name.Length == 0 || spot.Px < NamelessPx) continue;
                    LabelSpec label = new LabelSpec
                    {
                        Text = SpaceNames.Titled(spot.View, look == Look.Moon ? "moon" : band.Item.Id, name, SpaceLod.Length(band.Size)), Data = new Vector3(DeepTime.Arc(spot.Ya), GraphStyle.MatterY, 0), Priority = 60, SizePx = NamePx, Color = ViewNames.Bright,
                        AnchorKey = KeyOf(body), Ids = IdRange.Single((int)id), Hidden = true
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
        static string ThingOf(Body body) => "matter:" + (body.Look == Look.Moon ? "moon" : body.Band.Item.Id);

        public override void Upload(GraphContext ctx)
        {
            foreach (Body body in bodies)
            {
                if (body.Names.Count > 0 && Anchors.TryGet(ThingOf(body), out Anchor thing))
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
            }

            names.ShadeWith(AddMesh, "NamesOfBodies", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);
            MoteMaterials.SetTips(tips, 0);
            current = this;
        }

        /// <summary>How each body takes the light and moves.</summary>
        static void Dress(Body body)
        {
            Material m = body.Material;
            bool flat = body.Look is Look.Web or Look.Galaxy or Look.Nebula or Look.Planets;
            m.SetFloat(LiftId, Lift);
            // a ball of many small facets shows their edges hardly at all, or it becomes a net
            if (!flat) m.SetVector("_Edge", new Vector4(1.15f, 0.022f, 0.55f, 0.07f));
            m.SetFloat(SpinId, body.Look switch
            {
                Look.Earth or Look.YoungEarth or Look.FirstEarth => EarthSpin,
                Look.Sun => SunSpin,
                Look.Moon => MoonSpin,
                _ => 0
            });
            // flat things are painted in the order they are made: what lies in a plane would only fight for the depth
            if (flat) m.SetFloat("_ZWrite", 0);
            // a light runs outward through the galaxy and the cloud, and down the threads of the web
            m.SetVector("_Run", flat ? new Vector4(0.09f, 0.8f, 0, body.Look == Look.Planets ? 0 : 0.55f) : new Vector4(0, 0, 0, 0));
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
            body.Place.localScale = Vector3.one * body.Radius;
        }

        /// <summary>Far to near; the Moon passes behind the Earth and before it.</summary>
        static int Queue(Look look, bool front) => GraphMaterials.QueueMatter + 3 + (look switch
        {
            Look.Web or Look.Galaxy or Look.Nebula or Look.Planets => 0,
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
            earth = null;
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
                    if (spot.At < 0) break;
                    body.Now = spot;
                    if (body.Look == Look.Moon) break;
                    body.ToU = DeepTime.Arc(spot.At);
                    Vector3 at = GraphWarp.ToWorld(body.ToU, GraphStyle.MatterY, SpaceLaw.Ahead.Rho(body.ToU, body.Band.Size), warp);
                    float depth = pose.Distance + Vector3.Dot(at - pose.Target, ahead);
                    body.ToRadius = spot.Px * Standing.Narrow * depth * 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
                    if (body.Look is Look.Earth or Look.YoungEarth) earth = body;
                    if (tour && body.Thing != null) body.Thing.Fixed = at; // what the tour speaks of is seen there, not on our line where it was born
                    break;
                }
            }

            if (moon?.Now != null && earth != null) moon.ToRadius = earth.ToRadius * moon.Now.Value.Px / earth.Now.Value.Px;
        }

        /// <summary>How far the growing edge of a body's shell has to come along the path for the shell to end at an arc.</summary>
        static float Comes(float u, double size) => GraphWarp.BasePath.Sigma(u, (float)DeepTime.YearsAgo(u)) + SpaceSight.Late * SpaceLaw.Now.Rho(u, size);

        /// <summary>While the graph grows (Genesis) a body comes to be as the edge passes its time, there where its shell is by then, and rides out on it to its place.</summary>
        static void Ride(Body body, float front, float width)
        {
            double size = body.Band.Size;
            float from = DeepTime.Arc(body.Band.Item.StartYa), to = body.ToU, born = SpaceLaw.Now.Rho(from, size);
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
            foreach (Body body in bodies)
            {
                bool here = body.Now.HasValue && (body.Look != Look.Moon || earth != null), lights = here && body.Alpha <= 0;
                if (grows && here)
                {
                    if (body.Look != Look.Moon) Ride(body, front.x, front.y);
                    else body.Alpha = earth.Alpha > 0 && front.x - RidesBehind > Comes(DeepTime.Arc(MoonYa), earth.Band.Size) ? Mathf.MoveTowards(body.Alpha, 1, dt * FadeSpeed) : 0;
                    moved = true;
                }
                else if (lights)
                {
                    // it lights up where it belongs instead of sliding in from the last view
                    body.U = body.ToU;
                    body.Radius = body.ToRadius;
                }

                float alpha = grows && here ? body.Alpha : Mathf.MoveTowards(body.Alpha, here ? 1 : 0, dt * FadeSpeed);
                moved |= alpha != body.Alpha;
                body.Alpha = alpha;
                bool shown = alpha > 0;
                if (body.Renderer.enabled != shown) body.Renderer.enabled = shown;
                if (body.Name != null && body.Name.Hidden == (here && alpha > 0.5f && names.There && !(moonHid && body == moon) && !Said(body) && !(body != moon && SpaceNames.AtTip(body.Band.Item.Id))))
                {
                    body.Name.Hidden = !body.Name.Hidden;
                    moved = true;
                }

                if (!shown) continue;
                if (here && !grows && body.Look != Look.Moon)
                {
                    float u = Mathf.Abs(body.ToU - body.U) < 1e-6f ? body.ToU : Mathf.Lerp(body.U, body.ToU, k);
                    float r = Mathf.Abs(body.ToRadius - body.Radius) < 1e-5f * body.ToRadius ? body.ToRadius : Mathf.Lerp(body.Radius, body.ToRadius, k);
                    moved |= u != body.U || r != body.Radius;
                    body.U = u;
                    body.Radius = r;
                }

                if (body.Look == Look.Moon) continue;
                body.Rho = SpaceLaw.Now.Rho(body.U, body.Band.Size);
                Vector3 at = GraphWarp.ToWorld(body.U, GraphStyle.MatterY, body.Rho);
                if (here) body.Turn = Quaternion.Slerp(body.Turn, Standing.Facing(at - eye, head, body.Now.Value.Above, body.Now.Value.Roll), lights ? 1 : k);
                Set(body, at, rig.Cam);
                if (body.Fine != null)
                {
                    Mesh cut = body.Radius * rig.PixelsPerUnit(at) / LabelSystem.UiScale > FinePx ? body.Fine : body.Coarse;
                    if (body.Cut.sharedMesh != cut) body.Cut.sharedMesh = cut;
                }

                // while the graph grows it glows from its own birth on, and cools as it rides out
                body.Material.SetVector(AtId, new Vector4(grows ? DeepTime.Arc(body.Band.Item.StartYa) : body.U, GraphStyle.MatterY, grows ? 0 : body.Rho, 0));
                GraphMaterials.SetAlpha(body.Material, alpha);
                // the strand of the cloud leads on, to the Sun and the Earth, and that of the first Earth to the grown one
                if (body.Look is not (Look.Planets or Look.Nebula or Look.FirstEarth) && count < tips.Length)
                    tips[count++] = new Vector4(body.Band.Id, body.U, LetGoArc, Mathf.Lerp(1, RunsOn, alpha));
            }

            if (earth != null && earth.Alpha > 0)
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
                    if (moon.Now.HasValue) moon.Turn = Standing.Facing(earth.Place.position - eye, head, moon.Now.Value.Above, 0);
                    Vector3 off = moon.Turn * new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * (MoonWay * earth.Radius);
                    Set(moon, earth.Place.position + off, rig.Cam);
                    moon.Material.SetVector(AtId, new Vector4(grows ? DeepTime.Arc(MoonYa) : moon.U, GraphStyle.MatterY, grows ? 0 : moon.Rho, 0));
                    moon.Material.SetVector(LightId, new Vector4(light.x, light.y, light.z, 0.72f));
                    moon.Material.renderQueue = Queue(Look.Moon, Mathf.Sin(turn) < 0);
                    moonHid = MoonWay * Mathf.Abs(Mathf.Cos(turn)) < (Mathf.Sin(turn) > 0 ? HidBehind : HidBefore);
                    GraphMaterials.SetAlpha(moon.Material, moon.Alpha);
                }
            }

            MoteMaterials.SetTips(tips, count);
            Names(ctx, rig, moved);
            names.Tick(ctx, rig);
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
                float r = body.Radius * rig.PixelsPerUnit(body.Place.position) / LabelSystem.UiScale;
                Vector3 data = new Vector3(body.U, GraphStyle.MatterY, body.Rho);
                moved |= data != body.Name.Data;
                body.Name.Data = data;

                // a flat body is as high as it is seen from above
                float s = Vector3.Dot(body.Turn * Vector3.right, head), t = Vector3.Dot(body.Turn * Vector3.forward, head);
                float high = body.Look is Look.Web or Look.Galaxy or Look.Nebula ? r * (body.Look == Look.Web ? 1.12f : 1.04f) * Mathf.Sqrt(s * s + t * t) : r * 1.04f;
                int side = body.Now.Value.Name;
                moved |= Standing.Beside(body.Name, side == 4 ? 2 : side, way + side switch
                {
                    1 => new Vector2(r * 1.06f + 12, 0),
                    2 => new Vector2(-r * 1.06f - 12, 0),
                    3 => new Vector2(0, high + 17),
                    4 => new Vector2(0.15f * r, -high - 36),
                    5 => new Vector2(0, -high - 36),
                    _ => new Vector2(0, -high - 17)
                }, body == moon ? 0 : 1.5f);
            }

            if (moved) names.Moved(ctx);
        }
    }
}
