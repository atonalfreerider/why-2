using System;
using System.Collections.Generic;
using System.Diagnostics;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// Bodies that struck the Earth (impactors.json): Theia, whose collision made the Moon, the Late Heavy Bombardment's
    /// rocks, and the asteroid that ended the dinosaurs at Chicxulub. Each comes from the blade of space as large as its real distance from us when it formed
    /// (<see cref="SpaceLaw"/>), out in the young solar system, and falls down to our own line, to the moment it struck. The way between the two is the
    /// picture's. The body runs down its way again and again, one pass every <see cref="TravelSeconds"/>. An impact that
    /// changed life rises in one line from the impact to the life event it caused (the end-Cretaceous extinction), and what it ended goes up in
    /// embers (<see cref="Why.Life.EmbersLayer"/>). Which distances are measured say impactors.json and Docs/research/impacts.md. A view shows the falls it is
    /// about (<see cref="Shares"/>), the tour whichever it points at.
    /// </summary>
    public sealed class ImpactorLayer : GraphLayer
    {
        public const string DataPath = "Data/impactors";

        public override int Order => 7;
        public override IEnumerable<string> RequiredTexts => new[] { MatterLayer.DataPath, DataPath };

        /// <summary>Points of the line of a fall.</summary>
        const int LinePoints = 48;

        /// <summary>A fall begins so many e-folds from the root of its blade; in the picture at most so many units of the path before the place it strikes, and after it.</summary>
        const double BeginsAt = 2.1, Before = 6, After = 2;

        /// <summary>Seconds the body's streak takes along its whole path (the paths' phase runs 0..1 from formation to
        /// impact, so every body, long path or short, takes the same time).</summary>
        public const float TravelSeconds = 4096f / 455f;   // about 9: whole steps of the shaders' clock (WhyFlowCycles), so both keep in time

        /// <summary>The second of each pass at which the first body strikes; what it causes starts then.</summary>
        public const float StrikeSeconds = 2.9f;

        const float FlashSeconds = 1.6f;

        /// <summary>After its strike a body is gone for this share of a pass.</summary>
        const float Gone = 0.26f;

        /// <summary>A strike's flash grows with the body, up to that of one this large (px), and is this much larger where it changed life.</summary>
        const float FlashPx = 24, FlashOnLife = 1.6f;

        /// <summary>The path's glow where it plunges, and how much brighter the light is that rises from an impact into life.</summary>
        const float PlungeIntensity = 1.5f, HeadFlow = 3.2f;

        const float FadeSpeed = 1.2f;

        /// <summary>The path's hue: matter's red.</summary>
        static readonly Color PathColor = new Color(1f, 0.06f, 0.035f);

        /// <summary>The views a body falls in, how much of the line of its fall each shows (none where it would lie among many lines or under a name: there one sees the
        /// stone fall), and how large the body itself is (px at 1080p).</summary>
        static readonly Dictionary<string, (string view, float share, float px)[]> Shares = new Dictionary<string, (string, float, float)[]>
        {
            ["theia"] = new[] { ("earth", 0f, 10.5f) },   // about half the Earth's width, beside the first Earth of that view
            ["late_heavy_bombardment"] = new[] { ("earth", 0.35f, 7f) },
            ["chicxulub"] = new[] { ("life", 0f, 6f), ("complex_life", 0f, 8f), ("mammals", 0f, 10f), ("kpg", 1f, 17f) }
        };

        /// <summary>The paths' names in plain words, and those that ride along with their body.</summary>
        static readonly Dictionary<string, string> PlainNames = new Dictionary<string, string>
        {
            ["theia"] = "Theia, a neighbour world", ["late_heavy_bombardment"] = "Rocks rain down", ["chicxulub"] = "The asteroid forms beyond Jupiter"
        };

        static readonly HashSet<string> NamedIn = new HashSet<string> { "theia" };

        sealed class KeyPoint
        {
            [JsonProperty("ya")] public double Ya;
            [JsonProperty("log10DistanceM")] public double Log10DistanceM;
            [JsonProperty("kind")] public string Kind;
            [JsonProperty("note")] public string Note;
        }

        sealed class Impactor
        {
            [JsonProperty("id")] public string Id;
            [JsonProperty("name")] public string Name;
            [JsonProperty("formedLabel")] public string FormedLabel;
            [JsonProperty("epoch")] public string Epoch;
            [JsonProperty("lifeEvent")] public string LifeEvent;
            [JsonProperty("lifeLabel")] public string LifeLabel;
            [JsonProperty("blurb")] public string Blurb;
            [JsonProperty("source")] public string Source;
            [JsonProperty("formedYa")] public double FormedYa;
            [JsonProperty("impactYa")] public double ImpactYa;
            [JsonProperty("path")] public List<KeyPoint> Path;

            /// <summary>A swarm (the bombardment): this many rocks, their impacts spread over <see cref="ImpactSpreadYa"/>
            /// before <see cref="ImpactYa"/>, their distances varied by up to <see cref="SpreadDecades"/>.</summary>
            [JsonProperty("count")] public int Count = 1;
            [JsonProperty("impactSpreadYa")] public double ImpactSpreadYa;
            [JsonProperty("spreadDecades")] public double SpreadDecades;
        }

        sealed class ImpactorFile
        {
            [JsonProperty("impactors")] public List<Impactor> Impactors;
        }

        sealed class Rise
        {
            public string LifeEvent, Label;
            public Vector3 From;
            public IdRange Ids;
            public Paths Paths;
        }

        /// <summary>One impactor's paths (a swarm has several), drawn and shown together.</summary>
        sealed class Paths
        {
            public string Id;
            public LineMeshBuilder Lines, Rise;
            public Material Material, RiseMaterial;
            public MeshRenderer Renderer, RiseRenderer;
            public IdRange Ids;
            public float Target, Shown = -1, Radius, Flash;

            /// <summary>How much of the bodies themselves is there.</summary>
            public float There;
            public Anchor Anchor;
            public readonly List<Rock> Rocks = new List<Rock>();

            /// <summary>The name that rides along with the body, and the one that stands where it formed.</summary>
            public LabelSpec Rides, Formed;

            /// <summary>It is the one that changed life.</summary>
            public bool Falls => Rocks.Count > 0 && Rocks[0].Hastens;
        }

        /// <summary>A body that falls: the size of the blade it comes from (log10 of the metres across: twice its distance), and the arc at which it strikes.</summary>
        sealed class Rock
        {
            public double Size;
            public float Strikes;

            /// <summary>The phase it strikes at, and whether it falls ever faster.</summary>
            public float Start;
            public bool Hastens;

            /// <summary>Its way as this frame has it: where it begins, where it bends to, where it strikes (along the path, outward).</summary>
            public Vector2 From, Bend, To;

            /// <summary>Where it is just now in the world, whether it is there at all, and how free its place is (0: it passes before a name or behind an icon, and is not seen).</summary>
            public Vector3 At;
            public bool Flies;
            public float Free = 1;

            /// <summary>How much of its way lies behind it (0..1).</summary>
            public float Share;

            public FacetMesh Facets;
            public MeshRenderer Renderer, Flash;
            public Material Material, FlashMaterial;
        }

        readonly List<Rise> rises = new List<Rise>();
        readonly List<Paths> paths = new List<Paths>();
        readonly ViewNames names = new ViewNames();
        ViewWatch watch;
        int law = -1;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            MatterFile matter = MatterFile.Parse(ctx.Text(MatterLayer.DataPath), out string error);
            if (matter == null)
            {
                Debug.LogWarning("[Why] ImpactorLayer: " + error);
                return;
            }

            ImpactorFile file;
            try
            {
                file = JsonConvert.DeserializeObject<ImpactorFile>(ctx.Text(DataPath) ?? "");
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Why] ImpactorLayer: could not parse impactors.json: " + e.Message);
                return;
            }

            if (file?.Impactors == null || file.Impactors.Count == 0) return;
            if (MatterLayout.Build(matter).IsEmpty) return;

            int id = GraphIds.ImpactBase, rocks = 0, vertices = 0;
            List<LinePoint> pts = new List<LinePoint>(256);
            foreach (Impactor imp in file.Impactors)
            {
                if (imp?.Path == null || imp.Path.Count < 2 || string.IsNullOrEmpty(imp.Id)) continue;
                imp.Path.Sort((a, b) => b.Ya.CompareTo(a.Ya));
                int first = id, n = Mathf.Max(1, imp.Count);
                LineMeshBuilder lines = new LineMeshBuilder(256 * n);
                List<Rock> bodies = new List<Rock>(n);
                for (int k = 0; k < n; k++)
                {
                    // a swarm's rocks strike one after another across the span, from a spread of distances
                    double shiftYa = n > 1 ? imp.ImpactSpreadYa * k / (n - 1) : 0;
                    double shiftDecades = n > 1 ? imp.SpreadDecades * (((k * 7) % n) / (double)(n - 1) - 0.5) * 2 : 0;
                    Rock rock = new Rock
                    {
                        Size = imp.Path[0].Log10DistanceM + shiftDecades + Across, Strikes = DeepTime.Arc(imp.Path[^1].Ya - shiftYa),
                        Start = (StrikeSeconds / TravelSeconds + k * 0.37f) % 1f, Hastens = imp.LifeEvent != null, Facets = new FacetMesh()
                    };
                    if (n == 1 && imp.LifeEvent == null) MatterBodies.World(rock.Facets, id, WorldFace.Moon, 31, 2);   // a world of its own
                    else MatterBodies.Rock(rock.Facets, id, 31 + k, n == 1 ? 2 : 1);
                    bodies.Add(rock);
                    pts.Clear();
                    for (int i = 0; i <= LinePoints; i++)
                    {
                        // out of the dark, brightening as it closes in: the plunge is the point
                        float t = i / (float)LinePoints, close = t * t * t;
                        byte alpha = (byte)(255 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0, 0.35f, t)) * Mathf.Lerp(0.22f, 0.75f, close));
                        pts.Add(new LinePoint(new Vector3(t, 0, 0), new Color32(255, 255, 255, alpha), 1.8f, 0, Mathf.Lerp(0.8f, PlungeIntensity, close)));
                    }

                    if (n == 1) lines.AddPolyline(pts, id); // many rocks are seen by themselves, their lines would only cross
                    id++;
                    rocks++;
                }

                if (bodies.Count == 0) continue;
                IdRange ids = new IdRange(first, id - 1);
                Paths drawn = new Paths { Id = imp.Id, Lines = lines, Ids = ids };
                drawn.Rocks.AddRange(bodies);
                paths.Add(drawn);
                vertices += lines.VertexCount;
                Anchor anchor = new Anchor
                {
                    Key = "impactor:" + imp.Id, Label = imp.Name, Blurb = imp.Blurb, Level = GraphLevel.Matter,
                    YearsAgo = imp.FormedYa, EndYearsAgo = imp.ImpactYa, Y = GraphStyle.MatterY,
                    Ids = ids, Tier = 2
                };
                Anchors.Register(anchor);
                drawn.Anchor = anchor;
                if (!string.IsNullOrEmpty(imp.FormedLabel))
                {
                    // a world's name stands by its fall, a rock's where the rock began
                    LabelSpec Label(float priority) => new LabelSpec
                    {
                        Text = PlainNames.TryGetValue(imp.Id, out string plain) ? plain : imp.FormedLabel, Fixed = true, Priority = priority, SizePx = 15,
                        Color = ViewNames.Bright, Align = TextAlignmentOptions.Left, PixelOffset = new Vector2(4, 13), AnchorKey = anchor.Key, Ids = ids
                    };
                    if (!NamedIn.Contains(imp.Id)) drawn.Formed = names.Fine(ctx, Label(24));
                    else
                    {
                        drawn.Rides = Label(50);
                        drawn.Rides.Hidden = true;
                        names.Watch(ctx, drawn.Rides);
                    }
                }

                if (!string.IsNullOrEmpty(imp.LifeEvent))
                {
                    rises.Add(new Rise
                    {
                        LifeEvent = imp.LifeEvent, Label = imp.LifeLabel, Ids = ids, Paths = drawn,
                        From = new Vector3(DeepTime.Arc(imp.ImpactYa), GraphStyle.MatterY, 0)
                    });
                }
            }

            Debug.Log($"[Why] ImpactorLayer.Prepare {sw.ElapsedMilliseconds} ms: {file.Impactors.Count} impactors, {rocks} rocks, " +
                      $"{vertices} vertices");
        }

        static readonly double Across = Math.Log10(2);

        /// <summary>Lays a rock's way out under a law: from the blade of its distance down to our own line.</summary>
        static void LayOut(Rock rock, SpaceLaw law)
        {
            float to = (float)law.PathAt(rock.Strikes);
            rock.To = new Vector2(to, 0);
            rock.From = new Vector2(Mathf.Clamp((float)law.Along(rock.Size, BeginsAt), to - (float)Before, to + (float)After), (float)law.Outward(BeginsAt));
            rock.Bend = new Vector2(Mathf.Lerp(to, rock.From.x, 0.18f), 0.62f * rock.From.y);
        }

        /// <summary>A place of a rock's way (WhyStrand.shader has the same for the line).</summary>
        static Vector3 On(Rock rock, float t, in WarpState warp)
        {
            Vector2 p = (1 - t) * (1 - t) * rock.From + 2 * t * (1 - t) * rock.Bend + t * t * rock.To;
            return GraphWarp.OnPath(p.x, p.y, GraphStyle.MatterY, warp);
        }

        static ImpactorLayer current;

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        /// <summary>So many pieces show the way of a fall to those who keep off it.</summary>
        const int WayPieces = 16;

        /// <summary>So high over its body the name of a world that falls reaches (px at 1080p).</summary>
        const float NameOver = 22;

        /// <summary>The ways of the worlds that come to us in a view, as its own camera sees them (pixels from the bottom left): for those who place something there.</summary>
        public static void Falls(string view, in WarpState warp, in CameraPose pose, float wide, float high, List<Vector2[]> into)
        {
            if (current == null) return;
            SpaceLaw law = SpaceLaw.For(view, warp, ScreenLayout.IsPortrait);
            foreach (Paths p in current.paths)
            {
                if (p.Rides == null || !Shares.TryGetValue(p.Id, out (string view, float share, float px)[] shares) || !Array.Exists(shares, s => s.view == view)) continue;
                Rock rock = new Rock { Size = p.Rocks[0].Size, Strikes = p.Rocks[0].Strikes };
                LayOut(rock, law);
                Vector2[] way = new Vector2[WayPieces + 1];
                for (int i = 0; i < way.Length; i++) way[i] = SpaceChain.Project(On(rock, i / (float)WayPieces, warp), pose, wide, high);
                into.Add(way);
                // (and its name rides over it)
                Vector2 over = new Vector2(0, NameOver * LabelSystem.UiScale);
                into.Add(Array.ConvertAll(way, at => at + over));
            }
        }

        /// <summary>The way of a world that falls and has its name with it runs over a part of the screen as it is now (pixels from the bottom left).</summary>
        public static bool FallsOver(Rect r)
        {
            if (current == null) return false;
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Vector2 half = 0.5f * r.size + 3 * LabelSystem.UiScale * Vector2.one;
            foreach (Paths p in current.paths)
            {
                if (p.Rides == null || p.Radius <= 0) continue;
                Vector2 before = default;
                for (int i = 0; i <= WayPieces; i++)
                {
                    Vector2 at = cam.WorldToScreenPoint(On(p.Rocks[0], i / (float)WayPieces, GraphWarp.Current));
                    if (i > 0 && SpaceChain.Runs(before, at, r.center, half)) return true;
                    before = at;
                }
            }

            return false;
        }

        /// <summary>The name of a body that comes slowly is gone this far on its way: what it strikes has names and lines of its own.</summary>
        const float NameLeaves = 0.72f;

        /// <summary>A name rides along with its body, and is gone with it or before it.</summary>
        bool Ride(Paths p, float alpha)
        {
            bool hidden = p.Rocks.Count == 0 || p.Radius <= 0 || alpha < 0.5f || !p.Rocks[0].Flies || !p.Falls && p.Rocks[0].Share > NameLeaves || !names.There || OnIcon(p.Rides, p.Rocks[0].At),
                moved = hidden != p.Rides.Hidden;
            p.Rides.Hidden = hidden;
            if (hidden) return moved;
            p.Rides.Data = p.Rocks[0].At;
            return true;
        }

        /// <summary>The breadth of a letter of a name, in its size, about.</summary>
        const float LetterEm = 0.52f;

        /// <summary>A name that rides would run into an icon.</summary>
        static bool OnIcon(LabelSpec name, Vector3 at)
        {
            Vector2 p = GraphRoot.Instance.Rig.Cam.WorldToScreenPoint(at);
            float px = LabelSystem.UiScale;
            p += name.PixelOffset * px;
            return MatterBodiesLayer.Covers(new Rect(p.x, p.y - 0.6f * name.SizePx * px, name.Text.Length * LetterEm * name.SizePx * px, 1.2f * name.SizePx * px), true);
        }

        /// <summary>The room round a stone that no name and no icon may have (px at 1080p), and how fast it goes out over one.</summary>
        const float StoneRoom = 7, StoneFades = 4;

        /// <summary>A stone goes out before it passes over a name or an icon.</summary>
        static void Clear(Rock rock, float radius)
        {
            CameraRig rig = GraphRoot.Instance.Rig;
            Vector3 p = rig.Cam.WorldToScreenPoint(rock.At);
            float r = radius * rig.PixelsPerUnit(rock.At) + StoneRoom * LabelSystem.UiScale;
            Rect place = new Rect(p.x - r, p.y - r, 2 * r, 2 * r);
            bool free = !rock.Flies || !MatterBodiesLayer.Covers(place, true) && !GraphRoot.Instance.Labels.Meets(place);
            rock.Free = Mathf.MoveTowards(rock.Free, free ? 1 : 0, GraphTime.Delta * StoneFades);
        }

        public override void Upload(GraphContext ctx)
        {
            current = this;
            names.ShadeWith(AddMesh, "NamesOfImpactors", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);

            // the impact that changed life: one line from the impact up to the life event it caused
            foreach (Rise rise in rises)
            {
                if (!Anchors.TryGet("lifeevent:" + rise.LifeEvent, out Anchor life))
                {
                    Debug.LogWarning("[Why] ImpactorLayer: no life event " + rise.LifeEvent);
                    continue;
                }

                Vector3 to = life.Data;
                List<LinePoint> pts = new List<LinePoint>(25);
                for (int i = 0; i <= 24; i++)
                {
                    float t = i / 24f;
                    Vector3 p = Vector3.Lerp(rise.From, to, t);
                    p.y = Mathf.Lerp(rise.From.y, to.y, Mathf.Sin(t * Mathf.PI * 0.5f));
                    pts.Add(new LinePoint(p, new Color32(255, 255, 255, (byte)(255 * Mathf.Lerp(1f, 0.55f, t))), 2.2f, 0,
                        Mathf.Lerp(PlungeIntensity, 1f, t)));
                }

                // the consequence rises from the impact into life, its light in step with the body's (one pass per path)
                float rl = 0;
                for (int i = 1; i < pts.Count; i++) rl += Vector3.Distance(pts[i - 1].Data, pts[i].Data);
                rise.Paths.Rise = new LineMeshBuilder(32);
                rise.Paths.Rise.AddFlowPath(pts, rise.Ids.Max, rl > 0 ? 1f / rl : 1f, StrikeSeconds / TravelSeconds);
            }

            foreach (Paths p in paths)
            {
                p.Material = MoteMaterials.Strands(GraphMaterials.QueueMatter + 2);
                if (p.Material == null) return;
                p.Material.SetColor("_Color", PathColor);
                p.Material.SetFloat("_Falls", 1);
                if (p.Lines.VertexCount > 0) p.Renderer = AddMesh("Impactor " + p.Id, p.Lines.ToMesh("Impactor " + p.Id), p.Material);
                p.Lines = null;
                if (p.Rise != null)
                {
                    p.RiseMaterial = MoteMaterials.Strands(GraphMaterials.QueueMatter + 2);
                    p.RiseMaterial.SetColor("_Color", PathColor);
                    p.RiseMaterial.SetFloat("_Flow", HeadFlow);
                    p.RiseMaterial.SetFloat("_FlowFreq", 1f);
                    p.RiseMaterial.SetFloat("_FlowSpeed", 1f / TravelSeconds);
                    p.RiseMaterial.SetFloat("_FlowSharp", 26f);
                    p.RiseRenderer = AddMesh("Rise " + p.Id, p.Rise.ToMesh("Rise " + p.Id), p.RiseMaterial);
                    p.Rise = null;
                }

                foreach (Rock rock in p.Rocks)
                {
                    rock.Material = FacetMesh.Material(GraphMaterials.QueueLife + 6);
                    if (rock.Material == null) return;
                    rock.Material.SetFloat("_Lift", 1.1f);
                    rock.Material.SetFloat("_ZWrite", 0); // the names it passes stay readable over it
                    rock.Renderer = AddMesh("Rock " + p.Id, rock.Facets.ToMesh("Rock " + p.Id, new Bounds(Vector3.zero, Vector3.one * 6)), rock.Material);
                    rock.Renderer.enabled = false;
                    rock.Facets = null;
                    rock.FlashMaterial = MoteMaterials.Motes(GraphMaterials.QueueLife + 6);
                    rock.FlashMaterial.SetFloat("_Raw", 1);
                    rock.FlashMaterial.SetFloat("_Lift", 1.1f);
                    MoteMeshBuilder flash = new MoteMeshBuilder(4);
                    MatterBodies.Flash(flash, p.Ids.Min);
                    rock.Flash = AddMesh("Strike " + p.Id, flash.ToMesh("Strike " + p.Id, new Bounds(Vector3.zero, Vector3.one * 3)), rock.FlashMaterial);
                    rock.Flash.enabled = false;
                }
            }
        }

        static readonly int AtId = Shader.PropertyToID("_At"), FallId = Shader.PropertyToID("_Fall"), FallToId = Shader.PropertyToID("_FallTo");

        /// <summary>Sets a body on its path where the light runs just now, turning as it goes, its hot side ahead.</summary>
        static void Fly(Rock rock, float radius, float flash, float alpha)
        {
            bool shown = radius > 0 && alpha > 0;
            float phase = Mathf.Repeat((float)(FlowClock.Seconds / TravelSeconds % 1.0) - rock.Start, 1f), since = phase * TravelSeconds / FlashSeconds;
            float share = rock.Hastens ? 1 - Mathf.Pow(1 - phase, 0.75f) : Mathf.Max((phase - Gone) / (1 - Gone), 0);
            rock.Share = share;
            rock.Flies = shown && share > 0;
            if (rock.Renderer.enabled != rock.Flies) rock.Renderer.enabled = rock.Flies;
            bool flashes = shown && since < 1;
            if (rock.Flash.enabled != flashes) rock.Flash.enabled = flashes;
            if (flashes)
            {
                rock.Flash.transform.position = On(rock, 1, GraphWarp.Current);
                rock.Flash.transform.localScale = Vector3.one * (flash * (1.4f + 2.6f * (1 - (1 - since) * (1 - since))));
                rock.FlashMaterial.SetVector(AtId, new Vector4(rock.Strikes, GraphStyle.MatterY, 0, 0));
                GraphMaterials.SetAlpha(rock.FlashMaterial, alpha * (1 - since) * Mathf.Sqrt(1 - since));
            }

            if (!rock.Flies) return;
            alpha *= Mathf.Clamp01(share / 0.05f) * rock.Free;
            const float ahead = 0.004f;
            bool last = share > 1 - ahead;
            Vector3 place = rock.At = On(rock, share, GraphWarp.Current), near = On(rock, last ? share - ahead : share + ahead, GraphWarp.Current), way = last ? place - near : near - place;
            Quaternion heading = way.sqrMagnitude > 1e-12f ? Quaternion.LookRotation(way, Vector3.up) : Quaternion.identity;
            Transform t = rock.Renderer.transform;
            t.SetPositionAndRotation(place, heading * Quaternion.AngleAxis((float)(FlowClock.Seconds * 80 % 360), Vector3.forward));
            t.localScale = Vector3.one * radius;
            rock.Material.SetVector(AtId, new Vector4(rock.Strikes, GraphStyle.MatterY, 0, 0));
            GraphMaterials.SetAlpha(rock.Material, alpha);
        }

        public override void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            if (preset == null) return;
            SpaceLaw.Head(preset);
            WarpState warp = preset.Warp();
            law = -1;
            string like = ViewNames.Like(preset);
            foreach (Paths p in paths)
            {
                p.Target = 0;
                if (p.Anchor != null && p.Rocks.Count > 0)
                {
                    // what the tour speaks of is where it formed
                    LayOut(p.Rocks[0], SpaceLaw.Ahead);
                    p.Anchor.Fixed = On(p.Rocks[0], 0, warp);
                }

                p.Radius = p.Flash = 0;
                if (!Shares.TryGetValue(p.Id, out (string view, float share, float px)[] shares)) continue;
                foreach ((string view, float share, float px) in shares)
                {
                    if (view != like) continue;
                    p.Target = share;
                    if (p.Rides != null) p.Rides.PixelOffset = new Vector2(px * Standing.Narrow + 9, 3);
                    float unit = preset.Pose().Distance * 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
                    p.Radius = px * unit;
                    p.Flash = Mathf.Min(p.Falls ? px * FlashOnLife : px, FlashPx) * unit;
                }
            }
        }

        /// <summary>Paths come and go with the views and the tour; the bodies on them move in the shader.</summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            SpaceLaw.Tick();
            if (watch.Again() is ViewPreset view) OnFocus(view);
            if (law != SpaceLaw.Version)
            {
                law = SpaceLaw.Version;
                foreach (Paths p in paths)
                {
                    foreach (Rock rock in p.Rocks) LayOut(rock, SpaceLaw.Now);
                    if (p.Formed != null) p.Formed.Data = On(p.Rocks[0], 0, GraphWarp.Current);
                    if (p.Material == null) continue;
                    Rock first = p.Rocks[0];
                    p.Material.SetVector(FallId, new Vector4(first.From.x, first.From.y, first.Bend.x, first.Bend.y));
                    p.Material.SetVector(FallToId, new Vector4(first.To.x, first.To.y, first.Strikes, 0));
                }

                names.Moved(ctx);
            }

            names.Tick(ctx, rig);
            bool rides = false;
            foreach (Paths p in paths)
            {
                if (p.Material == null) continue;
                float target = Highlighter.HasHighlight && Highlighter.IsHighlighted(p.Ids) ? 1f : p.Target;
                float next = p.Shown < 0 ? target : Mathf.MoveTowards(p.Shown, target, GraphTime.Delta * FadeSpeed);
                p.There = Mathf.MoveTowards(p.There, p.Radius > 0 ? 1 : 0, GraphTime.Delta * 2 * FadeSpeed);
                foreach (Rock rock in p.Rocks)
                {
                    // (many stones rain down without a line; the one world that comes has its name with it, and its way ends at the Earth)
                    if (p.Rocks.Count > 1 && p.Radius > 0) Clear(rock, p.Radius);
                    Fly(rock, p.Radius, p.Flash, p.There);
                }

                if (p.Rides != null) rides |= Ride(p, p.There);
                if (next == p.Shown) continue;
                p.Shown = next;
                if (p.Renderer != null) p.Renderer.enabled = next > 0;
                GraphMaterials.SetAlpha(p.Material, next);
                if (p.RiseRenderer == null) continue;
                p.RiseRenderer.enabled = next > 0;
                GraphMaterials.SetAlpha(p.RiseMaterial, next);
            }

            if (rides) names.Moved(ctx);
        }
    }
}
