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
    /// rocks, and the asteroid that ended the dinosaurs at Chicxulub. Each keeps to the shell of space as large as its real distance from us
    /// (<see cref="SpaceLaw"/>): it starts when and where it formed, out in the young solar system, swings outward with that shell while it waits
    /// (in the asteroid belt for billions of years), and falls through all the smaller shells down to our own line on the day it struck.
    /// The body itself runs along its path from where it formed to where it struck, one pass every <see cref="TravelSeconds"/>; where the view shows
    /// the Earth itself, the rocks of the bombardment fall on it. An impact that
    /// changed life rises in one line from the impact to the life event it caused (the end-Cretaceous extinction), and what it ended goes up in
    /// embers (<see cref="Why.Life.EmbersLayer"/>). Each path's key points say which distances are measured and which are
    /// schematic (impactors.json and Docs/research/impacts.md). A view shows the paths it is about
    /// (<see cref="Shares"/>), the tour whichever it points at.
    /// </summary>
    public sealed class ImpactorLayer : GraphLayer
    {
        public const string DataPath = "Data/impactors";

        public override int Order => 7;
        public override IEnumerable<string> RequiredTexts => new[] { MatterLayer.DataPath, DataPath };

        /// <summary>Samples per segment between two key points of a path.</summary>
        const int SegmentSamples = 40;

        /// <summary>Seconds the body's streak takes along its whole path (the paths' phase runs 0..1 from formation to
        /// impact, so every body, long path or short, takes the same time).</summary>
        public const float TravelSeconds = 4096f / 455f;   // about 9: whole steps of the shaders' clock (WhyFlowCycles), so both keep in time

        /// <summary>The second of each pass at which the first body strikes; what it causes starts then.</summary>
        public const float StrikeSeconds = 2.9f;

        const float FlashSeconds = 1.6f;

        /// <summary>After its strike a body is gone for this share of a pass.</summary>
        const float Gone = 0.26f;

        /// <summary>From this share of its way on a rock turns toward the Earth that stands in the picture; it strikes within so much of its disc.</summary>
        const float TurnsAt = 0.4f, WithinDisc = 0.72f;

        /// <summary>A strike's flash grows with the body, up to that of one this large (px), and is this much larger where it changed life.</summary>
        const float FlashPx = 24, FlashOnLife = 1.6f;

        /// <summary>The path's glow where it plunges, and how much brighter the light is that rises from an impact into life.</summary>
        const float PlungeIntensity = 1.5f, HeadFlow = 3.2f;

        /// <summary>The path's hue: matter's red, as its strands.</summary>
        static readonly Color PathColor = new Color(1f, 0.06f, 0.035f);

        /// <summary>How much of each body's path a view shows (views not named: none), and how large the body itself (px at 1080p).</summary>
        static readonly Dictionary<string, (string view, float share, float px)[]> Shares = new Dictionary<string, (string, float, float)[]>
        {
            ["theia"] = new[] { ("earth", 0.5f, 10.5f) },   // about half the Earth's width, beside the first Earth of that view
            ["late_heavy_bombardment"] = new[] { ("earth", 0.35f, 7f) },
            ["chicxulub"] = new[] { ("life", 0.6f, 6f), ("complex_life", 0.6f, 8f), ("mammals", 0.8f, 10f), ("kpg", 1f, 17f) }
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
            public Anchor Anchor;
            public readonly List<Rock> Rocks = new List<Rock>();

            /// <summary>The name that rides along with the body, and the one that stands where it formed.</summary>
            public LabelSpec Rides, Formed;

            /// <summary>The body is followed on its last fall only: it is the one that changed life.</summary>
            public bool Falls => Rocks.Count > 0 && Rocks[0].Reach < 1;
        }

        /// <summary>A body on its path: arc and size of the shell it keeps to (log10 of the metres across) at each point, and the way it has gone
        /// there as the view lays it out.</summary>
        sealed class Rock
        {
            public (float u, double size)[] Path;
            public float[] Along;

            /// <summary>The phase it strikes at, and the share of its path it is followed on (1: all of it; less: its fall, slowed down).</summary>
            public float Start, Reach = 1;

            /// <summary>Where on the disc of an Earth in the picture it strikes (radii to the right and up).</summary>
            public Vector2 Strikes;

            /// <summary>Where it is just now, and whether it is there at all.</summary>
            public Vector3 Data;
            public bool Flies;

            public MoteMeshBuilder Points;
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
            SpaceLaw clock = SpaceLaw.For("", default);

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
                    (float u, double size)[] path = Sample(imp, clock, shiftYa, shiftDecades);
                    if (path.Length < 2) continue;
                    Rock rock = new Rock
                    {
                        Path = path, Along = new float[path.Length], Start = (StrikeSeconds / TravelSeconds + k * 0.37f) % 1f,
                        Reach = imp.LifeEvent != null ? 0.3f : 1f, Points = new MoteMeshBuilder(600), Strikes = n > 1 ? OnDisc(k, n) : Vector2.zero
                    };
                    if (n == 1 && imp.LifeEvent == null) MatterBodies.World(rock.Points, id, WorldFace.Moon, 31);   // a world of its own
                    else MatterBodies.Rock(rock.Points, id, 31 + k, n == 1 ? 900 : 240);
                    bodies.Add(rock);
                    pts.Clear();
                    for (int i = 0; i < path.Length; i++)
                    {
                        // faint while the body waits, brightening as it closes in: the plunge is the point
                        float t = i / (float)(path.Length - 1);
                        float close = Mathf.Pow(t, 6f);
                        // one that is followed on its fall only comes out of the dark on its long way: nobody sees where it began
                        float seen = imp.LifeEvent == null ? 1 : Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.2f, 0.6f, t));
                        byte alpha = (byte)(255 * seen * Mathf.Lerp(n > 1 ? 0.05f : 0.22f, n > 1 ? 0.35f : 0.75f, close));
                        pts.Add(new LinePoint(new Vector3(path[i].u, GraphStyle.MatterY, (float)path[i].size), new Color32(255, 255, 255, alpha), n > 1 ? 1.2f : 1.8f, 0,
                            Mathf.Lerp(0.8f, PlungeIntensity, close)));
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
                        Text = PlainNames.TryGetValue(imp.Id, out string plain) ? plain : imp.FormedLabel, Data = anchor.Data, Priority = priority, SizePx = 15,
                        Color = ViewNames.Bright, Align = TextAlignmentOptions.Left, PixelOffset = new Vector2(4, 13), AnchorKey = anchor.Key, Ids = ids, HandoffFade = true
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

        /// <summary>
        /// A path: between key points the distance from Earth (log10 metres) runs evenly in clock arc; the last point is our own line,
        /// where the body struck.
        /// </summary>
        static (float u, double size)[] Sample(Impactor imp, SpaceLaw clock, double shiftYa, double shiftDecades)
        {
            List<Vector2> path = new List<Vector2>(imp.Path.Count * SegmentSamples + 2);
            for (int s = 0; s + 1 < imp.Path.Count; s++)
            {
                KeyPoint a = imp.Path[s], b = imp.Path[s + 1];
                // the swarm's shift moves the arrival, not the start; the last key point lands at the impact
                bool last = s + 2 == imp.Path.Count;
                double yaA = s == 0 ? a.Ya : a.Ya - shiftYa, yaB = b.Ya - shiftYa;
                float uA = DeepTime.Arc(yaA), uB = DeepTime.Arc(yaB);
                // a shell as large as twice the distance has it for its radius; once down on our line it has nowhere further to fall
                double dA = a.Log10DistanceM + Across + (s == 0 ? shiftDecades : shiftDecades * 0.5),
                    dB = last ? Math.Min(clock.HomeAt(uB), dA) : b.Log10DistanceM + Across + shiftDecades * 0.5;
                for (int i = s == 0 ? 0 : 1; i <= SegmentSamples; i++)
                {
                    float t = i / (float)SegmentSamples;
                    path.Add(new Vector2(Mathf.Lerp(uA, uB, t), (float)(dA + (dB - dA) * t)));
                }
            }

            return Rounded(path);
        }

        static readonly double Across = Math.Log10(2);

        /// <summary>One of n places spread over a disc.</summary>
        static Vector2 OnDisc(int k, int n)
        {
            float a = k * 2.39996323f + 0.7f, r = WithinDisc * Mathf.Sqrt((k + 0.5f) / n);
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
        }

        /// <summary>The path with its corners at the key points rounded: nothing turns on the spot out there.</summary>
        static (float u, double size)[] Rounded(List<Vector2> path)
        {
            const int reach = 9;
            Vector2[] rounded = path.ToArray();
            for (int pass = 0; pass < 2; pass++)
            {
                Vector2[] from = (Vector2[])rounded.Clone();
                for (int i = 1; i < from.Length - 1; i++)
                {
                    int r = Mathf.Min(reach, i, from.Length - 1 - i);
                    Vector2 sum = Vector2.zero;
                    for (int j = i - r; j <= i + r; j++) sum += from[j];
                    rounded[i] = sum / (2 * r + 1);
                }
            }

            (float, double)[] points = new (float, double)[rounded.Length];
            for (int i = 0; i < points.Length; i++) points[i] = (rounded[i].x, rounded[i].y);
            return points;
        }

        /// <summary>A point of a path in data space under a law.</summary>
        static Vector3 Data((float u, double size) p, SpaceLaw law) => new Vector3(p.u, GraphStyle.MatterY, law.Rho(p.u, p.size));

        /// <summary>Lays the paths out for a view: how far along each point lies there, so that the bodies move evenly across the picture.</summary>
        void LayOut(ViewPreset preset)
        {
            WarpState warp = preset.Warp();
            foreach (Paths p in paths)
            {
                foreach (Rock rock in p.Rocks)
                {
                    Vector3 before = Vector3.zero;
                    for (int i = 0; i < rock.Path.Length; i++)
                    {
                        Vector3 d = Data(rock.Path[i], SpaceLaw.Ahead), at = GraphWarp.ToWorld(d.x, d.y, d.z, warp);
                        rock.Along[i] = i == 0 ? 0 : rock.Along[i - 1] + Vector3.Distance(before, at);
                        before = at;
                    }
                }

                if (p.Anchor != null && p.Rocks.Count > 0) p.Anchor.Rho = Data(p.Rocks[0].Path[0], SpaceLaw.Ahead).z;
            }

            law = -1;
        }

        /// <summary>A name rides along with its body, and is gone with it.</summary>
        bool Ride(Paths p, float alpha)
        {
            bool hidden = p.Rocks.Count == 0 || p.Target <= 0 || p.Radius <= 0 || alpha < 0.5f || !p.Rocks[0].Flies || !names.There, moved = hidden != p.Rides.Hidden;
            p.Rides.Hidden = hidden;
            if (hidden) return moved;
            p.Rides.Data = p.Rocks[0].Data;
            return true;
        }

        public override void Upload(GraphContext ctx)
        {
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
                p.Material.SetFloat("_BySize", 1);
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
                    rock.Material = MoteMaterials.Motes(GraphMaterials.QueueLife + 6);
                    if (rock.Material == null) return;
                    rock.Material.SetFloat("_Raw", 1);
                    rock.Material.SetFloat("_Spin", 0);
                    rock.Material.SetFloat("_Lift", 1.1f);
                    rock.Renderer = AddMesh("Rock " + p.Id, rock.Points.ToMesh("Rock " + p.Id, new Bounds(Vector3.zero, Vector3.one * 6)), rock.Material);
                    rock.Renderer.enabled = false;
                    rock.Points = null;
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

        static readonly int AtId = Shader.PropertyToID("_At");

        /// <summary>A point of a rock's way: where on its path (data space), and where in the world, turned toward the Earth's disc at last if one stands there.</summary>
        static Vector3 Place(Rock rock, float share, Vector3? strikes, out Vector3 data)
        {
            float at = share * rock.Along[rock.Along.Length - 1];
            int i = Array.BinarySearch(rock.Along, at);
            i = Mathf.Clamp(i < 0 ? ~i : i, 1, rock.Along.Length - 1);
            data = Vector3.Lerp(Data(rock.Path[i - 1], SpaceLaw.Now), Data(rock.Path[i], SpaceLaw.Now), Mathf.InverseLerp(rock.Along[i - 1], rock.Along[i], at));
            Vector3 place = GraphWarp.ToWorld(data);
            return strikes.HasValue ? Vector3.Lerp(place, strikes.Value, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(TurnsAt, 1, share))) : place;
        }

        /// <summary>Sets a body on its path where the light runs just now, turning as it goes, its hot side ahead.</summary>
        static void Fly(Rock rock, float radius, float flash, float alpha, Vector3? strikes)
        {
            bool shown = radius > 0 && alpha > 0;
            float phase = Mathf.Repeat((float)(FlowClock.Seconds / TravelSeconds % 1.0) - rock.Start, 1f), since = phase * TravelSeconds / FlashSeconds;
            // followed only at the end of its way it falls ever faster, and the light at its head is its own
            float share = rock.Reach < 1 ? 1 - rock.Reach * Mathf.Pow(1 - phase, 0.75f) : Mathf.Max((phase - Gone) / (1 - Gone), 0), comes = rock.Reach < 1 ? phase : share;
            rock.Flies = shown && comes > 0;
            if (rock.Renderer.enabled != rock.Flies) rock.Renderer.enabled = rock.Flies;
            bool flashes = shown && since < 1;
            if (rock.Flash.enabled != flashes) rock.Flash.enabled = flashes;
            if (flashes)
            {
                Vector3 end = Data(rock.Path[rock.Path.Length - 1], SpaceLaw.Now);
                rock.Flash.transform.position = strikes ?? GraphWarp.ToWorld(end);
                rock.Flash.transform.localScale = Vector3.one * (flash * (1.4f + 2.6f * (1 - (1 - since) * (1 - since))));
                rock.FlashMaterial.SetVector(AtId, new Vector4(end.x, end.y, end.z, 0));
                GraphMaterials.SetAlpha(rock.FlashMaterial, alpha * (1 - since) * Mathf.Sqrt(1 - since));
            }

            if (!rock.Flies) return;
            alpha *= Mathf.Clamp01(comes / 0.05f);
            const float ahead = 0.004f;
            bool last = share > 1 - ahead;
            Vector3 place = Place(rock, share, strikes, out rock.Data), near = Place(rock, last ? share - ahead : share + ahead, strikes, out _), way = last ? place - near : near - place;
            Quaternion heading = way.sqrMagnitude > 1e-12f ? Quaternion.LookRotation(way, Vector3.up) : Quaternion.identity;
            Transform t = rock.Renderer.transform;
            t.SetPositionAndRotation(place, heading * Quaternion.AngleAxis((float)(FlowClock.Seconds * 80 % 360), Vector3.forward));
            t.localScale = Vector3.one * radius;
            rock.Material.SetVector(AtId, new Vector4(rock.Data.x, rock.Data.y, rock.Data.z, 0));
            GraphMaterials.SetAlpha(rock.Material, alpha);
        }

        public override void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            if (preset == null) return;
            SpaceLaw.Head(preset);
            LayOut(preset);
            string like = ViewNames.Like(preset);
            foreach (Paths p in paths)
            {
                p.Target = 0;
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
                    if (p.Formed != null && p.Rocks.Count > 0) p.Formed.Data = Data(p.Rocks[0].Path[0], SpaceLaw.Now);
                names.Moved(ctx);
            }

            names.Tick(ctx, rig);
            bool earth = MatterBodiesLayer.EarthStands(out Vector3 centre, out float radius), rides = false;
            Transform eye = rig.Cam.transform;
            foreach (Paths p in paths)
            {
                if (p.Material == null) continue;
                float target = Highlighter.HasHighlight && Highlighter.IsHighlighted(p.Ids) ? 1f : p.Target;
                float next = p.Shown < 0 ? target : Mathf.MoveTowards(p.Shown, target, GraphTime.Delta * 1.2f);
                float alpha = Mathf.Clamp01(next / Mathf.Max(p.Target, 0.01f));
                foreach (Rock rock in p.Rocks)
                {
                    Vector3? strikes = null;
                    if (earth && p.Rocks.Count > 1)
                    {
                        // on the side of the ball that faces the eye
                        Vector2 on = rock.Strikes;
                        strikes = centre + (eye.right * on.x + eye.up * on.y + (eye.position - centre).normalized * Mathf.Sqrt(1 - on.sqrMagnitude)) * radius;
                    }

                    Fly(rock, p.Radius, p.Flash, alpha, strikes);
                }

                if (p.Rides != null) rides |= Ride(p, alpha);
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
