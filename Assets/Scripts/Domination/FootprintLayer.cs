using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Runtime.InteropServices;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using Why.Humans;
using Debug = UnityEngine.Debug;

namespace Why.Domination
{
    /// <summary>
    /// The human footprint: people above the life they farm above the matter they dig, three bodies of points that swell along the
    /// path of time (<see cref="Stratum"/>), each against its own size today, with its quantity at both ends. Between them runs
    /// the exchange: food rises from the farm to the people, metal, fuel and stone rise from the ground through the farm to them.
    /// The people's body stands in the footprint view only (elsewhere the streams are the people); the farm and the minerals
    /// lie under the human branch wherever the view lets them (<see cref="StrataEmphasis"/>). One draw call.
    /// </summary>
    public sealed class FootprintLayer : GraphLayer
    {
        public const string View = "footprint";

        const int Columns = 512, MouthSides = 48;
        const int Points = 16_000, Food = 260, Metal = 180;

        /// <summary>The bodies' first year, and the years at which the footprint view's own lens starts to spread time evenly.</summary>
        const double FirstYear = -10000, LensYears = 160;

        /// <summary>Seconds a point takes from the first year to now, and one takes to rise from body to body.</summary>
        const float DriftSeconds = 95, RiseSeconds = 9;

        /// <summary>The calendar years of the labels: the view's beginning, and where food and metal are named.</summary>
        const double BeginningYear = -2950, ExchangeYear = 1500;

        const int PeopleRow = 0;

        /// <summary>The plates behind the words: those among the exchange hide what passes behind them.</summary>
        static readonly Color Plate = new Color(0.01f, 0.01f, 0.012f, 0.7f), AmongExchange = new Color(0.01f, 0.01f, 0.012f, 0.94f);

        /// <summary>Where the quantities at both ends stand on a tall screen, whose edges are the ends themselves (px at 1080p).</summary>
        static readonly Vector2[] BeginningInside = { new Vector2(60, 40) }, TodayInside = { new Vector2(-135, 0) };

        [StructLayout(LayoutKind.Sequential)]
        struct Vertex
        {
            public Vector3 Pos;
            public Vector4 P, Q;
            public Vector2 S;
        }

