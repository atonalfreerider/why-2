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
    /// rocks, and the asteroid that ended the dinosaurs at Chicxulub. The red layer's radius is the real distance from our
    /// lineage (<see cref="MatterScale"/>), so each body's path is drawn where it was: it starts when and where the body
    /// formed, out in the young solar system, keeps its distance from Earth while it waits (in the asteroid belt for
    /// billions of years), and plunges back into the inner track on the day it struck. Everything is a red line, as the rest
    /// of the matter layer: the body itself is a bright head running along its path from where it formed to where it struck,
    /// one pass every <see cref="TravelSeconds"/>. An impact that changed life rises in one line from the impact to the life
    /// event it caused (the end-Cretaceous extinction). Each path's key points say which distances are measured and which are
    /// schematic (impactors.json and Docs/research/impacts.md). A view shows the paths it is about
    /// (<see cref="Shares"/>), the tour whichever it points at. Close enough to be seen, the head of the light is the body itself:
    /// a rock on its way in, and when it strikes, what it ended goes up in embers (<see cref="Why.Life.EmbersLayer"/>).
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

        /// <summary>A strike's flash grows with the body, up to that of one this large (px), and is this much larger where it changed life.</summary>
        const float FlashPx = 24, FlashOnLife = 1.6f;

        /// <summary>The path's glow where it plunges, and how much brighter the body is than its path.</summary>
        const float PlungeIntensity = 1.5f, HeadFlow = 3.2f;

        /// <summary>The path's hue: matter's red, as its strands.</summary>
        static readonly Color PathColor = new Color(1f, 0.06f, 0.035f);

        /// <summary>How much of each body's path a view shows (views not named: none), and how large the body itself (px at 1080p).</summary>
        static readonly Dictionary<string, (string view, float share, float px)[]> Shares = new Dictionary<string, (string, float, float)[]>
        {
            ["theia"] = new[] { ("stars", 0.8f, 20f), ("earth", 0.8f, 54f) },
            ["late_heavy_bombardment"] = new[] { ("earth", 0.35f, 7f) },
            ["chicxulub"] = new[] { ("life", 0.6f, 6f), ("complex_life", 0.6f, 8f), ("mammals", 0.8f, 10f), ("kpg", 1f, 17f) }
        };

        /// <summary>The paths' names in plain words, and those that every view of theirs shows.</summary>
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

        /// <summary>One rock's path in data space (u, y, rho), from where it formed to the inner track.</summary>
        sealed class Track
        {
            public Vector3[] Data;
            public IdRange Ids;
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
            public LineMeshBuilder Lines;
            public Material Material;
            public MeshRenderer Renderer;
            public IdRange Ids;
            public float Target, Shown = -1, Radius, Flash;

            /// <summary>The body itself is seen: the light that runs along its path is out.</summary>
            public bool Headless;

            public readonly List<Rock> Rocks = new List<Rock>();

            /// <summary>Its name in each view it is named in, and the size of the body there.</summary>
            public readonly List<(LabelSpec label, float px)> Names = new List<(LabelSpec, float)>();

            /// <summary>The body is followed on its last fall only: it is the one that changed life.</summary>
            public bool Falls => Rocks.Count > 0 && Rocks[0].Reach < 1;
        }

        /// <summary>A body on its path: the path in data space, the distance along it at each point, its share of a head start.</summary>
        sealed class Rock
        {
            public Vector3[] Data;
            public float[] Along;

            /// <summary>The phase it strikes at, and the share of its path it is followed on (1: all of it; less: its fall, slowed down).</summary>
            public float Start, Reach = 1;

            public MoteMeshBuilder Points;
            public MeshRenderer Renderer, Flash;
            public Material Material, FlashMaterial;
        }

        readonly List<Track> tracks = new List<Track>();
        readonly List<Rise> rises = new List<Rise>();
        readonly List<Paths> paths = new List<Paths>();
        readonly ViewNames names = new ViewNames();
        ViewWatch watch;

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
            MatterLayout layout = MatterLayout.Build(matter);
            if (layout.IsEmpty) return;
            MatterScale scale = new MatterScale(layout);

            int id = GraphIds.ImpactBase, rocks = 0, vertices = 0;
            List<LinePoint> pts = new List<LinePoint>(256);
            foreach (Impactor imp in file.Impactors)
            {
                if (imp?.Path == null || imp.Path.Count < 2 || string.IsNullOrEmpty(imp.Id)) continue;
                imp.Path.Sort((a, b) => b.Ya.CompareTo(a.Ya));
                int first = id, n = Mathf.Max(1, imp.Count);
                LineMeshBuilder lines = new LineMeshBuilder(256 * n);
                Vector3 formedAt = Vector3.zero;
                List<Rock> bodies = new List<Rock>(n);
                for (int k = 0; k < n; k++)
                {
                    // a swarm's rocks strike one after another across the span, from a spread of distances
                    double shiftYa = n > 1 ? imp.ImpactSpreadYa * k / (n - 1) : 0;
                    double shiftDecades = n > 1 ? imp.SpreadDecades * (((k * 7) % n) / (double)(n - 1) - 0.5) * 2 : 0;
                    Vector3[] data = Sample(imp, scale, shiftYa, shiftDecades);
                    if (data.Length < 2) continue;
                    if (k == 0) formedAt = data[0];

                    pts.Clear();
                    float[] along = new float[data.Length];
                    for (int i = 1; i < data.Length; i++) along[i] = along[i - 1] + Vector3.Distance(data[i - 1], data[i]);
                    float length = along[data.Length - 1];
                    Rock rock = new Rock { Data = data, Along = along, Start = (StrikeSeconds / TravelSeconds + k * 0.37f) % 1f, Reach = imp.LifeEvent != null ? 0.3f : 1f, Points = new MoteMeshBuilder(600) };
                    if (n == 1 && imp.LifeEvent == null) MatterBodies.World(rock.Points, id, WorldFace.Moon, 31);   // a world of its own
                    else MatterBodies.Rock(rock.Points, id, 31 + k, n == 1 ? 900 : 240);
                    bodies.Add(rock);
                    for (int i = 0; i < data.Length; i++)
                    {
                        // faint while the body waits, brightening as it closes in: the plunge is the point
                        float t = i / (float)(data.Length - 1);
                        float close = Mathf.Pow(t, 6f);
                        byte alpha = (byte)(255 * Mathf.Lerp(n > 1 ? 0.05f : 0.22f, n > 1 ? 0.35f : 0.75f, close));
                        pts.Add(new LinePoint(data[i], new Color32(255, 255, 255, alpha), n > 1 ? 1.2f : 1.8f, 0,
                            Mathf.Lerp(0.8f, PlungeIntensity, close)));
                    }

                    // the body: one streak per pass, its phase normalised to the path (0 formed .. 1 struck); a swarm's
                    // rocks start their passes apart
                    lines.AddFlowPath(pts, id, length > 0 ? 1f / length : 1f, rock.Start);
                    tracks.Add(new Track { Data = data, Ids = IdRange.Single(id) });
                    id++;
                    rocks++;
                }

                IdRange ids = new IdRange(first, id - 1);
                Paths drawn = new Paths { Id = imp.Id, Lines = lines, Ids = ids };
                drawn.Rocks.AddRange(bodies);
                paths.Add(drawn);
                vertices += lines.VertexCount;
                for (int t = tracks.Count - n; t < tracks.Count; t++)
                {
                    if (t >= 0) tracks[t].Ids = ids;
                }

                Anchor anchor = new Anchor
                {
                    Key = "impactor:" + imp.Id, Label = imp.Name, Blurb = imp.Blurb, Level = GraphLevel.Matter,
                    YearsAgo = imp.FormedYa, EndYearsAgo = imp.ImpactYa, Y = GraphStyle.MatterY, Rho = formedAt.z,
                    Ids = ids, Tier = 2
                };
                Anchors.Register(anchor);
                if (!string.IsNullOrEmpty(imp.FormedLabel))
                {
                    // a world's name stands by its fall, a rock's where the rock began
                    LabelSpec Label(Vector3 at, float priority) => new LabelSpec
                    {
                        Text = PlainNames.TryGetValue(imp.Id, out string plain) ? plain : imp.FormedLabel, Data = at, Priority = priority, SizePx = 15,
                        Color = ViewNames.Bright, Align = TextAlignmentOptions.Left, PixelOffset = new Vector2(4, 13), AnchorKey = anchor.Key, Ids = ids, HandoffFade = true
                    };
                    if (!NamedIn.Contains(imp.Id)) names.Fine(ctx, Label(formedAt, 24));
                    else foreach ((string view, float _, float px) in Shares[imp.Id]) drawn.Names.Add((names.Own(ctx, Label(Falling(bodies[0].Data), 50), view), px));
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
        /// A path in data space: between key points the distance from Earth (log10 metres) runs linearly in clock arc,
        /// placed on the red layer's scale; the last point is the inner track, where the body struck.
        /// </summary>
        static Vector3[] Sample(Impactor imp, MatterScale scale, double shiftYa, double shiftDecades)
        {
            List<Vector3> data = new List<Vector3>(imp.Path.Count * SegmentSamples + 2);
            for (int s = 0; s + 1 < imp.Path.Count; s++)
            {
                KeyPoint a = imp.Path[s], b = imp.Path[s + 1];
                // the swarm's shift moves the arrival, not the start; the last key point lands at the impact
                bool last = s + 2 == imp.Path.Count;
                double yaA = s == 0 ? a.Ya : a.Ya - shiftYa, yaB = b.Ya - shiftYa;
                float uA = DeepTime.Arc(yaA), uB = DeepTime.Arc(yaB);
                double dA = a.Log10DistanceM + (s == 0 ? shiftDecades : shiftDecades * 0.5),
                    dB = last ? b.Log10DistanceM : b.Log10DistanceM + shiftDecades * 0.5;
                for (int i = 0; i <= SegmentSamples; i++)
                {
                    if (s > 0 && i == 0) continue;
                    float t = i / (float)SegmentSamples;
                    float u = Mathf.Lerp(uA, uB, t);
                    double log10 = dA + (dB - dA) * t;
                    float rho = scale.Rho(u, log10);
                    if (rho < 0) rho = scale.EnvelopeAt(u);
                    data.Add(new Vector3(u, GraphStyle.MatterY, rho));
                }
            }

            if (data.Count > 0)
            {
                Vector3 end = data[data.Count - 1];
                data.Add(new Vector3(end.x, end.y, 0));
            }

            return Rounded(data);
        }

        /// <summary>Where a path has come down to a tenth of its greatest distance.</summary>
        static Vector3 Falling(Vector3[] data)
        {
            float most = 0;
            foreach (Vector3 p in data) most = Mathf.Max(most, p.z);
            for (int i = data.Length - 1; i > 0; i--)
                if (data[i].z > 0.1f * most) return data[i];
            return data[0];
        }

        /// <summary>The path with its corners at the key points rounded: nothing turns on the spot out there.</summary>
        static Vector3[] Rounded(List<Vector3> data)
        {
            const int reach = 9;
            Vector3[] rounded = data.ToArray();
            for (int pass = 0; pass < 2; pass++)
            {
                Vector3[] from = (Vector3[])rounded.Clone();
                for (int i = 1; i < from.Length - 1; i++)
                {
                    int r = Mathf.Min(reach, i, from.Length - 1 - i);
                    Vector3 sum = Vector3.zero;
                    for (int j = i - r; j <= i + r; j++) sum += from[j];
                    rounded[i] = sum / (2 * r + 1);
                }
            }

            return rounded;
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
                rise.Paths.Lines.AddFlowPath(pts, rise.Ids.Max, rl > 0 ? 1f / rl : 1f, StrikeSeconds / TravelSeconds);
            }

            foreach (Paths p in paths)
            {
                p.Material = MoteMaterials.Strands(GraphMaterials.QueueMatter + 2);
                if (p.Material == null) return;
                p.Material.SetColor("_Color", PathColor);
                p.Material.SetFloat("_Flow", HeadFlow);
                p.Material.SetFloat("_FlowFreq", 1f);
                p.Material.SetFloat("_FlowSpeed", 1f / TravelSeconds);
                p.Material.SetFloat("_FlowSharp", 26f);
                p.Renderer = AddMesh("Impactor " + p.Id, p.Lines.ToMesh("Impactor " + p.Id), p.Material);
                p.Lines = null;
                foreach (Rock rock in p.Rocks)
                {
                    rock.Material = MoteMaterials.Motes(GraphMaterials.QueueLife + 6);
                    if (rock.Material == null) return;
                    rock.Material.SetFloat("_Raw", 1);
                    rock.Material.SetFloat("_Spin", 0);
                    rock.Renderer = AddMesh("Rock " + p.Id, rock.Points.ToMesh("Rock " + p.Id, new Bounds(Vector3.zero, Vector3.one * 6)), rock.Material);
                    rock.Renderer.enabled = false;
                    rock.Points = null;
                    rock.FlashMaterial = MoteMaterials.Motes(GraphMaterials.QueueLife + 6);
                    rock.FlashMaterial.SetFloat("_Raw", 1);
                    MoteMeshBuilder flash = new MoteMeshBuilder(4);
                    MatterBodies.Flash(flash, p.Ids.Min);
                    rock.Flash = AddMesh("Strike " + p.Id, flash.ToMesh("Strike " + p.Id, new Bounds(Vector3.zero, Vector3.one * 3)), rock.FlashMaterial);
                    rock.Flash.enabled = false;
                }
            }
        }

        static readonly int AtId = Shader.PropertyToID("_At");

        /// <summary>Sets a body on its path where the light runs just now, turning as it goes, its hot side ahead.</summary>
        static void Fly(Rock rock, float radius, float flash, float alpha)
        {
            bool shown = radius > 0 && alpha > 0;
            if (rock.Renderer.enabled != shown) rock.Renderer.enabled = shown;
            float phase = Mathf.Repeat((float)(FlowClock.Seconds / TravelSeconds % 1.0) - rock.Start, 1f), since = phase * TravelSeconds / FlashSeconds;
            bool flashes = shown && since < 1;
            if (rock.Flash.enabled != flashes) rock.Flash.enabled = flashes;
            if (!shown) return;
            if (flashes)
            {
                Vector3 end = rock.Data[rock.Data.Length - 1];
                rock.Flash.transform.position = GraphWarp.ToWorld(end);
                rock.Flash.transform.localScale = Vector3.one * (flash * (1.4f + 2.6f * (1 - (1 - since) * (1 - since))));
                rock.FlashMaterial.SetVector(AtId, new Vector4(end.x, end.y, end.z, 0));
                GraphMaterials.SetAlpha(rock.FlashMaterial, alpha * (1 - since) * Mathf.Sqrt(1 - since));
            }

            // followed only at the end of its way it falls ever faster, and the light at its head is its own
            float share = rock.Reach < 1 ? 1 - rock.Reach * Mathf.Pow(1 - phase, 0.75f) : phase;
            alpha *= Mathf.Clamp01(phase / 0.05f);
            float at = share * rock.Along[rock.Along.Length - 1];
            int i = Array.BinarySearch(rock.Along, at);
            i = Mathf.Clamp(i < 0 ? ~i : i, 1, rock.Along.Length - 1);
            Vector3 from = rock.Data[i - 1], to = rock.Data[i];
            Vector3 data = Vector3.Lerp(from, to, Mathf.InverseLerp(rock.Along[i - 1], rock.Along[i], at));
            Vector3 place = GraphWarp.ToWorld(data), way = GraphWarp.ToWorld(to) - GraphWarp.ToWorld(from);
            Quaternion heading = way.sqrMagnitude > 1e-10f ? Quaternion.LookRotation(way, Vector3.up) : Quaternion.identity;
            Transform t = rock.Renderer.transform;
            t.SetPositionAndRotation(place, heading * Quaternion.AngleAxis((float)(FlowClock.Seconds * 80 % 360), Vector3.forward));
            t.localScale = Vector3.one * radius;
            rock.Material.SetVector(AtId, new Vector4(data.x, data.y, data.z, 0));
            GraphMaterials.SetAlpha(rock.Material, alpha);
        }

        public override void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            string like = preset != null ? ViewNames.Like(preset) : null;
            foreach (Paths p in paths)
            {
                p.Target = 0;
                p.Radius = p.Flash = 0;
                // clear of the world as it falls past: beside its path, or under it where time runs down and the path lies flat
                foreach ((LabelSpec label, float px) in p.Names)
                    label.PixelOffset = ScreenLayout.IsPortrait ? new Vector2(-16, -1.25f * px - 16) : new Vector2(1.25f * px + 14, 0);
                if (like == null || !Shares.TryGetValue(p.Id, out (string view, float share, float px)[] shares)) continue;
                foreach ((string view, float share, float px) in shares)
                {
                    if (view != like) continue;
                    p.Target = share;
                    float unit = preset.Pose().Distance * 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
                    p.Radius = px * unit;
                    p.Flash = Mathf.Min(p.Falls ? px * FlashOnLife : px, FlashPx) * unit;
                }
            }
        }

        /// <summary>Paths come and go with the views and the tour; the bodies on them move in the shader.</summary>
        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (watch.Again() is ViewPreset view) OnFocus(view);
            names.Tick(ctx, rig);
            foreach (Paths p in paths)
            {
                if (p.Renderer == null) continue;
                float target = Highlighter.HasHighlight && Highlighter.IsHighlighted(p.Ids) ? 1f : p.Target;
                float next = p.Shown < 0 ? target : Mathf.MoveTowards(p.Shown, target, GraphTime.Delta * 1.2f);
                foreach (Rock rock in p.Rocks) Fly(rock, p.Radius, p.Flash, Mathf.Clamp01(next / Mathf.Max(p.Target, 0.01f)));
                bool headless = p.Radius > 0 && p.Falls;
                if (headless != p.Headless)
                {
                    p.Headless = headless;
                    p.Material.SetFloat("_Flow", headless ? 0 : HeadFlow);
                }

                if (next == p.Shown) continue;
                p.Shown = next;
                p.Renderer.enabled = next > 0;
                GraphMaterials.SetAlpha(p.Material, next);
            }
        }
    }
}
