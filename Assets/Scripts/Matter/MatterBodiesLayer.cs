using System;
using System.Collections.Generic;
using System.Diagnostics;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// What the strands of matter lead to: the great clusters, the Milky Way, the cloud that fell in, the Sun, the Earth with its
    /// Moon, each standing on its own strand, at its true distance from us on the red layer's scale, a while after it formed.
    /// Which moment of a body's strand it stands at, and how large, is the view's choice (<see cref="Spots"/>): sizes are for
    /// the eye, places are measured. The strand is bright up to its body and runs on faintly to the present behind it.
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
            Moon
        }

        /// <summary>A body in a view: the years ago it stands at on its strand, its radius in pixels at 1080p from the view's own
        /// camera, how far that camera looks down on its plane (degrees; 90 from straight above its pole) and how it leans to the
        /// side, and where its name goes, clear of the strands (0 under it, 1 right, 2 left, 3 over, 4 under it to the left, 5
        /// further under it). In the tour the card and the pictures take the sides of the frame, and a narrow screen shows other
        /// stretches of a strand: there it stands at another time of it (0: the same, below 0: it has no room).</summary>
        readonly struct Spot
        {
            public readonly string View;
            public readonly Look Look;
            public readonly double Ya, TourYa, NarrowYa;
            public readonly float Px, Above, Roll;
            public readonly int Name;

            /// <summary>The time it stands at on this screen.</summary>
            public double At(bool tour) => ScreenLayout.IsPortrait ? NarrowYa : tour ? TourYa : Ya;

            public Spot(string view, Look look, double ya, float px, float above, float roll = 0, int name = 0, double tour = 0, double narrow = 0)
            {
                View = view;
                Look = look;
                Ya = ya;
                TourYa = tour > 0 ? tour : ya;
                NarrowYa = narrow != 0 ? narrow : ya;
                Px = px;
                Above = above;
                Roll = roll;
                Name = name;
            }
        }

        // clockwise in the order they came to be, large to small: what falls together ends smaller, denser and nearer to us
        static readonly Spot[] Spots =
        {
            new Spot("overview", Look.Web, 10.6e9, 92, 44, 16, 0, 12.1e9, 13.25e9),
            new Spot("overview", Look.Galaxy, 6.9e9, 104, 32, 27, 0, 3.0e9, -1),
            new Spot("overview", Look.Sun, 3.0e9, 36, 20, 0, 3, narrow: 2.4e9),
            new Spot("overview", Look.Earth, 1.35e9, 37, 22, 16, 1),
            new Spot("overview", Look.Moon, 0, 10, 14),

            new Spot("cosmos", Look.Web, 7.5e9, 112, 40, -6, narrow: 12.0e9),
            new Spot("cosmos", Look.Galaxy, 5.3e9, 124, 32, 12, narrow: 8.2e9),
            new Spot("cosmos", Look.Sun, 4.36e9, 52, 20, 0, 1),
            new Spot("cosmos", Look.YoungEarth, 4.02e9, 28, 22, 16, 1),

            new Spot("stars", Look.Galaxy, 4.685e9, 118, 28, 20, narrow: -1),
            new Spot("stars", Look.Nebula, 4.585e9, 172, 32, -6, 4, 4.598e9),
            new Spot("stars", Look.Planets, 4.487e9, 262, 33, 0, 0, 4.545e9),
            new Spot("stars", Look.Sun, 4.487e9, 54, 20, 0, 5, 4.545e9),
            new Spot("stars", Look.YoungEarth, 4.403e9, 42, 22, 16, narrow: 4.425e9),
            new Spot("stars", Look.Moon, 0, 12, 14),

            new Spot("earth", Look.Sun, 4.33e9, 56, 20, 0, 1, 4.44e9),
            new Spot("earth", Look.YoungEarth, 3.99e9, 170, 22, 16, 1, 4.30e9),
            new Spot("earth", Look.Moon, 0, 46, 12),
        };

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

        /// <summary>The strand each body stands on.</summary>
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
            Look.Planets or Look.Moon => "",
            Look.Sun => "The Sun",
            _ => "Earth"
        };

        const float NamePx = 16;

        /// <summary>The Moon's way round the Earth, in Earth radii (its true distance would be sixty), and a round of it.</summary>
        const float MoonWay = 1.95f, MoonSeconds = 34;

        /// <summary>Turns a second.</summary>
        const float EarthSpin = 1f / 40, SunSpin = 1f / 90, MoonSpin = 1f / 60;

        /// <summary>The share of a strand's light that runs on past its body, and the arc over which it lets go.</summary>
        const float RunsOn = 0.30f, LetGoArc = 0.012f;

        const float Ease = 2.6f, FadeSpeed = 1.5f;

        sealed class Body
        {
            public Look Look;
            public MatterBand Band;
            public MoteMeshBuilder Points;
            public Transform Place;
            public MeshRenderer Renderer;
            public Material Material;

            /// <summary>Its name in each view that has it (a label keeps the side it is written on), and the one of this view.</summary>
            public readonly Dictionary<string, LabelSpec> Names = new Dictionary<string, LabelSpec>();
            public LabelSpec Name;

            /// <summary>The view's spot (null: not in this view) and its radius in world units there.</summary>
            public Spot? Now;
            public float ToU, ToRadius;

            public float U = -1, Rho, Radius, Alpha;
            public Quaternion Turn = Quaternion.identity;
        }

        static readonly int SpinId = Shader.PropertyToID("_Spin"), WaveId = Shader.PropertyToID("_Wave"), LightId = Shader.PropertyToID("_Light"),
            AtId = Shader.PropertyToID("_At"), RawId = Shader.PropertyToID("_Raw");

        readonly List<Body> bodies = new List<Body>();
        readonly ViewNames names = new ViewNames();
        ViewWatch watch;
        readonly Vector4[] tips = new Vector4[12];
        MatterLayout layout;
        float[] inner, outer;
        Body earth, sun, moon;
        Vector3 eyeRight = Vector3.right;
        Quaternion look = Quaternion.identity;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            MatterFile file = MatterFile.Parse(ctx.Text(MatterLayer.DataPath), out _);
            if (file == null) return; // MatterLayer says why
            layout = MatterLayout.Build(file);
            if (layout.IsEmpty) return;
            inner = new float[layout.Bands.Count];
            outer = new float[layout.Bands.Count];

            int points = 0;
            foreach (Look look in (Look[])Enum.GetValues(typeof(Look)))
            {
                MatterBand band = Find(ItemOf(look));
                if (band == null) continue;
                Body body = new Body { Look = look, Band = band, Points = new MoteMeshBuilder(4096) };
                float id = look == Look.Moon ? (Find("moon") ?? band).Id : look == Look.Planets ? (Find("other_planets") ?? band).Id : band.Id;
                switch (look)
                {
                    case Look.Web: MatterBodies.Web(body.Points, id, 24); break;
                    case Look.Galaxy: MatterBodies.Galaxy(body.Points, id, 7); break;
                    case Look.Nebula: MatterBodies.Nebula(body.Points, id, 5); break;
                    case Look.Planets: MatterBodies.Planets(body.Points, id, 12); break;
                    case Look.Sun: MatterBodies.Sun(body.Points, id, 3); break;
                    case Look.Earth: MatterBodies.World(body.Points, id, WorldFace.Today, 1); break;
                    case Look.YoungEarth: MatterBodies.World(body.Points, id, WorldFace.Young, 2); break;
                    default: MatterBodies.World(body.Points, id, WorldFace.Moon, 4); break;
                }

                string name = NameOf(look);
                foreach (Spot spot in Spots)
                {
                    if (spot.Look != look || name.Length == 0) continue;
                    LabelSpec label = new LabelSpec
                    {
                        Text = name, Data = new Vector3(DeepTime.Arc(spot.Ya), GraphStyle.MatterY, 0), Priority = 60, SizePx = NamePx, Color = ViewNames.Bright,
                        AnchorKey = "matter:" + band.Item.Id, Ids = IdRange.Single((int)id), Hidden = true
                    };
                    names.Watch(ctx, label);
                    body.Names[spot.View] = label;
                }

                points += body.Points.Count;
                bodies.Add(body);
                if (look == Look.Sun) sun = body;
                if (look == Look.Moon) moon = body;
            }

            Debug.Log($"[Why] MatterBodiesLayer.Prepare {sw.ElapsedMilliseconds} ms: {bodies.Count} bodies, {points} points");
        }

        MatterBand Find(string item)
        {
            foreach (MatterBand band in layout.Bands)
            {
                if (band.Item.Id == item) return band;
            }

            return null;
        }

        public override void Upload(GraphContext ctx)
        {
            foreach (Body body in bodies)
            {
                body.Material = MoteMaterials.Motes(Queue(body.Look, true));
                if (body.Material == null) return;
                body.Material.SetFloat(RawId, 1);
                body.Material.SetFloat(SpinId, body.Look switch
                {
                    Look.Earth or Look.YoungEarth => EarthSpin,
                    Look.Sun => SunSpin,
                    Look.Moon => MoonSpin,
                    _ => 0
                });
                if (body.Look == Look.Galaxy) body.Material.SetVector(WaveId, MatterBodies.GalaxyWave);
                body.Renderer = AddMesh("Body" + body.Look, body.Points.ToMesh("Body" + body.Look, new Bounds(Vector3.zero, Vector3.one * 6)), body.Material);
                body.Place = body.Renderer.transform;
                body.Renderer.enabled = false;
                body.Points = null;
            }

            names.ShadeWith(AddMesh, "NamesOfBodies", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);
            MoteMaterials.SetTips(tips, 0);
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
            WarpState warp = preset.Warp();
            CameraPose pose = preset.Pose();
            look = Standing.Look(pose);
            Vector3 ahead = look * Vector3.forward;
            string view = ViewNames.Like(preset);
            bool tour = GraphRoot.Instance != null && GraphRoot.Instance.TourActive;
            eyeRight = Quaternion.Euler(0, pose.Yaw, 0) * Vector3.right;
            earth = null;
            foreach (Body body in bodies)
            {
                body.Now = null;
                if (body.Name != null) body.Name.Hidden = true;
                body.Names.TryGetValue(view, out body.Name);
                foreach (Spot spot in Spots)
                {
                    if (spot.View != view || spot.Look != body.Look) continue;
                    if (spot.At(tour) < 0) break;
                    body.Now = spot;
                    if (body.Look == Look.Moon) break;
                    body.ToU = DeepTime.Arc(spot.At(tour));
                    Vector3 at = GraphWarp.ToWorld(body.ToU, GraphStyle.MatterY, RhoAt(body.Band, body.ToU), warp);
                    float depth = pose.Distance + Vector3.Dot(at - pose.Target, ahead);
                    body.ToRadius = spot.Px * Standing.Narrow * depth * 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
                    if (body.Look is Look.Earth or Look.YoungEarth) earth = body;
                    break;
                }
            }

            if (moon?.Now != null && earth != null) moon.ToRadius = earth.ToRadius * moon.Now.Value.Px / earth.Now.Value.Px;
        }

        /// <summary>The edge of a body's band at arc u: how far from us it lies on the red layer's scale.</summary>
        float RhoAt(MatterBand band, float u)
        {
            layout.Evaluate(u, inner, outer, out _, out _);
            return outer[band.Index];
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (layout == null || rig == null || bodies.Count == 0 || bodies[0].Renderer == null) return;
            if (watch.Again() is ViewPreset view) OnFocus(view);
            float dt = GraphTime.Delta, k = 1 - Mathf.Exp(-Ease * dt);
            Vector3 eye = Standing.Eye(rig, look), head = look * Vector3.up;
            bool moved = false;
            int count = 0;
            foreach (Body body in bodies)
            {
                bool here = body.Now.HasValue && (body.Look != Look.Moon || earth != null), lights = here && body.Alpha <= 0;
                if (lights)
                {
                    // it lights up where it belongs instead of sliding in from the last view
                    body.U = body.ToU;
                    body.Radius = body.ToRadius;
                }

                float alpha = Mathf.MoveTowards(body.Alpha, here ? 1 : 0, dt * FadeSpeed);
                moved |= alpha != body.Alpha;
                body.Alpha = alpha;
                bool shown = alpha > 0;
                if (body.Renderer.enabled != shown) body.Renderer.enabled = shown;
                if (body.Name != null && body.Name.Hidden == (here && alpha > 0.5f))
                {
                    body.Name.Hidden = !body.Name.Hidden;
                    moved = true;
                }

                if (!shown) continue;
                if (here && body.Look != Look.Moon)
                {
                    float u = Mathf.Abs(body.ToU - body.U) < 1e-6f ? body.ToU : Mathf.Lerp(body.U, body.ToU, k);
                    float r = Mathf.Abs(body.ToRadius - body.Radius) < 1e-5f * body.ToRadius ? body.ToRadius : Mathf.Lerp(body.Radius, body.ToRadius, k);
                    moved |= u != body.U || r != body.Radius;
                    body.U = u;
                    body.Radius = r;
                }

                if (body.Look == Look.Moon) continue;
                body.Rho = RhoAt(body.Band, body.U);
                Vector3 at = GraphWarp.ToWorld(body.U, GraphStyle.MatterY, body.Rho);
                if (here) body.Turn = Quaternion.Slerp(body.Turn, Standing.Facing(at - eye, head, body.Now.Value.Above, body.Now.Value.Roll), lights ? 1 : k);
                body.Place.SetPositionAndRotation(at, body.Turn);
                body.Place.localScale = Vector3.one * body.Radius;
                body.Material.SetVector(AtId, new Vector4(body.U, GraphStyle.MatterY, body.Rho, 0));
                GraphMaterials.SetAlpha(body.Material, alpha);
                if (body.Look != Look.Planets && count < tips.Length)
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
                    moon.Place.SetPositionAndRotation(earth.Place.position + off, moon.Turn);
                    moon.Place.localScale = Vector3.one * moon.Radius;
                    moon.Material.SetVector(AtId, new Vector4(moon.U, GraphStyle.MatterY, moon.Rho, 0));
                    moon.Material.SetVector(LightId, new Vector4(light.x, light.y, light.z, 0.72f));
                    moon.Material.renderQueue = Queue(Look.Moon, Mathf.Sin(turn) < 0);
                    GraphMaterials.SetAlpha(moon.Material, moon.Alpha);
                }
            }

            MoteMaterials.SetTips(tips, count);
            Names(ctx, rig, moved);
            names.Tick(ctx, rig);
        }

        /// <summary>The names keep beside their bodies while these and the camera move.</summary>
        void Names(GraphContext ctx, CameraRig rig, bool moved)
        {
            Vector3 head = rig.Cam.transform.up;
            foreach (Body body in bodies)
            {
                if (body.Name == null || body.Name.Hidden || !body.Now.HasValue) continue;
                float r = body.Radius * rig.PixelsPerUnit(body.Place.position) / LabelSystem.UiScale;
                Vector3 data = new Vector3(body.U, GraphStyle.MatterY, body.Rho);
                moved |= data != body.Name.Data;
                body.Name.Data = data;

                // a flat body is as high as it is seen from above
                float s = Vector3.Dot(body.Turn * Vector3.right, head), t = Vector3.Dot(body.Turn * Vector3.forward, head);
                float high = body.Look is Look.Web or Look.Galaxy or Look.Nebula ? r * (body.Look == Look.Web ? 1.12f : 1.04f) * Mathf.Sqrt(s * s + t * t) : r * 1.04f;
                int side = body.Now.Value.Name;
                moved |= Standing.Beside(body.Name, side == 4 ? 2 : side, side switch
                {
                    1 => new Vector2(r * 1.06f + 12, 0),
                    2 => new Vector2(-r * 1.06f - 12, 0),
                    3 => new Vector2(0, high + 17),
                    4 => new Vector2(0.15f * r, -high - 17),
                    5 => new Vector2(0, -high - 36),
                    _ => new Vector2(0, -high - 17)
                });
            }

            if (moved) names.Moved(ctx);
        }
    }
}