        static readonly VertexAttributeDescriptor[] Layout =
        {
            new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 3),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
            new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 2),
        };

        /// <summary>The kinds of marks Why/Strata draws.</summary>
        enum Mark
        {
            Point,
            Body,
            Mouth,
            Riser
        }

        static readonly int ShowId = Shader.PropertyToID("_Show"), RiseId = Shader.PropertyToID("_Rise"), PxId = Shader.PropertyToID("_Px");

        /// <summary>After the farm and the minerals, whose strata it reads.</summary>
        public override int Order => 52;

        readonly List<Vertex> vertices = new List<Vertex>();
        readonly List<int> indices = new List<int>();
        readonly List<LabelSpec> labels = new List<LabelSpec>();
        Color[] paths;
        int rows;
        Material material;
        MeshRenderer body;
        FarmLayer farmLayer;
        ExtractionLayer mineralLayer;
        float people = -1;
        LabelSpec mineralsThen;

        // what the pointer finds on a body: the body and the year under it, each made when first pointed at
        const int HitSamples = 96;
        readonly Dictionary<(int stratum, int year), LabelSpec> pointed = new Dictionary<(int, int), LabelSpec>();
        Stratum[] bodies;
        double nowYear;
        int labelled = -1;
        Vector4 shown = Vector4.one * -1;
        bool handheld;

        void Awake() => handheld = SystemInfo.deviceType == DeviceType.Handheld;

        public override void Prepare(GraphContext ctx)
        {
            HumanWorld world = ctx.Shared<HumanWorld>(HumanWorld.SharedKey);
            Stratum farm = ctx.Shared<Stratum>(Stratum.FarmKey), minerals = ctx.Shared<Stratum>(Stratum.MineralsKey), wild = ctx.Shared<Stratum>(Stratum.WildKey);
            if (world == null || farm == null || minerals == null) return;

            Stopwatch sw = Stopwatch.StartNew();
            double now = ctx.NowYear;
            Stratum humanity = new Stratum
            {
                Name = "People", Y = GraphStyle.HumansY, Start = FirstYear, Quantity = world.WorldPopulation, Reference = world.WorldPopulation(now),
                Share = (_, __) => 1
            };
            humanity.Kinds.Add(new StratumKind { Id = "people", Name = humanity.Name });

            Stratum[] strata = wild != null ? new[] { humanity, farm, minerals, wild } : new[] { humanity, farm, minerals };
            bodies = strata;
            nowYear = now;
            rows = strata.Sum(s => s.Kinds.Count);
            paths = new Color[Columns * 2 * rows];
            System.Random rng = new System.Random(1804);
            int[] firstRow = new int[strata.Length];
            int row = 0;
            for (int i = 0; i < strata.Length; i++)
            {
                firstRow[i] = row;
                row = AddStratum(strata[i], i, row, handheld ? Points / 3 : Points, now, rng);
            }

            int part = handheld ? 3 : 1;
            AddRisers(humanity, 1, firstRow[1], -1, 1, Food / part, now, rng);
            AddRisers(minerals, 2, firstRow[2], firstRow[1], 2, Metal / part, now, rng);

            // the world's people with their year, as the lands' line says them
            AddEnds(ctx, humanity, "", "\npeople in " + (int)Math.Floor(now), "", now);
            AddEnds(ctx, farm, " hectares", "\nhectares", "farm:all", now);
            mineralsThen = AddEnds(ctx, minerals, " tonnes a year", "\ntonnes a year", "extraction:all", now);
            AddExchange(ctx, "food for people", humanity, farm, new Color(0.78f, 0.95f, 0.8f), now);
            AddExchange(ctx, "metal, fuel and stone for their tools", farm, minerals, new Color(1f, 0.8f, 0.76f), now);
            Debug.Log($"[Why] FootprintLayer.Prepare {sw.ElapsedMilliseconds} ms ({vertices.Count} vertices, {rows} kinds; today {string.Join(", ", strata.Select(s => s.Name + " " + Stratum.InWords(s.Quantity(now))))})");
        }

        /// <summary>The year of a column: even steps in the view's own lens.</summary>
        static double YearAt(float along, double now) =>
            now - (Math.Exp(Math.Log(now - FirstYear + LensYears) + (Math.Log(LensYears) - Math.Log(now - FirstYear + LensYears)) * along) - LensYears);

        /// <summary>One stratum: the paths of its kinds, its outline, its mouth at the present, and its points. Returns the next free row.</summary>
        int AddStratum(Stratum s, int index, int row, int points, double now, System.Random rng)
        {
            int kinds = s.Kinds.Count;
            float[] peak = new float[kinds];
            for (int c = 0; c < Columns; c++)
            {
                double year = YearAt(c / (Columns - 1f), now);
                float radius = year < s.Start - 1 ? 0 : s.Radius(year), arc = DeepTime.Arc(Math.Max(now - year, 1e-3)), from = 0;
                for (int k = 0; k < kinds; k++)
                {
                    float share = (float)s.Share(k, year), dense = radius * share;
                    paths[(2 * (row + k)) * Columns + c] = new Color(arc, (float)Math.Max(now - year, 0), radius, from);
                    paths[(2 * (row + k) + 1) * Columns + c] = new Color(share, dense, s.Y, Stratum.Rho);
                    peak[k] = Mathf.Max(peak[k], dense);
                    from += share;
                }
            }

            // the outline and the mouth light with the whole stratum (farm:all, extraction:all), not with one of its kinds
            int outline = index == 0 ? 0 : index == 3 ? s.Kinds[0].HighlightId : s.Kinds[0].HighlightId / GraphIds.FarmBase * GraphIds.FarmBase + 99;
            if (index == 2) outline = GraphIds.ExtractionBase + 99;
            for (int c = 0; c < Columns; c++)
            {
                for (int side = -1; side <= 1; side += 2)
                    Add(new Vector3(row, c / (Columns - 1f), side), new Vector4(0, 0, outline, 0), new Vector4(0, 0, 0, (int)Mark.Body), index, 0);
                if (c > 0) Quad(vertices.Count - 4);
            }

            int center = vertices.Count;
            Add(new Vector3(row, 1, 0), new Vector4(0, 0, outline, 0), new Vector4(0, 0, 0, (int)Mark.Mouth), index, 0);
            for (int i = 0; i <= MouthSides; i++)
            {
                Add(new Vector3(row, 1, i / (float)MouthSides), new Vector4(0, 0, outline, 0), new Vector4(1, 0, 0, (int)Mark.Mouth), index, 0);
                if (i == 0) continue;
                indices.Add(center);
                indices.Add(vertices.Count - 2);
                indices.Add(vertices.Count - 1);
            }

            float all = Mathf.Max(peak.Sum(), 1e-9f);
            for (int k = 0; k < kinds; k++)
            {
                for (int c = 0; c < Columns; c++) paths[(2 * (row + k) + 1) * Columns + c].g /= Mathf.Max(peak[k], 1e-9f);
                int n = Mathf.RoundToInt(points / 3f * peak[k] / all * Mathf.Min(1, all / Stratum.RadiusNow));
                for (int i = 0; i < n; i++)
                {
                    float rate = 1f / (DriftSeconds * (0.8f + 0.4f * (float)rng.NextDouble()));
                    // evenly over the round of the body
                    float out_ = 0.95f * Mathf.Sqrt((float)rng.NextDouble());
                    AddPoint(new Vector3(row + k, (float)rng.NextDouble(), (float)rng.NextDouble()), s.Kinds[k].HighlightId, rate,
                        new Vector4((i + (float)rng.NextDouble()) / n, 1.5f + 0.9f * (float)rng.NextDouble(), out_, (int)Mark.Point), index, 0);
                }
            }

            return row + kinds;
        }

        /// <summary>
        /// Streaks that rise from one body to the people: as many along time as the square root of the quantity's own body is wide
        /// (<paramref name="measure"/>), so the first trickle of metal is still seen beside today's flood.
        /// </summary>
        void AddRisers(Stratum measure, int stratum, int fromRow, int throughRow, int what, int count, double now, System.Random rng)
        {
            float[] sum = new float[Columns];
            for (int c = 1; c < Columns; c++)
            {
                double year = YearAt((c - 0.5f) / (Columns - 1f), now);
                sum[c] = sum[c - 1] + (year < measure.Start ? 0 : Mathf.Sqrt(measure.Radius(year)));
            }

            int id = stratum == 1 ? GraphIds.FarmBase + 99 : GraphIds.ExtractionBase + 99;
            for (int i = 0, c = 1; i < count; i++)
            {
                float at = (i + (float)rng.NextDouble()) / count * sum[Columns - 1];
                while (c < Columns - 1 && sum[c] < at) c++;
                float along = (c - 1 + Mathf.InverseLerp(sum[c - 1], sum[c], at)) / (Columns - 1f);
                AddPoint(new Vector3(fromRow, along, (float)rng.NextDouble()), id, 1f / (RiseSeconds * (0.75f + 0.5f * (float)rng.NextDouble())),
                    new Vector4(PeopleRow, 0.9f + 0.5f * (float)rng.NextDouble(), throughRow, (int)Mark.Riser), stratum, what);
            }
        }

        void AddPoint(Vector3 pos, int id, float rate, Vector4 q, int stratum, int what)
        {
            for (int c = 0; c < 4; c++) Add(pos, new Vector4(c % 2 * 2 - 1, c / 2 * 2 - 1, id, rate), q, stratum, what);
            Quad(vertices.Count - 4);
        }

        void Add(Vector3 pos, Vector4 p, Vector4 q, int stratum, int what) =>
            vertices.Add(new Vertex { Pos = pos, P = p, Q = q, S = new Vector2(stratum, what) });

        void Quad(int a)
        {
            indices.Add(a);
            indices.Add(a + 1);
            indices.Add(a + 2);
            indices.Add(a + 2);
            indices.Add(a + 1);
            indices.Add(a + 3);
        }

        /// <summary>The stratum's name and quantity where the view begins (returned), and its quantity today.</summary>
        LabelSpec AddEnds(GraphContext ctx, Stratum s, string unitThen, string unitNow, string anchor, double now)
        {
            string then = $"{s.Name}\n<size=72%>{Stratum.InWords(s.Quantity(BeginningYear))}{unitThen}</size>";
            string today = $"{Stratum.InWords(s.Quantity(now))}<size=72%>{unitNow}</size>";
            LabelSpec beginning = new LabelSpec
            {
                Text = then, Data = s.Center(BeginningYear, now), Priority = 90, SizePx = 22, Color = Color.white, PixelOffset = new Vector2(0, 40), Plate = AmongExchange,
                Fallbacks = BeginningInside, Align = TextAlignmentOptions.Left, AnchorKey = anchor, Hidden = true, Undimmed = true
            };
            labels.Add(beginning);
            labels.Add(new LabelSpec
            {
                Text = today, Data = s.Center(now, now), Priority = 90, SizePx = 22, Color = Color.white, PixelOffset = new Vector2(48, 0), Plate = Plate,
                Fallbacks = TodayInside, Align = TextAlignmentOptions.Left, AnchorKey = anchor, Hidden = true, Undimmed = true
            });
            return beginning;
        }

        void AddExchange(GraphContext ctx, string text, Stratum above, Stratum below, Color color, double now)
        {
            Vector3 a = above.Center(ExchangeYear, now), b = below.Center(ExchangeYear, now);
            float middle = 0.5f * (a.y - above.Radius(ExchangeYear) + b.y + below.Radius(ExchangeYear));
            labels.Add(new LabelSpec
            {
                Text = text, Data = new Vector3(a.x, middle, a.z), Priority = 70, SizePx = 16, Color = color,
                Align = TextAlignmentOptions.Center, Hidden = true, Undimmed = true, Plate = AmongExchange
            });
        }

        public override void Upload(GraphContext ctx)
        {
            if (vertices.Count == 0) return;
            Texture2D texture = new Texture2D(Columns, rows * 2, TextureFormat.RGBAFloat, false, true)
            {
                name = "StrataPaths", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
            texture.SetPixels(paths);
            texture.Apply(false, true);

            Mesh mesh = new Mesh { name = "Strata" };
            MeshUpdateFlags flags = MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices | MeshUpdateFlags.DontNotifyMeshUsers;
            mesh.SetVertexBufferParams(vertices.Count, Layout);
            mesh.SetVertexBufferData(vertices, 0, 0, vertices.Count, 0, flags);
            mesh.SetIndexBufferParams(indices.Count, IndexFormat.UInt32);
            mesh.SetIndexBufferData(indices, 0, 0, indices.Count, flags);
            mesh.subMeshCount = 1;
            mesh.SetSubMesh(0, new SubMeshDescriptor(0, indices.Count), flags);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e6f);
            mesh.UploadMeshData(true);

            material = new Material(Shader.Find("Why/Strata")) { renderQueue = GraphMaterials.QueueHumans - 2 };
            material.SetTexture("_Paths", texture);
            material.SetColor("_People", GraphStyle.Humans);
            material.SetColor("_Life", GraphStyle.Life);
            material.SetColor("_Matter", GraphStyle.Matter);
            body = AddMesh("Strata", mesh, material);
            body.enabled = false;
            labels.ForEach(ctx.Labels.Add);
            ctx.Labels.Things.Add(Under);
            farmLayer = GraphRoot.Instance.Layers.OfType<FarmLayer>().FirstOrDefault();
            mineralLayer = GraphRoot.Instance.Layers.OfType<ExtractionLayer>().FirstOrDefault();
            vertices.Clear();
            vertices.TrimExcess();
            indices.Clear();
            indices.TrimExcess();
            paths = null;
        }

        /// <summary>
        /// A body under the pointer answers as its name does, and says how much it was in the year pointed at (the value of its
        /// series there, as the names at its ends say it).
        /// </summary>
        LabelSpec Under(Vector2 at)
        {
            GraphRoot root = GraphRoot.Instance;
            // (nothing while the camera flies: the card of the year that was clicked stays, or closes)
            if (people < 0.5f || body == null || !body.enabled || root == null || root.Rig == null || root.Rig.Flying) return null;
            CameraRig rig = root.Rig;
            float nearest = 1, yScale = GraphWarp.Current.YScale;
            int found = -1;
            double when = 0;
            for (int i = 0; i < bodies.Length; i++)
            {
                if ((i == 0 ? people : i == 1 ? shown.y : i == 2 ? shown.z : shown.w / FarmLayer.WildStrength) < 0.5f) continue;
                Stratum s = bodies[i];
                Vector2 from = default;
                float fromRadius = 0;
                double fromYear = 0;
                for (int c = 0; c <= HitSamples; c++)
                {
                    double year = YearAt(c / (float)HitSamples, nowYear);
                    Vector3 centre = GraphWarp.ToWorld(DeepTime.Arc(Math.Max(nowYear - year, 1e-3)), s.Y, Stratum.Rho);
                    Vector3 to = rig.Cam.WorldToScreenPoint(centre);
                    float radius = to.z > 0 && year >= s.Start ? s.Radius(year) * yScale * rig.PixelsPerUnit(centre) : 0;
                    if (radius > 0 && fromRadius > 0)
                    {
                        Vector2 way = (Vector2)to - from;
                        float t = Mathf.Clamp01(Vector2.Dot(at - from, way) / Mathf.Max(way.sqrMagnitude, 1e-6f));
                        float far = (at - from - way * t).magnitude / Mathf.Max(Mathf.Lerp(fromRadius, radius, t), 6 * LabelSystem.UiScale);
                        if (far < nearest)
                        {
                            nearest = far;
                            found = i;
                            when = fromYear + (year - fromYear) * t;
                        }
                    }

                    from = to;
                    fromRadius = radius;
                    fromYear = year;
                }
            }

            if (found < 0) return null;
            // no finer than the series can tell
            double ago = nowYear - when, step = ago > 2000 ? 100 : ago > 200 ? 10 : 1;
            int told = (int)Math.Min(DeepTime.RoundYear(when, step), Math.Floor(nowYear));
            if (!pointed.TryGetValue((found, told), out LabelSpec label)) pointed[(found, told)] = label = Say(found, told);
            return label;
        }

        /// <summary>The card of a body in a year: its own words, and under them the quantity then.</summary>
        LabelSpec Say(int index, int year)
        {
            Stratum s = bodies[index];
            double quantity = s.Quantity(year);
            string amount = index == 0 ? Stratum.InWords(quantity) + " people" : index == 1 ? Stratum.InWords(quantity) + " hectares"
                : index == 2 ? Stratum.InWords(quantity) + " tonnes a year"
                : quantity.ToString("0.#", System.Globalization.CultureInfo.InvariantCulture) + " megatonnes of carbon";
            string of = index == 1 ? "farm:all" : index == 2 ? "extraction:all" : index == 3 ? "farm:wild_mammals" : null;
            Anchors.TryGet(of ?? "", out Anchor own);
            string said = "In " + (year < 1 ? 1 - year + " BCE" : year.ToString()) + ": " + amount + ".";
            string key = "strata:" + index + ":" + year;
            // the year that runs is now
            double ago = year >= Math.Floor(nowYear) ? 0 : nowYear - year;
            Anchors.Register(new Anchor
            {
                Key = key, Label = s.Name, Blurb = own == null ? said : said + "\n\n" + own.Blurb,
                Level = own?.Level ?? GraphLevel.Humans, YearsAgo = ago, EndYearsAgo = ago, Y = s.Y, Rho = Stratum.Rho
            });
            return new LabelSpec { Text = s.Name, AnchorKey = key };
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (body == null) return;
            GraphRoot root = GraphRoot.Instance;
            bool here = root != null && root.CurrentPreset != null && root.CurrentPreset.Id == View;
            people = people < 0 ? here ? 1 : 0 : Mathf.MoveTowards(people, here ? 1 : 0, GraphTime.Delta * 1.4f);

            Vector4 show = new Vector4(people, farmLayer != null ? farmLayer.Shown : 0, mineralLayer != null ? mineralLayer.Shown : 0, farmLayer != null ? farmLayer.WildShown : 0);
            // the wild mammals pass where the minerals are named at their beginning
            int words = people <= 0.6f ? 0 : show.w > 0.5f * FarmLayer.WildStrength ? 2 : 1;
            if (words != labelled)
            {
                labelled = words;
                foreach (LabelSpec l in labels) l.Hidden = words == 0 || words == 2 && l == mineralsThen;
                ctx.Labels.MarkDirty();
            }

            if (body.enabled) material.SetFloat(PxId, LabelSystem.UiScale);
            if (show == shown) return;
            shown = show;
            material.SetVector(ShowId, show);
            material.SetVector(RiseId, new Vector4(people, people, 0, 0));
            material.SetFloat(PxId, LabelSystem.UiScale);
            body.enabled = show.x + show.y + show.z + show.w > 0.004f;
        }
    }
}
