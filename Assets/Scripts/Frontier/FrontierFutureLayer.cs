using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// What can happen next. For any year that has not come the ground is loose. Under the future lens a field of grain stands over it:
    /// each grain belongs to one of 200 possible worlds (<see cref="FrontierFutures"/>) and lies where that world puts the ground, so the
    /// field is thick where the future is open. Rest the pointer on it and one whole world packs solid for a moment.
    ///
    /// Events that may come stand in the field as knots of light. Picked, the worlds where it happened come forward, light runs from it
    /// to the lands it touches, and the ground sinks or rises there.
    /// </summary>
    public sealed class FrontierFutureLayer : GraphLayer
    {
        public override int Order => 62;
        public override string[] Needs => FrontierLand.Alone;

        const string CompaniesPath = "Data/frontier/companies";

        public override IEnumerable<string> RequiredTexts => new[] { FrontierFutures.Path, CompaniesPath };

        /// <summary>Where the year goes when the lens opens today.</summary>
        const float OpenYear = 2040;

        const int FarGrains = 42_000, OwnGrains = 19_000, NearHalf = 50, NearLevels = 3, KnotGrains = 900, GlowGrains = 2, FallGrains = 30, LaneGrains = 12_000, ShellGrains = 8_000, CoastGrains = 9_000;

        const int MaxEvents = 12, MaxLanes = 20, MaxWords = 36, Zones = FrontierFutures.Lands, CurveTexels = 512;

        /// <summary>How long one world stays solid, and how long nothing is asked before the field shows one by itself: once soon after it opens, then rarely.</summary>
        const float SolidSeconds = 3.2f, FirstSeconds = 1.6f, IdleSeconds = 11f;

        static readonly int AlphaId = Shader.PropertyToID("_Alpha"), KindId = Shader.PropertyToID("_Kind"), FocusId = Shader.PropertyToID("_Focus"),
            LatticeId = Shader.PropertyToID("_Lattice"), OriginId = Shader.PropertyToID("_Origin"), WorldsId = Shader.PropertyToID("_FrWorlds"),
            FieldId = Shader.PropertyToID("_FrField"), OwnId = Shader.PropertyToID("_FrOwn"), MakeUpId = Shader.PropertyToID("_FrMakeUp"), KnotId = Shader.PropertyToID("_FrKnot"), KnotLookId = Shader.PropertyToID("_FrKnotLook"),
            KnotFootId = Shader.PropertyToID("_FrKnotFoot"), LaneFromId = Shader.PropertyToID("_FrLaneFrom"), LaneToId = Shader.PropertyToID("_FrLaneTo"),
            LaneLookId = Shader.PropertyToID("_FrLaneLook"), BodyId = Shader.PropertyToID("_FrBody"), BodyLookId = Shader.PropertyToID("_FrBodyLook"),
            SizeId = Shader.PropertyToID("_FrSize"), SaidId = Shader.PropertyToID("_FrSaid"), SaidBoxId = Shader.PropertyToID("_FrSaidBox"), CurveId = Shader.PropertyToID("_FrCurve"), ShowId = Shader.PropertyToID("_FrShow"), CrowdId = Shader.PropertyToID("_FrCrowd");

        struct Grain
        {
            public Vector4 At, More;
        }

        sealed class Body
        {
            public string id = "", name = "";
            public int tile = -1;
            public float bu = 0, bv = 0, r = 0;
            public double value = 0;
            public float[] temper = null;
        }

        sealed class Bodies
        {
            public List<Body> companies = null;
        }

        FrontierLand land;
        FrontierFutures future;
        readonly Dictionary<string, Body> bodies = new Dictionary<string, Body>();
        float share = 1;

        Grain[][] farGrains;
        Grain[] nearGrains, knotGrains, laneGrains, shellGrains, coastGrains;
        Material farField, nearField, knots, lanes, shell, coast;
        MeshRenderer[] farRenderers;
        MeshRenderer nearRenderer, knotRenderer, laneRenderer, shellRenderer, coastRenderer, shadeRenderer;

        // every world in the year shown, and the same as the shaders read it
        readonly float[] lows = new float[200 * Zones], owns = new float[200 * Zones], folk = new float[200 * Zones], likely = new float[200 * Zones];
        readonly Vector4[] spread = new Vector4[Zones];
        Vector4[] texels;
        Texture2D worlds;
        float shownYear = float.NaN;
        bool stale = true;

        // the ground as one world or one event would have it: log10 against the expected ground, and the curves made from it
        readonly float[] onLow = new float[Zones], onOwn = new float[Zones];
        readonly float[] rested = new float[CurveTexels * Zones], owned = new float[CurveTexels * Zones], high = new float[CurveTexels * Zones], curve = new float[CurveTexels * 32];
        Texture2D ground;
        float groundYear = float.NaN;

        /// <summary>1, down to 0 while one whole possible world is shown.</summary>
        public static float Unpacked { get; private set; } = 1;

        /// <summary>The possible world that has the screen, -1 while there is none.</summary>
        public static int World { get; private set; } = -1;

        float shown, packed, asked, idle;
        int chosen = -1;
        float chosenLeft;
        bool quiet;

        FrontierFutures.Event what, whatWas;
        int start;
        float whatShown;
        readonly float[] standing = new float[MaxEvents];
        readonly Pick[] eventPicks = new Pick[MaxEvents];
        readonly Vector4[] knot = new Vector4[MaxEvents], knotLook = new Vector4[MaxEvents], knotFoot = new Vector4[MaxEvents];
        readonly Vector3[] knotAt = new Vector3[MaxEvents];
        readonly Vector4[] laneFrom = new Vector4[MaxLanes], laneTo = new Vector4[MaxLanes];

        // a place in the middle of each land, among people
        readonly int[] heartTile = new int[Zones];
        readonly Vector2[] heart = new Vector2[Zones];

        /// <summary>The priority right under those of the lands' names, and the size of what is said of a land.</summary>
        const float AfterLands = 20.9f, SayPx = 14;

        readonly LabelSpec[] eventLabels = new LabelSpec[MaxEvents], landLabels = new LabelSpec[Zones];
        LabelSpec oneLabel;
        readonly int[] landText = new int[Zones];
        Vector3 onePlace;
        bool asCaption;

        // the year, while this lens moves it
        bool driving, drove;
        float driveFrom, driveTo, driveAt, driveSet;

        FrontierWorldLands powers;                            // how large the lands are in each world

        Vector2 pointer;
        float rest;
        bool restUsed;

        Body body;
        float bodyShown;
        readonly Vector4[] sizes = new Vector4[25];

        /// <summary>Light left to the body of the ground while it is loose: from afar the field draws the land, close by the ground keeps its shape.</summary>
        const float BodyAfar = 0.6f, BodyClose = 0.85f;

        float bodyLight = 1;

        void Awake() => share = SystemInfo.deviceType == DeviceType.Handheld ? 0.34f : 1;

        // ---------------------------------------------------------------- building

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            string json = ctx.Text(FrontierFutures.Path);
            if (land == null || json == null) return;
            future = FrontierFutures.Build(json, land);
            powers = new FrontierWorldLands(land, future.Worlds, future.Luck);
            if (ctx.Text(CompaniesPath) is string c)
            {
                foreach (Body b in JsonConvert.DeserializeObject<Bodies>(c).companies) bodies[b.name] = b;
            }

            for (int z = 0; z < Zones; z++)
            {
                land.Find(z, 0.3f, -1, default, out heartTile[z], out heart[z]);
            }

            Ridges();
            Sow();
            Lattice();
            Wind();
        }

        static void Put(Grain[] into, int i, Vector4 at, float a = 0, float b = 0)
        {
            into[3 * i] = new Grain { At = at, More = new Vector4(-1, -1, a, b) };
            into[3 * i + 1] = new Grain { At = at, More = new Vector4(-1, 3, a, b) };
            into[3 * i + 2] = new Grain { At = at, More = new Vector4(3, -1, a, b) };
        }

        // how much of a main ridge each texel of the land is, 0 to 255
        byte[] ridge;

        /// <summary>
        /// Finds the main ridges: crests that stand above the land for some way round. The light of the field runs along these, so
        /// that from afar one sees ranges and not a scatter of dots.
        /// </summary>
        void Ridges()
        {
            int n = land.Size, cells = n * n;
            ridge = new byte[cells * land.Tiles.Count];
            System.Threading.Tasks.Parallel.For(0, land.Tiles.Count, i =>
            {
                float texel = 2 * land.Tiles[i].half / n;
                int near = Mathf.Max(2, Mathf.RoundToInt(0.05f / texel)), wide = Mathf.Max(3, Mathf.RoundToInt(0.12f / texel)), on = 0;
                float[] h = new float[cells], above = new float[cells];
                for (int k = 0; k < cells; k++)
                {
                    Vector2 f = land.Field[i * cells + k];
                    h[k] = f.y < 0 ? 0 : FrontierLaw.GroundRank(f.x);
                }

                double sum = 0;
                for (int y = 0, k = 0; y < n; y++)
                {
                    for (int x = 0; x < n; x++, k++)
                    {
                        if (land.Field[i * cells + k].y < 0.001f) continue;
                        above[k] = 1.7f * h[k] - Ring(h, n, x, y, near) - 0.7f * Ring(h, n, x, y, wide);
                        sum += above[k] * above[k];
                        on++;
                    }
                }

                float usual = Mathf.Sqrt((float)(sum / Mathf.Max(1, on)));
                for (int k = 0; k < cells; k++) ridge[i * cells + k] = (byte)(255 * Crest(i * cells + k) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.5f * usual, 1.8f * usual, above[k])));
            });
        }

        /// <summary>The mean height on a ring round a texel.</summary>
        static float Ring(float[] h, int n, int x, int y, int r)
        {
            int d = Mathf.RoundToInt(0.707f * r);
            return 0.125f * (At(x + r, y) + At(x - r, y) + At(x, y + r) + At(x, y - r) + At(x + d, y + d) + At(x + d, y - d) + At(x - d, y + d) + At(x - d, y - d));

            float At(int i, int j) => h[Mathf.Clamp(j, 0, n - 1) * n + Mathf.Clamp(i, 0, n - 1)];
        }

        /// <summary>
        /// How many grains a place gets and how bright they are: thick along the ridges and coasts, by which the eye reads a land, and
        /// thin as dust between them. From afar the main ranges carry the land; close by every ridge has its share. Returns the sum
        /// over the tile.
        /// </summary>
        double Weigh(int tile, float[] weight, float[] lit, int at, bool close)
        {
            int n = land.Size, o = tile * n * n;
            float cell = 2 * land.Tiles[tile].half / n;
            double total = 0;
            for (int k = 0; k < n * n; k++)
            {
                float coast = land.Field[o + k].y;
                if (coast < 0.001f)
                {
                    weight[at + k] = 0;
                    continue;
                }

                float crest = Crest(o + k), main = ridge[o + k] / 255f, line = crest * Mathf.Sqrt(crest);
                coast = Mathf.Exp(-coast / 0.010f);
                weight[at + k] = cell * cell * (1 + (close ? 16 : 13) * crest * crest + (close ? 26 : 70) * main + 3 * coast);
                lit[at + k] = (close ? 0.16f + 0.72f * line + 0.7f * main : 0.11f + 0.5f * line + 1.7f * main) + 0.35f * coast;
                total += weight[at + k];
            }

            return total;
        }

        /// <summary>The share of the grains of a place that are veils: light that stands as tall as the worlds lie apart.</summary>
        float Veils(int k, bool close) => (close ? 0.27f : 0.35f) * Crest(k) + (close ? 0.16f : 0.35f) * ridge[k] / 255f;

        /// <summary>1 on the line of a crest, 0 a little below it.</summary>
        float Crest(int k) => Mathf.Clamp01((land.Crest[2 * k] / 255f - 0.70f) / 0.27f);

        /// <summary>Sows the grains of the whole world, a mesh for each tile. No tile needs another, so all are sown at once.</summary>
        void Sow()
        {
            int n = land.Size, tiles = land.Tiles.Count;
            float[] weight = new float[tiles * n * n], lit = new float[weight.Length];
            double[] of = new double[tiles];
            System.Threading.Tasks.Parallel.For(0, tiles, i => of[i] = Weigh(i, weight, lit, i * n * n, false));
            double total = 0;
            foreach (double w in of) total += w;
            farGrains = new Grain[tiles][];
            float per = (float)(FarGrains * share / total);
            System.Threading.Tasks.Parallel.For(0, tiles, tile =>
            {
                FrontierLand.Tile t = land.Tiles[tile];
                List<Vector4> at = new List<Vector4>();
                List<Vector2> light = new List<Vector2>();
                float cell = 2 * t.half / n;
                for (int y = 0, k = t.Index * n * n; y < n; y++)
                {
                    for (int x = 0; x < n; x++, k++)
                    {
                        if (weight[k] <= 0) continue;
                        int here = Mathf.FloorToInt(weight[k] * per + FrontierLand.Hash(x, y, 71u + (uint)t.Index));
                        for (int i = 0; i < here; i++)
                        {
                            Vector2 uv = new Vector2((x + FrontierLand.Hash(x, y + i * n, 72u)) * cell - t.half, (y + FrontierLand.Hash(x, y + i * n, 73u)) * cell - t.half);
                            at.Add(new Vector4(uv.x, uv.y, t.Index, land.Rank(t.Index, uv).x));
                            light.Add(new Vector2(lit[k], FrontierLand.Hash(x, y + i * n, 74u) < Veils(k, false) ? 1 : 0));
                        }
                    }
                }

                Grain[] grains = farGrains[t.Index] = new Grain[3 * at.Count];
                for (int i = 0; i < at.Count; i++) Put(grains, i, at[i], light[i].x, light[i].y);
            });
        }

        /// <summary>The grains of one land seen close by, sown on a worker when the camera comes near.</summary>
        sealed class OwnLand
        {
            public int Tile = -1, Next = -1;
            public Grain[] Grains;
            public float[] Weight, Lit;
            public Mesh Mesh;
            public Material Material;
            public MeshRenderer Renderer;
            public System.Threading.Tasks.Task Work;
            public float Shown;
        }

        readonly OwnLand[] own = { new OwnLand(), new OwnLand() };

        void SowOwn(OwnLand o)
        {
            int n = land.Size, count = o.Grains.Length / 3, made = 0, from = o.Next * n * n;
            FrontierLand.Tile t = land.Tiles[o.Next];
            float per = (float)(count / Weigh(o.Next, o.Weight, o.Lit, 0, true)), cell = 2 * t.half / n, sum = 0, due = 0.5f;
            for (int y = 0, k = 0; y < n; y++)
            {
                for (int x = 0; x < n; x++, k++)
                {
                    sum += o.Weight[k] * per;
                    for (int i = 0; sum > due && made < count; i++, made++, due++)
                    {
                        Vector2 uv = new Vector2((x + FrontierLand.Hash(x, y + i * n, 75u)) * cell - t.half, (y + FrontierLand.Hash(x, y + i * n, 76u)) * cell - t.half);
                        Put(o.Grains, made, new Vector4(uv.x, uv.y, 0, 0), o.Lit[k], FrontierLand.Hash(x, y + i * n, 77u) < Veils(from + k, true) ? 1 : 0);
                    }
                }
            }

            for (; made < count; made++) Put(o.Grains, made, new Vector4(0, 0, 0, 0));
        }

        /// <summary>Three squares of cells round the focus, each twice as wide as the one inside.</summary>
        void Lattice()
        {
            int half = Mathf.RoundToInt(NearHalf * Mathf.Sqrt(share)), k = 0;
            nearGrains = new Grain[3 * NearLevels * 4 * half * half];
            for (int level = 0; level < NearLevels; level++)
            {
                for (int y = -half; y < half; y++)
                {
                    for (int x = -half; x < half; x++) Put(nearGrains, k++, new Vector4(x, y, level, 0));
                }
            }
        }

        /// <summary>The grains of the knots, of the light that runs from them, and of a company's possible sizes.</summary>
        void Wind()
        {
            int events = future.Events.Count, each = Mathf.RoundToInt(KnotGrains * share), heart = each / 4, all = each + GlowGrains + FallGrains, k = 0;
            knotGrains = new Grain[3 * events * all];
            for (int e = 0; e < events; e++)
            {
                for (int i = 0; i < all; i++, k++)
                {
                    // 0 the thread, 1 the heart, 2 the glow round it, 3 what falls
                    int kind = i < heart ? 1 : i < each ? 0 : i < each + GlowGrains ? 2 : 3;
                    float along = kind == 0 ? (i - heart + 0.5f) / (each - heart) : FrontierLand.Hash(i, e, 81u);
                    Put(knotGrains, k, new Vector4(e, along, Bell(i, e, 82u), Bell(i, e, 84u)), kind, Bell(i, e, 86u));
                }
            }

            each = Mathf.RoundToInt(LaneGrains * share);
            laneGrains = new Grain[3 * each];
            for (int i = 0; i < each; i++)
            {
                Put(laneGrains, i, new Vector4((i + 0.5f) / each, FrontierLand.Hash(i, 1, 91u), FrontierLand.Hash(i, 2, 92u), FrontierLand.Hash(i, 3, 93u)), 0, FrontierLand.Hash(i, 4, 94u));
            }

            each = Mathf.RoundToInt(ShellGrains * share);
            shellGrains = new Grain[3 * each];
            for (int i = 0; i < each; i++)
            {
                Put(shellGrains, i, new Vector4(i % 100, FrontierLand.Hash(i, 1, 95u), FrontierLand.Hash(i, 2, 96u), FrontierLand.Hash(i, 3, 97u)));
            }
        }

        /// <summary>A chance from 0 to 1 that is mostly near the middle.</summary>
        static float Bell(int i, int e, uint seed) =>
            (FrontierLand.Hash(i, e, seed) + FrontierLand.Hash(i, e, seed + 20) + FrontierLand.Hash(i, e, seed + 40)) / 3;

        static Mesh Grains(string name, Grain[] grains)
        {
            Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            m.SetVertexBufferParams(grains.Length,
                new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4));
            m.SetVertexBufferData(grains, 0, 0, grains.Length);
            int[] ix = new int[grains.Length];
            for (int i = 0; i < ix.Length; i++) ix[i] = i;
            m.SetIndices(ix, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9));
            return m;
        }

        MeshRenderer Grains(string name, Grain[] grains, int kind, out Material material)
        {
            material = Dust(name, kind);
            MeshRenderer r = AddMesh(name, Grains(name, grains), material);
            r.enabled = false;
            return r;
        }

        static Material Dust(string name, int kind)
        {
            Material m = new Material(Shader.Find("Why/FrFuture")) { name = "Frontier" + name };
            m.SetFloat(KindId, kind);
            // the field lies under the things in the air; events and their light over them, and under all words
            if (kind > 1 && kind != 5) m.renderQueue = 2990;
            return m;
        }

        public override void Upload(GraphContext ctx)
        {
            if (future == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            farField = Dust("Futures", 0);
            farRenderers = new MeshRenderer[farGrains.Length];
            int count = 0;
            for (int t = 0; t < farGrains.Length; t++)
            {
                if (farGrains[t].Length == 0) continue;
                farRenderers[t] = AddMesh("Futures." + land.Tiles[t].id, Grains("Futures", farGrains[t]), farField);
                farRenderers[t].enabled = false;
                count += farGrains[t].Length;
            }

            nearRenderer = Grains("FuturesClose", nearGrains, 1, out nearField);
            knotRenderer = Grains("Events", knotGrains, 2, out knots);
            laneRenderer = Grains("Effects", laneGrains, 3, out lanes);
            shellRenderer = Grains("Sizes", shellGrains, 4, out shell);
            coastGrains = new Grain[3 * Mathf.RoundToInt(CoastGrains * share)];
            coastRenderer = Grains("Coast", coastGrains, 6, out coast);
            coastMesh = coastRenderer.GetComponent<MeshFilter>().sharedMesh;
            coastMesh.MarkDynamic();
            foreach (OwnLand o in own)
            {
                o.Grains = new Grain[3 * Mathf.RoundToInt(OwnGrains * share)];
                o.Weight = new float[land.Size * land.Size];
                o.Lit = new float[o.Weight.Length];
                o.Renderer = Grains("FuturesOfLand", o.Grains, 5, out o.Material);
                o.Mesh = o.Renderer.GetComponent<MeshFilter>().sharedMesh;
                o.Mesh.MarkDynamic();
            }

            Grain[] words = new Grain[3 * MaxWords];
            for (int i = 0; i < MaxWords; i++) Put(words, i, new Vector4(i, 0, 0, 0));
            shadeRenderer = Grains("Shades", words, 7, out _);
            shadeRenderer.sortingOrder = 9;   // over everything on the land, right under the labels

            count += nearGrains.Length + knotGrains.Length + laneGrains.Length + shellGrains.Length + coastGrains.Length;
            nearGrains = knotGrains = laneGrains = shellGrains = null;

            worlds = new Texture2D(future.Worlds, 32, TextureFormat.RGBAFloat, false, true) { name = "FrontierWorlds", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            texels = new Vector4[future.Worlds * 32];
            ground = new Texture2D(CurveTexels, 32, TextureFormat.RFloat, false, true) { name = "FrontierCurvesIf", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

            FrontierWorldLands.Use(powers);
            World = -1;
            Names();
            FrontierState.LensChanged += OnLens;
            FrontierState.PickedChanged += OnPicked;
            FrontierCards.Register("event", EventCard);
            FrontierCards.Register("zone", Lens.Future, LandCard);
            FrontierCards.Register("company", Lens.Future, CompanyCard);
            FrontierSearchables.Register("event", Events);
            Settings();
            Debug.Log($"[Why] FrontierFutureLayer: {future.Worlds} worlds to {future.Last}, {future.Events.Count} events, {count / 3} grains");
        }

        IEnumerable<Pick> Events()
        {
            foreach (FrontierFutures.Event e in future.Events) yield return eventPicks[e.Index];
        }

        void Names()
        {
            List<LabelSpec> all = new List<LabelSpec>();
            foreach (FrontierFutures.Event e in future.Events)
            {
                Pick pick = eventPicks[e.Index] = new Pick { Kind = "event", Name = e.name, Tile = e.tile, Zone = land.Tiles[e.tile].Zone, U = e.u, V = e.v, Steps = e.up, Data = e };
                int i = e.Index;
                FrontierPicks.Add(this, pick, 30, when: () => standing[i] > 0.5f);
                eventLabels[i] = Word($"{Broken(e.name)}\n<size=84%><color=#CDD6E6>{e.chance}</color></size>", LabelRole.Name, 15, 60 + e.odds, TMPro.TextAlignmentOptions.Left);
                eventLabels[i].OnClick = () => FrontierState.Picked = pick;
                all.Add(eventLabels[i]);
            }

            for (int z = 0; z < Zones; z++)
            {
                // after the names of all lands, before those of the cities
                landLabels[z] = Word("≈", LabelRole.Value, SayPx, AfterLands - 0.01f * z, TMPro.TextAlignmentOptions.Center);
                landText[z] = int.MinValue;
                all.Add(landLabels[z]);
            }

            oneLabel = Word("≈", LabelRole.Title, 18, 80, TMPro.TextAlignmentOptions.Center);
            all.Add(oneLabel);
            for (int i = 0; i < all.Count && i < MaxWords; i++) wordOf[all[i]] = i;
            GraphRoot.Instance.Labels.Replace(this, all);
        }

        /// <summary>A label of this lens: under it they stand before the names of the lands.</summary>
        static LabelSpec Word(string text, LabelRole role, float px, float priority, TMPro.TextAlignmentOptions align) => new LabelSpec
        {
            Text = text, Role = role, SizePx = px, Priority = priority, Align = align, Color = Color.white, Fixed = true, Hidden = true, OnTop = true, Undimmed = true
        };

        /// <summary>A long name in two lines, broken at the space nearest its middle.</summary>
        static string Broken(string name)
        {
            if (name.Length <= 18) return name;
            int middle = name.Length / 2, at = -1;
            for (int i = 0; i < name.Length; i++) if (name[i] == ' ' && (at < 0 || Mathf.Abs(i - middle) < Mathf.Abs(at - middle))) at = i;
            return at < 0 ? name : name.Substring(0, at) + "\n" + name.Substring(at + 1);
        }

        void Settings()
        {
            FrontierShots.Setting("world", v => { int w = Whole(v); quiet = true; if (w < 0) chosen = -1; else Pack(w, null, 1e6f); });
            FrontierShots.Setting("event", v =>
            {
                quiet = true;
                FrontierState.Picked = null;
                foreach (FrontierFutures.Event e in future.Events) if (e.id == v) FrontierState.Picked = eventPicks[e.Index];
            });
            FrontierShots.Setting("futurefirm", v => // "company" is the lands'
            {
                quiet = true;
                if (bodies.TryGetValue(v.Replace('_', ' '), out Body b)) FrontierState.Picked = new Pick { Kind = "company", Id = b.id, Name = b.name, Zone = land.Tiles[b.tile].Zone, Tile = b.tile, U = b.bu, V = b.bv, Steps = FrontierLaw.Money(b.value * 1e9) };
            });
            FrontierShots.Setting("rest", v =>
            {
                string[] p = v.Split(',');
                quiet = true;
                Rest(new Vector2(float.Parse(p[0], CultureInfo.InvariantCulture) * Screen.width, (1 - float.Parse(p[1], CultureInfo.InvariantCulture)) * Screen.height));
            });
        }

        static int Whole(string s) => int.Parse(s, CultureInfo.InvariantCulture);

        // ---------------------------------------------------------------- what the viewer does

        void OnLens(Lens lens)
        {
            float y = FrontierState.Year;
            if (lens == Lens.Future)
            {
                idle = 0;
                if (y > FrontierState.Today + 0.5f || y < FrontierState.Today - 1.1f) return;
                Drive(OpenYear);
                drove = true;
            }
            else
            {
                chosen = -1;
                if (FrontierState.Picked != null && FrontierState.Picked.Kind == "event") FrontierState.Picked = null;
                if (drove && Mathf.Abs(y - driveSet) < 0.02f) Drive(FrontierState.Today);
                drove = false;
            }
        }

        void Drive(float to)
        {
            driving = true;
            driveFrom = driveSet = FrontierState.Year;
            driveTo = to;
            driveAt = 0;
        }

        /// <summary>Moves the year gently, and lets go of it as soon as someone else does.</summary>
        void DriveYear(float dt)
        {
            if (Mathf.Abs(FrontierState.Year - driveSet) > 0.02f) driving = drove = false;
            if (!driving) return;
            driveAt += dt / 3.6f;
            FrontierState.Year = Mathf.Lerp(driveFrom, driveTo, Mathf.SmoothStep(0, 1, driveAt));
            driveSet = FrontierState.Year;
            if (driveAt >= 1) driving = false;
        }

        void OnPicked(Pick pick)
        {
            what = pick != null && pick.Kind == "event" ? pick.Data as FrontierFutures.Event : null;
            body = null;
            idle = 0;
            if (pick != null && !quiet)
            {
                // something else is asked now: the one world lets go, and a pointer that stays where it clicked brings no other
                chosenLeft = Mathf.Min(chosenLeft, 0.2f);
                restUsed = true;
            }

            if (what != null)
            {
                FrontierState.Lens = Lens.Future;
                if (FrontierState.Year <= FrontierState.Today + 0.9f && !driving) FrontierState.Year = OpenYear;
                chosen = -1;
                whatWas = what;
                asked = 0;
                start = what.sure ? future.First : Mathf.Max(future.First + 1, Mathf.RoundToInt(driving ? driveTo : FrontierState.Year) - Mathf.RoundToInt(what.rise - 1));
                Lay(what);
                stale = true;
            }
            else if (pick != null && pick.Kind == "company" && pick.Name != null && bodies.TryGetValue(pick.Name, out Body b))
            {
                body = b;
                FrontierFutures.Sizes s = Futures(pick, b, out _);
                for (int i = 0; i < 100; i++) sizes[i >> 2][i & 3] = s.Of[i];
            }

            if (what == null) stale = true;
        }

        /// <summary>Lays the ways the light takes: from the event to the lands it touches most, and on to those who live by trade with them.</summary>
        void Lay(FrontierFutures.Event e)
        {
            lanesUsed = 0;
            for (int k = 0; k < 8; k++) Next(e.low, null, 0.010f, 1);
            if (e.wave != null)
            {
                for (int k = 0; k < 6; k++) Next(e.wave, e.via, 0.006f, 0.6f);
            }

            float sum = 0;
            for (int i = 0; i < lanesUsed; i++)
            {
                sum += laneTo[i].w;
                laneTo[i].w = sum;
            }

            for (int i = 0; i < lanesUsed; i++) laneTo[i].w /= sum;
            for (int z = 0; z < Zones; z++) arrives[z] = Late;
            Vector2 source = Flat(e.tile, new Vector2(e.u, e.v));
            for (int i = 0; i < lanesUsed; i++)
            {
                int z = laneZone[i], via = laneVia[i];
                float far = Vector2.Distance(via < 0 ? source : Flat(heartTile[via], heart[via]), Flat(heartTile[z], heart[z]));
                arrives[z] = Mathf.Min(arrives[z], (via < 0 ? 0 : SecondWave) + 1.5f + 0.28f * far);
            }

            Vector2 Flat(int tile, Vector2 uv) => land.Centre(tile) + land.Scaled(tile, uv.x, uv.y);

            void Next(float[] effect, int[] via, float least, float part)
            {
                int best = -1;
                float most = least;
                for (int z = 0; z < Zones; z++)
                {
                    float x = Mathf.Abs(effect[z]);
                    if (x <= most || Taken(z, via != null)) continue;
                    most = x;
                    best = z;
                }

                if (best < 0 || lanesUsed >= MaxLanes) return;
                laneTo[lanesUsed] = new Vector4(heartTile[best], heart[best].x, heart[best].y, part * Mathf.Sqrt(most));
                laneVia[lanesUsed] = via != null ? via[best] : -1;
                laneZone[lanesUsed++] = best;
            }

            bool Taken(int z, bool second)
            {
                for (int i = 0; i < lanesUsed; i++) if (laneZone[i] == z && laneVia[i] >= 0 == second) return true;
                return false;
            }
        }

        /// <summary>Seconds until the second wave leaves the lands that were hit first, and until the last land knows.</summary>
        const float SecondWave = 2.2f, Late = 4.5f;

        int lanesUsed;
        readonly int[] laneVia = new int[MaxLanes], laneZone = new int[MaxLanes];

        /// <summary>When the light of the event asked about reaches each land, in seconds (as kind 3 in FrFuture.shader runs).</summary>
        readonly float[] arrives = new float[Zones];

        /// <summary>One whole world packs solid, named where the pointer asked or, by itself, on open water.</summary>
        void Pack(int world, Vector3? at, float seconds)
        {
            chosen = world;
            chosenLeft = seconds;
            seenOne = true;
            asCaption = !at.HasValue;
            if (at.HasValue) onePlace = at.Value;
            idle = 0;
            Tell(world);
        }

        /// <summary>The year the words of the world shown were said for.</summary>
        float toldYear;

        /// <summary>Who has more and who has less power in a world than today, and who is richer and poorer.</summary>
        void Tell(int world)
        {
            toldYear = FrontierRoot.Year;
            GraphRoot.Instance.Labels.SetText(oneLabel, $"One of {future.Worlds} possible worlds\n<size=88%><color=#C9D2E2>≈ {FrontierWorldLands.Story(world, toldYear)}\n≈ {future.Story(land, world, toldYear)}</color></size>");
        }

        /// <summary>The pointer rests: the grain nearest to it brings its whole world.</summary>
        void Rest(Vector2 screen)
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Vector3? hit = GraphRoot.Instance.Rig.Ground?.Invoke(cam.ScreenPointToRay(screen));
            if (!hit.HasValue) return;
            Vector3 p = FrontierRoot.ToFrontier(hit.Value);
            int tile = land.TileAt(new Vector2(p.x, p.z), out _, out _);
            if (tile < 0) return;
            Pack(Nearest(cam, screen, tile, new Vector2(p.x, p.z) - land.Centre(tile)), hit.Value, SolidSeconds);
        }

        /// <summary>The world of the grain drawn nearest a point of the screen (as Field in FrFuture.shader places it).</summary>
        int Nearest(Camera cam, Vector2 screen, int tile, Vector2 place)
        {
            OwnLand close = own[0].Tile == tile && own[0].Shown > 0.5f ? own[0] : own[1].Tile == tile && own[1].Shown > 0.5f ? own[1] : null;
            Grain[] grains = close != null ? close.Grains : farGrains[tile];
            float t = FlowClock.Wrapped, best = float.PositiveInfinity, grow = land.Grow(tile), reach = 0.02f + 0.08f * FrontierRoot.Distance;
            int zone = land.Tiles[tile].Zone, world = (int)(FrontierLand.Hash((int)t, 1, 5u) * future.Worlds), first = close != null ? 7919 : 0;
            Vector2 c = land.Centre(tile);
            Matrix4x4 toScreen = cam.projectionMatrix * cam.worldToCameraMatrix * FrontierRoot.Transform.localToWorldMatrix;
            for (int i = 0; i < grains.Length / 3; i++)
            {
                Grain grain = grains[3 * i];
                Vector4 g = grain.At;
                if (grain.More.w > 0.5f) continue;
                Vector2 m = new Vector2(g.x, g.y) * grow;
                if ((m - place).sqrMagnitude > reach * reach) continue;
                int id = i + first;
                float age = t * 0.08984375f + 0.5f * FrontierLand.Hash(id, 3, 17u) + 0.34f * Mathf.Sin(2.3f * g.x + 1.1f * g.y + tile) + 0.26f * Mathf.Sin(2.9f * g.y - 1.7f * g.x + 1.3f * tile) + 2;
                int w = (int)(FrontierLand.Hash(id, Mathf.FloorToInt(age) % 368, 23u) * future.Worlds);
                float s = land.Steps(zone, FrontierLaw.GroundRank(close == null ? g.w : land.Rank(tile, m, false).x));
                float k = Mathf.Lerp(lows[w * Zones + zone], owns[w * Zones + zone], High(s));
                float y = FrontierLaw.Shown(FrontierLaw.Money(FrontierLaw.Dollars(s) * Mathf.Pow(10, k))) * FrontierLaw.StepHeight * land.Lift;
                Vector4 q = toScreen * new Vector4(c.x + m.x, y, c.y + m.y, 1);
                if (q.w <= 0) continue;
                Vector2 at = new Vector2((q.x / q.w * 0.5f + 0.5f) * cam.pixelWidth, (q.y / q.w * 0.5f + 0.5f) * cam.pixelHeight);
                float d = (at - screen).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                world = w;
            }

            return world;
        }

        /// <summary>Whether the pointer rests on the land; the field left alone shows a world by itself now and then.</summary>
        void Watch(CameraRig rig, float dt)
        {
            Vector2 at = PointerInput.Position;
            Vector3 seen = new Vector3(FrontierRoot.Focus.x, FrontierRoot.Focus.z, FrontierRoot.Distance);
            idle += dt;
            if (driving || PointerInput.Pressed || FrontierState.Year != watchedYear || FrontierState.Sea != watchedSea || (seen - watched).sqrMagnitude > 1e-6f * seen.z * seen.z) idle = 0;
            watchedYear = FrontierState.Year;
            watchedSea = FrontierState.Sea;
            watched = seen;
            if ((at - pointer).sqrMagnitude > 16)
            {
                idle = 0;
                if ((at - pointer).sqrMagnitude > 600 && chosen >= 0 && !quiet) chosenLeft = Mathf.Min(chosenLeft, 0.2f);
                pointer = at;
                rest = 0;
                restUsed = false;
            }

            if (chosen >= 0 && Mathf.Abs(FrontierRoot.Year - toldYear) > (FrontierRoot.Year == FrontierRoot.WantYear ? 0.01f : 2)) Tell(chosen);
            rest += dt;
            bool ground = LandOf(FrontierPicks.Hovered) >= 0;
            if (!restUsed && ground && what == null && rest > 0.4f && rest < 2 && !driving && !quiet)
            {
                restUsed = true;
                Rest(at);
            }

            if (quiet || chosen >= 0 || FrontierState.Picked != null || idle < (seenOne ? IdleSeconds : FirstSeconds)) return;
            int world = (int)(FrontierLand.Hash((int)(FlowClock.Seconds * 7), 3, 5u) * future.Worlds);
            Pack(world, null, SolidSeconds);
        }

        /// <summary>Whether a world has packed solid since the start: then the field need not show at once that it can.</summary>
        bool seenOne;

        float watchedYear, watchedSea;
        Vector3 watched;

        /// <summary>Where a world nobody pointed at is named: on the open water south of India, or in front of where the camera looks.</summary>
        static Vector3 Caption()
        {
            float d = FrontierRoot.Distance;
            Vector3 f = FrontierRoot.Focus;
            // from afar: the water south of the lands; on a tall screen, looked at from the south-west, that under their lower right
            Vector3 water = ScreenLayout.IsPortrait ? new Vector3(-2.5f, 0, -3.45f) : new Vector3(1.5f, 0, -3.0f);
            return FrontierRoot.ToWorld(d > 6 ? water : new Vector3(f.x, Mathf.Max(0, f.y), f.z - 0.32f * d));
        }

        // ---------------------------------------------------------------- every frame

        /// <summary>How loose the ground is in a year: solid today, about two thirds open in 2050.</summary>
        static float LooseIn(float year) => year <= FrontierState.Today ? 0 : 0.7f * Mathf.Pow((year - FrontierState.Today) / 24, 0.8f);

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (future == null || farField == null || !FrontierRoot.Ready || FrontierRoot.Away) return;
            float dt = GraphTime.Delta, year = FrontierRoot.Year;
            bool on = FrontierState.Lens == Lens.Future;
            DriveYear(dt);
            FrontierState.Ease(ref shown, on, 0, 1.4f);
            if (on) Watch(rig, dt);

            if (chosen >= 0 && (chosenLeft -= dt) <= 0) chosen = -1;
            packed = Mathf.MoveTowards(packed, chosen >= 0 ? 1 : 0, dt * (chosen >= 0 ? 1.8f : 0.9f));
            whatShown = Mathf.MoveTowards(whatShown, what != null ? 1 : 0, dt * 1.6f);
            asked += dt;
            float pack = Mathf.SmoothStep(0, 1, packed);
            FrontierGroundLayer.Loose = LooseIn(year) * (1 - pack);
            Unpacked = 1 - pack;
            World = on ? chosen : -1;

            bool any = shown > 0;
            if (any) Worlds(year, dt);
            bool shifted = Ground(dt, year);
            if (shifted) Shader.SetGlobalTexture(CurveId, ground);

            float d = FrontierRoot.Distance, open = Mathf.Clamp01((year - FrontierState.Today) / 1.5f) * shown;
            if (any)
            {
                // what is expected steps back, so that what may be can be seen: fewer grains of ground, fainter lights of people
                float away = open * (1 - pack), afar = Range(d, 2, 7), late = Mathf.Clamp01((year - FrontierState.Today) / 24);
                bodyLight = Mathf.Lerp(1, Mathf.Lerp(BodyClose, BodyAfar, afar), away);
                Vector4 show = Shader.GetGlobalVector(ShowId), crowd = Shader.GetGlobalVector(CrowdId);
                show.y = Mathf.Lerp(1, Mathf.Lerp(0.18f, 0.10f, afar), away);
                show.z = Mathf.Lerp(show.z, Mathf.Lerp(0.56f + 0.16f * late, 0.78f + 0.2f * late, afar), away);
                crowd.z *= Mathf.Lerp(1, Mathf.Lerp(0.22f, 0.12f, afar), away);
                Shader.SetGlobalVector(ShowId, show);
                Shader.SetGlobalVector(CrowdId, crowd);
                Shader.SetGlobalVector(FieldId, new Vector4(future.Worlds, pack, asked, Mathf.Max(0.8f, rig.Cam.pixelHeight / 1080f)));
                Shader.SetGlobalFloat(MakeUpId, 1 / bodyLight);
            }

            Light();
            Field(d, open, dt);
            Knots(rig, d, open, dt);
            Company(on, d, dt);
            Coast(open * (1 - pack), year, dt);
            Labels(ctx.Labels, d, open, year);
        }

        /// <summary>The worlds in the year shown, against the ground as it is drawn.</summary>
        void Worlds(float year, float dt)
        {
            if (year != shownYear || stale)
            {
                shownYear = year;
                stale = true;
                future.Show(year, what ?? (whatShown > 0 ? whatWas : null), start, lows, owns, folk);
                float t = Mathf.Max(0.5f, year - future.First);
                for (int z = 0; z < Zones; z++)
                {
                    FrontierFutures.LandFacts f = future.Facts[z];
                    float wide = 0.4343f * Mathf.Sqrt(f.shake * f.shake * t + f.drift * f.drift * t * t);
                    Vector4 sum = default, square = default;
                    for (int w = 0; w < future.Worlds; w++)
                    {
                        int i = w * Zones + z;
                        float x = lows[i] / wide;
                        likely[i] = 0.4f + 0.75f * Mathf.Exp(-0.5f * x * x);
                        sum.x += lows[i];
                        sum.z += owns[i];
                        square.x += lows[i] * lows[i];
                        square.z += owns[i] * owns[i];
                    }

                    sum /= future.Worlds;
                    spread[z] = new Vector4(sum.x, Mathf.Sqrt(Mathf.Max(0, square.x / future.Worlds - sum.x * sum.x)), sum.z, Mathf.Sqrt(Mathf.Max(0, square.z / future.Worlds - sum.z * sum.z)));
                }
            }

            if (!stale && !moving && whatShown == whatWasShown) return;
            whatWasShown = whatShown;
            FrontierFutures.Event e = what ?? whatWas;
            // the worlds where it happened take over the light of those that fade
            float forward = e == null || whatShown <= 0 ? 1 : Mathf.Clamp(0.8f * future.Worlds / Mathf.Max(1, future.Count(e.Index, Mathf.Max(year, start))), 1.2f, 3.2f);
            for (int w = 0; w < future.Worlds; w++)
            {
                float bright = e == null || whatShown <= 0 ? 1 : Mathf.Lerp(1, future.Happened(e.Index, w, Mathf.Max(year, start)) ? forward : 0.10f, whatShown);
                for (int z = 0; z < Zones; z++)
                {
                    int i = w * Zones + z;
                    texels[z * future.Worlds + w] = new Vector4(lows[i] - onLow[z], owns[i] - onOwn[z], folk[i], likely[i] * bright);
                }
            }

            for (int z = 0; z < Zones; z++)
            {
                texels[Zones * future.Worlds + z] = spread[z] - new Vector4(onLow[z], 0, onOwn[z], 0);
                bool hit = chosen < 0 && whatShown > 0;
                texels[(Zones + 1) * future.Worlds + z] = new Vector4(hit ? Mathf.Clamp(Mathf.Pow(10, 3 * (onOwn[z] - onLow[z])), 0.2f, 1.5f) : 1, hit ? onLow[z] : 0, hit ? onOwn[z] : 0, arrives[z]);
            }

            worlds.SetPixelData(texels, 0);
            worlds.Apply(false, false);
            Shader.SetGlobalTexture(WorldsId, worlds);
            stale = false;
        }

        float whatWasShown;
        bool moving;

        /// <summary>The ground glides to the one world chosen, or to what an event makes of it; true while it differs from the expected ground.</summary>
        bool Ground(float dt, float year)
        {
            float glide = 1 - Mathf.Exp(-(chosen >= 0 ? 6 : 2.6f) * dt), most = 0, change = 0;
            for (int z = 0; z < Zones; z++)
            {
                float lo = 0, ow = 0;
                if (chosen >= 0)
                {
                    lo = lows[chosen * Zones + z];
                    ow = owns[chosen * Zones + z];
                }
                else if (what != null && asked > arrives[z]) future.Effect(what, start, year, z, out lo, out ow);

                float a = (lo - onLow[z]) * glide, b = (ow - onOwn[z]) * glide;
                onLow[z] += a;
                onOwn[z] += b;
                land.Shift[z] = new Vector2(onLow[z], onOwn[z]); // names, picks and the camera stand on the same ground
                change = Mathf.Max(change, Mathf.Max(Mathf.Abs(a), Mathf.Abs(b)));
                most = Mathf.Max(most, Mathf.Max(Mathf.Abs(onLow[z]), Mathf.Abs(onOwn[z])));
            }

            moving = change > 2e-5f;
            if (most < 3e-4f)
            {
                for (int z = 0; z < Zones; z++) land.Shift[z] = default;
                return false;
            }

            if (!moving && groundYear == land.Year) return true;
            if (groundYear != land.Year) Expected();
            const float ln10 = 2.302585f;
            for (int z = 0; z < Zones; z++)
            {
                float flat = Mathf.Exp(ln10 * onLow[z]), more = onOwn[z] - onLow[z];
                for (int i = 0; i < CurveTexels; i++)
                {
                    int k = z * CurveTexels + i;
                    float s = rested[k], h = high[k];
                    if (s > Straight)
                    {
                        curve[k] = s + onLow[z] + more * h;
                        continue;
                    }

                    float x = owned[k] * (h > 0 ? Mathf.Exp(ln10 * (onLow[z] + more * h)) : flat);
                    curve[k] = x >= 0 ? Mathf.Log(1 + x) / ln10 : -Mathf.Log(1 - x) / ln10;
                }
            }

            ground.SetPixelData(curve, 0);
            ground.Apply(false, false);
            return true;
        }

        /// <summary>Steps above which a factor on what people own is the same as so much more height (it is off by a thousandth of a step).</summary>
        const float Straight = 2.5f;

        /// <summary>The expected ground in the year shown: <see cref="FrontierLand.Steps"/> at every texel, which runs straight between the knots of a land's curve.</summary>
        void Expected()
        {
            groundYear = land.Year;
            for (int z = 0; z < Zones; z++)
            {
                double[] knots = land.Zones[z].curve;
                double income = land.Income(z, groundYear);
                float per = (knots.Length - 1f) / (CurveTexels - 1), a = FrontierLaw.Money(knots[0] * income), b = FrontierLaw.Money(knots[1] * income);
                for (int i = 0, at = 0; i < CurveTexels; i++)
                {
                    for (; i * per >= at + 1 && at < knots.Length - 2; at++) (a, b) = (b, FrontierLaw.Money(knots[at + 2] * income));
                    int k = z * CurveTexels + i;
                    float s = rested[k] = a + (b - a) * (i * per - at);
                    high[k] = s > 2 ? High(s) : 0;
                    owned[k] = s > Straight ? 0 : (float)(FrontierLaw.Dollars(s) / FrontierLaw.Unit);
                }
            }
        }

        bool dimmed;

        /// <summary>The land an event reaches flashes; then its light goes down as people own less, or up as they own more.</summary>
        void Light()
        {
            bool any = shown > 0;
            if (!any && !dimmed) return;
            float body = any ? bodyLight : 1;
            for (int z = 0; z < Zones; z++)
            {
                float light = 1;
                if (whatShown > 0 && chosen < 0)
                {
                    float since = asked - arrives[z], flash = what != null && since > 0 && Mathf.Abs(onLow[z]) > 0.002f ? 1.1f * Mathf.Exp(-1.8f * since) * Mathf.Clamp01(8 * since) : 0;
                    light = Mathf.Lerp(1, Mathf.Clamp(Mathf.Pow(10, 3 * onLow[z]), 0.2f, 1.5f) + flash, shown);
                }

                FrontierGroundLayer.Dim(this, z, body * light);
            }

            dimmed = any;
        }

        /// <summary>Three ranges, one field: the whole world, one or two lands close by, and a lattice round the focus among the cities.</summary>
        void Field(float d, float open, float dt)
        {
            float far = open * Range(d, 0.8f, 1.8f), land1 = open * Range(d, 0.24f, 0.5f) * Range(d, 5.2f, 3.6f), near = open * Range(d, 0.95f, 0.5f) * Range(d, 0.012f, 0.05f);
            nearRenderer.enabled = near > 0.003f;
            Own(d, land1, dt);
            // the closer, the fewer grains stand on a spot, and the brighter each is
            if (far > 0.003f) farField.SetFloat(AlphaId, far * Mathf.Lerp(0.85f, 1.3f, Mathf.InverseLerp(9, 2.6f, d)));
            bool moved = boundsVersion != FrontierRoot.Version;
            boundsVersion = FrontierRoot.Version;
            for (int t = 0; t < farRenderers.Length; t++)
            {
                MeshRenderer r = farRenderers[t];
                if (r == null) continue;
                if (moved)
                {
                    Vector2 c = land.Centre(t);
                    float side = 2.1f * land.Tiles[t].half * land.Grow(t);
                    r.localBounds = new Bounds(new Vector3(c.x, 0.5f, c.y), new Vector3(side, 2, side));
                }

                r.enabled = far > 0.003f && Mine(t, land1) < 0.997f;
            }

            if (!nearRenderer.enabled) return;
            nearField.SetFloat(AlphaId, near * 0.7f);
            int tile = FrontierRoot.FocusTile;
            nearField.SetFloat(FocusId, tile);
            // the finest cells stand four to eight pixels apart; as they part, the next finer ones light up and the coarsest go out
            float wish = Mathf.Log(4 * Mathf.Max(0.8f, GraphRoot.Instance.Rig.Cam.pixelHeight / 1080f) * d / FrontierRoot.PixelsAtOne, 2) + 24;
            int level = Mathf.CeilToInt(wish);
            float along = level - wish, cell = Mathf.Pow(2, level - 24);
            Vector2 focus = new Vector2(FrontierRoot.Focus.x, FrontierRoot.Focus.z) - land.Centre(tile);
            int half = Mathf.RoundToInt(NearHalf * Mathf.Sqrt(share));
            nearField.SetVector(LatticeId, new Vector4(cell, half, along, 1 - along));
            nearField.SetVector(OriginId, new Vector4(Mathf.Floor(focus.x / cell), Mathf.Floor(focus.y / cell), level, 0));
        }

        int boundsVersion = -1;

        /// <summary>How far a tile's own grains have come up.</summary>
        float Mine(int tile, float show) => own[0].Tile == tile ? own[0].Shown * show / Mathf.Max(shown, 0.01f) : own[1].Tile == tile ? own[1].Shown * show / Mathf.Max(shown, 0.01f) : 0;

        /// <summary>0 to 1 as the camera's distance goes from one value to another, evenly to the eye.</summary>
        static float Range(float d, float from, float to) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Log(from), Mathf.Log(to), Mathf.Log(d)));

        /// <summary>The land under the camera and the one across the water get grains of their own.</summary>
        void Own(float d, float show, float dt)
        {
            int first = -1, second = -1;
            if (show > 0)
            {
                first = FrontierRoot.FocusTile;
                second = land.NeighbourTile(new Vector2(FrontierRoot.Focus.x, FrontierRoot.Focus.z), first, 0.9f * d);
            }

            bool busy = own[0].Work != null || own[1].Work != null;
            for (int i = 0; i < 2; i++)
            {
                OwnLand o = own[i], other = own[1 - i];
                if (o.Work != null && o.Work.IsCompleted)
                {
                    if (o.Work.IsFaulted) Debug.LogException(o.Work.Exception);
                    o.Work = null;
                    o.Mesh.SetVertexBufferData(o.Grains, 0, 0, o.Grains.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
                    o.Tile = o.Next;
                    o.Material.SetFloat(FocusId, o.Tile);
                    busy = other.Work != null;
                }

                bool wanted = o.Tile >= 0 && (o.Tile == first || o.Tile == second);
                o.Shown = Mathf.MoveTowards(o.Shown, wanted ? 1 : 0, 3 * dt);
                if (!wanted && !busy && o.Shown <= 0)
                {
                    int next = first >= 0 && first != other.Tile && first != other.Next ? first : second >= 0 && second != other.Tile && second != other.Next ? second : -1;
                    if (next >= 0)
                    {
                        o.Next = next;
                        OwnLand mine = o;
                        o.Work = System.Threading.Tasks.Task.Run(() => SowOwn(mine));
                        busy = true;
                    }
                }

                float up = o.Shown * show;
                o.Renderer.enabled = o.Tile >= 0 && up > 0.003f;
                if (!o.Renderer.enabled) continue;
                o.Material.SetFloat(AlphaId, up * 0.6f);
                // as many as stand about three pixels apart on the land's own ground
                float side = 2 * land.Tiles[o.Tile].half * land.Grow(o.Tile) * FrontierRoot.PixelsAtOne / d;
                o.Material.SetVector(LatticeId, new Vector4(0.06f + 0.2f * side * side / (10 * OwnGrains * share), 0, 0, 0));
            }

            Shader.SetGlobalVector(OwnId, new Vector4(own[0].Tile, own[1].Tile, Mine(own[0].Tile, show), Mine(own[1].Tile, show)));
        }

        // whether an event still stands somewhere, also while it goes out
        bool stands = true;

        void Knots(CameraRig rig, float d, float open, float dt)
        {
            if (open <= 0 && !stands) return;
            float gone = Mathf.Clamp01(1 - 3 * FrontierRoot.True) * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.05f, 0.25f, d));
            bool any = stands = false;
            for (int i = 0; i < future.Events.Count; i++)
            {
                FrontierFutures.Event e = future.Events[i];
                bool here = open > 0 && e.Stands(FrontierRoot.Year) && FrontierRoot.Year > FrontierState.Today + 0.4f;
                standing[i] = Mathf.MoveTowards(standing[i], here ? 1 : 0, dt * 1.5f);
                stands |= standing[i] > 0;
                float light = standing[i] * open * gone * (1 - 0.6f * packed);
                if (what != null && what != e) light *= 1 - 0.72f * whatShown;
                if (what == e) light *= 1 + 0.5f * whatShown;
                any |= light > 0.003f;
                Vector2 m = land.Scaled(e.tile, e.u, e.v);
                Vector3 foot = land.Point(e.tile, m);
                foot.y = Mathf.Max(foot.y, 0);
                float r = 0.046f * Mathf.Pow(d, 0.64f), up = Mathf.Min(e.up * FrontierLaw.StepHeight * land.Lift, 0.42f * d);
                Vector3 at = foot + new Vector3(0, Mathf.Max(up - foot.y, 2 * r), 0);
                knotAt[i] = at;
                float beside = r * FrontierRoot.PixelsAtOne / (d * LabelSystem.UiScale);
                eventLabels[i].PixelOffset = e.above ? new Vector2(-12, beside + 30) : new Vector2(10 + beside, 0);
                at.y += 0.06f * r * Mathf.Sin((float)(FlowClock.Seconds * 0.6 + i * 2.1));
                float sure = e.sure ? 1 : Mathf.Clamp01(e.odds * 8);
                Color c = e.Light;
                knot[i] = new Vector4(at.x, at.y, at.z, r);
                knotLook[i] = new Vector4(c.r, c.g, c.b, light * Mathf.Lerp(0.55f, 1.05f, sure));
                knotFoot[i] = new Vector4(foot.x, foot.y, foot.z, sure);
                eventPicks[i].Steps = at.y / (FrontierLaw.StepHeight * land.Lift);
            }

            knotRenderer.enabled = any;
            if (any)
            {
                Shader.SetGlobalVectorArray(KnotId, knot);
                Shader.SetGlobalVectorArray(KnotLookId, knotLook);
                Shader.SetGlobalVectorArray(KnotFootId, knotFoot);
            }

            bool runs = any && whatShown > 0.003f && whatWas != null;
            laneRenderer.enabled = runs;
            if (!runs) return;
            Vector4 source = knot[whatWas.Index];
            for (int i = 0; i < lanesUsed; i++)
            {
                laneFrom[i] = new Vector4(source.x, source.y, source.z, 0);
                if (laneVia[i] < 0) continue;
                // the second wave leaves from the land that was hit first
                int z = laneVia[i];
                Vector3 p = land.Point(heartTile[z], land.Scaled(heartTile[z], heart[z].x, heart[z].y));
                laneFrom[i] = new Vector4(p.x, p.y + 0.02f, p.z, SecondWave);
            }

            Color tint = whatWas.Light;
            lanes.SetFloat(AlphaId, whatShown * open);
            Shader.SetGlobalVectorArray(LaneFromId, laneFrom);
            Shader.SetGlobalVectorArray(LaneToId, laneTo);
            Shader.SetGlobalVector(LaneLookId, new Vector4(tint.r, tint.g, tint.b, lanesUsed));
        }

        void Company(bool on, float d, float dt)
        {
            // the sizes round a body are ten years ahead: while the card says what was locked for one, three and five, they stay away
            bodyShown = Mathf.MoveTowards(bodyShown, on && body != null && !Laws.ComingLayer.Claims(FrontierState.Picked) ? 1 : 0, dt * 1.5f);
            shellRenderer.enabled = bodyShown > 0.003f && body != null;
            if (!shellRenderer.enabled) return;
            float steps = FrontierLaw.Money(body.value * 1e9);
            Vector2 m = land.Scaled(body.tile, body.bu, body.bv);
            Vector3 at = land.PointAt(body.tile, m, steps);
            // a body has the volume of a ball three quarters as wide as its circle in the plan (FrontierCompanyBody)
            Shader.SetGlobalVector(BodyId, new Vector4(at.x, at.y, at.z, 0.76f * body.r));
            Vector3 works = FrontierTiers.Now.Company(body.id);
            Shader.SetGlobalVector(BodyLookId, new Vector4(steps, Mathf.Max(0, land.Point(body.tile, m).y), works.x, works.x + works.y));
            Shader.SetGlobalVectorArray(SizeId, sizes);
            shell.SetFloat(AlphaId, bodyShown);
        }

        // ---------------------------------------------------------------- the second coast

        Mesh coastMesh;
        System.Threading.Tasks.Task coastWork;
        int coastZone = -1, coastNext = -1;
        float coastShown, coastYear, coastSea;

        // what each world does to the land asked about, and the rank its shore runs at
        readonly float[] coastLow = new float[200], coastOwn = new float[200], coastRank = new float[200];

        // a tile's cells: 0 land or inland water, 1 open sea in a poor world, 2 open sea in a rich world too; and those still to look round
        byte[] water;
        int[] flow;

        /// <summary>
        /// The land picked shows where its shore may run: with the sea raised, the two shores between which those of eight worlds in ten
        /// lie, and the ground between them; with the sea down, its outline in every world, which is how many people live there.
        /// </summary>
        void Coast(float open, float year, float dt)
        {
            Pick pick = FrontierState.Picked;
            int zone = shown > 0 && pick != null && pick.Kind == "zone" ? pick.Zone : -1;
            if (coastWork != null && coastWork.IsCompleted)
            {
                if (coastWork.IsFaulted) Debug.LogException(coastWork.Exception);
                coastWork = null;
                coastMesh.SetVertexBufferData(coastGrains, 0, 0, coastGrains.Length, 0, MeshUpdateFlags.DontRecalculateBounds | MeshUpdateFlags.DontValidateIndices);
                coastZone = coastNext;
            }

            coastShown = Mathf.MoveTowards(coastShown, zone >= 0 && zone == coastZone ? 1 : 0, 2 * dt);
            coastRenderer.enabled = coastShown * open > 0.003f;
            if (coastRenderer.enabled) coast.SetFloat(AlphaId, coastShown * open);
            float sea = FrontierRoot.Sea;
            if (zone < 0 || coastWork != null || zone != coastZone && coastShown > 0 || zone == coastZone && Mathf.Abs(year - coastYear) < 0.4f && Mathf.Abs(sea - coastSea) < 0.01f) return;
            coastNext = zone;
            coastYear = year;
            coastSea = sea;
            for (int w = 0; w < future.Worlds; w++)
            {
                coastLow[w] = lows[w * Zones + zone];
                coastOwn[w] = owns[w * Zones + zone];
            }

            coastWork = System.Threading.Tasks.Task.Run(() => SowCoast(zone, sea));
        }

        void SowCoast(int zone, float sea)
        {
            int n = land.Size, count = coastGrains.Length / 3, made = 0;
            bool raised = sea > 0.05f;
            float rich = 0, poor = 0;
            if (raised)
            {
                for (int w = 0; w < future.Worlds; w++) coastRank[w] = Shore(zone, sea, coastLow[w], coastOwn[w]);
                Array.Sort(coastRank);
                rich = coastRank[future.Worlds / 10];
                poor = coastRank[future.Worlds - 1 - future.Worlds / 10];
                water ??= new byte[n * n];
                flow ??= new int[n * n];
            }

            // counted first; then the shores share seven grains in ten and the ground between them the rest
            float shores = 0, between = 0, perShore = 0, perBetween = 0, due = 0.5f, sum = 0;
            for (int pass = 0; pass < 2; pass++)
            {
                foreach (int tile in land.Zones[zone].Tiles)
                {
                    FrontierLand.Tile t = land.Tiles[tile];
                    float cell = 2 * t.half / n;
                    int o = tile * n * n;
                    if (raised)
                    {
                        Array.Clear(water, 0, water.Length);
                        Flood(o, poor, 1);
                        Flood(o, rich, 2);
                    }

                    for (int y = 0; y < n - 1; y++)
                    {
                        for (int x = 0; x < n - 1; x++)
                        {
                            int k = y * n + x;
                            if (raised && water[k] == 1)
                            {
                                between++;
                                for (sum += perBetween; sum >= due && made < count; due++)
                                {
                                    Set(x - 0.5f + FrontierLand.Hash(made, 3, 98u), y - 0.5f + FrontierLand.Hash(made, 4, 98u), 0, 1);
                                }
                            }

                            Vector2 a = land.Field[o + k];
                            for (int up = 0; up < 2; up++)
                            {
                                int next = k + (up == 0 ? 1 : n);
                                Vector2 b = land.Field[o + next];
                                bool edge = a.y > 0 != b.y > 0;
                                int lines = !raised ? edge ? 1 : 0 : (water[k] > 0 != water[next] > 0 ? 1 : 0) + (water[k] == 2 != (water[next] == 2) ? 1 : 0);
                                if (lines == 0) continue;
                                shores += lines;
                                for (sum += perShore * lines; sum >= due && made < count; due++)
                                {
                                    float rank = !raised ? 0 : lines == 2 ? FrontierLand.Hash(made, 5, 98u) < 0.5f ? rich : poor : water[k] + water[next] == 1 ? poor : rich;
                                    float f = edge ? a.y / (a.y - b.y) : a.x != b.x ? Mathf.Clamp01((rank - a.x) / (b.x - a.x)) : 0.5f, side = FrontierLand.Hash(made, 1, 98u) - 0.5f;
                                    // with the sea down each world has its share of the outline
                                    Set(x + (up == 0 ? f : side), y + (up == 0 ? side : f), raised ? 0 : made % future.Worlds, 0);
                                }
                            }
                        }
                    }

                    void Set(float x, float y, int world, float inside)
                    {
                        Put(coastGrains, made, new Vector4((x + 0.5f) * cell - t.half, (y + 0.5f) * cell - t.half, tile, world), FrontierLand.Hash(made, 2, 99u), inside);
                        made++;
                    }
                }

                perBetween = Mathf.Min(0.3f * count / Mathf.Max(1, between), 0.6f);
                perShore = (count - perBetween * between) / Mathf.Max(1, shores);
                sum = 0;
            }

            for (; made < count; made++) Put(coastGrains, made, new Vector4(0, 0, 0, -1));
        }

        /// <summary>The open sea of one world: what lies below a rank and joins the sea round the land. Inland waters stay out of it.</summary>
        void Flood(int o, float rank, byte mark)
        {
            int n = land.Size, left = 0;
            for (int i = 0; i < n; i++)
            {
                Enter(i);
                Enter((n - 1) * n + i);
                Enter(i * n);
                Enter(i * n + n - 1);
            }

            while (left > 0)
            {
                int k = flow[--left], x = k % n;
                if (x > 0) Enter(k - 1);
                if (x < n - 1) Enter(k + 1);
                if (k >= n) Enter(k - n);
                if (k < n * (n - 1)) Enter(k + n);
            }

            void Enter(int k)
            {
                Vector2 f = land.Field[o + k];
                if (water[k] == mark || f.y > 0 && f.x >= rank) return;
                water[k] = mark;
                flow[left++] = k;
            }
        }

        /// <summary>The rank whose ground a world lifts or lowers to the sea; past the end where the whole land would be below it.</summary>
        float Shore(int zone, float sea, float low, float own)
        {
            float a = 0, b = FrontierLand.RankEnd;
            for (int i = 0; i < 16; i++)
            {
                float middle = 0.5f * (a + b), s = land.Steps(zone, FrontierLaw.GroundRank(middle));
                if (FrontierLaw.Money(FrontierLaw.Dollars(s) * Mathf.Pow(10, Mathf.Lerp(low, own, High(s)))) < sea) a = middle;
                else b = middle;
            }

            return b;
        }

        static int LandOf(Pick p) => p != null && p.Kind == "zone" ? p.Zone : -1;

        static float High(float steps) => FrontierLand.Owning(steps);

        // ---------------------------------------------------------------- words

        void Labels(LabelSystem labels, float d, float open, float year)
        {
            bool changed = false;
            bool words = open > 0.6f && FrontierRoot.Presence > 0.6f && FrontierMode.Now == Mode.Where;
            for (int i = 0; i < future.Events.Count; i++)
            {
                // one asked about has its card and its ring: the lands round it need the room
                bool show = words && standing[i] > 0.5f && d > 0.12f && packed < 0.3f && FrontierRoot.True < 0.2f && what == null;
                changed |= Move(eventLabels[i], show, FrontierRoot.ToWorld(knotAt[i]));
            }

            int by = Mathf.RoundToInt(year);
            float least = what != null ? Says(year, d >= 5) : 0;
            // the land in the middle says how open its future is, and any other when it is asked; with the sea raised the names say enough
            int picked = LandOf(FrontierState.Picked), pointed = LandOf(FrontierPicks.Hovered), here = d < 5 && FrontierRoot.Sea <= 0.03f ? land.Tiles[FrontierRoot.FocusTile].Zone : -1;
            // where the card says what was locked for the picked state, this app's own guess of its incomes does not stand beside it
            int claimed = FrontierState.Picked?.Kind == "zone" && Laws.ComingLayer.Claims(FrontierState.Picked) ? picked : -1;
            for (int z = 0; z < Zones; z++)
            {
                // under its name, where that stands; a land nobody names is named here
                LabelSpec name = names[z];
                bool show = words && packed < 0.3f && (name != null ? nameStands[z] && nameKnown[z] : d > 0.4f);
                int key = by;
                if (what != null)
                {
                    show &= asked > arrives[z] + 0.4f && Mathf.Abs(say[z]) > least;
                    key = sayKey[z];
                }
                else show &= (z == here || z == picked || z == pointed) && z != claimed;

                if (show && landText[z] != key)
                {
                    landText[z] = key;
                    labels.SetText(landLabels[z], (name != null ? "" : land.Zones[z].name + "\n") + (what == null ? Span(z, by) : Said(key)));
                    changed = true;
                }

                if (!show && landLabels[z].Hidden) continue;
                Vector2 off = name != null ? under[z] : Vector2.zero;
                changed |= landLabels[z].PixelOffset != off;
                landLabels[z].PixelOffset = off;
                changed |= Move(landLabels[z], show, name != null ? name.Data : FrontierRoot.ToWorld(land.Point(heartTile[z], land.Scaled(heartTile[z], heart[z].x, heart[z].y))));
            }

            // named where the pointer rests, over it; by itself on open water
            oneLabel.PixelOffset = new Vector2(0, asCaption ? 0 : 46);
            changed |= Move(oneLabel, words && packed > 0.35f && chosen >= 0, asCaption ? Caption() : onePlace);
            if (changed) labels.MarkDirty();
            Shades(labels);
        }

        // ---------------------------------------------------------------- a calm shade under the words

        readonly Dictionary<LabelSpec, int> wordOf = new Dictionary<LabelSpec, int>(), nameOf = new Dictionary<LabelSpec, int>();

        // the label that names each land, whether it stands, where its foot is from its point, and where that point was a frame ago
        readonly LabelSpec[] names = new LabelSpec[Zones];
        readonly bool[] nameStands = new bool[Zones], nameKnown = new bool[Zones];
        readonly Vector2[] under = new Vector2[Zones];
        readonly Vector3[] nameAt = new Vector3[Zones];

        /// <summary>How wide each word was when it last stood (screen px).</summary>
        readonly float[] wide = new float[MaxWords];
        readonly List<(LabelSpec spec, Rect letters, float em)> standsNow = new List<(LabelSpec, Rect, float)>(160);
        readonly Vector4[] said = new Vector4[MaxWords], saidBox = new Vector4[MaxWords];
        readonly float[] saidShown = new float[MaxWords];
        readonly bool[] saidStands = new bool[MaxWords];

        /// <summary>
        /// Lays a dark, soft-edged shade under each word of this lens, where the label system put it: grain shines, and words must be
        /// read over it (as FrontierNamesLayer does for the names).
        /// </summary>
        void Shades(LabelSystem labels)
        {
            Camera cam = GraphRoot.Instance.Rig.Cam;
            Array.Clear(saidStands, 0, MaxWords);
            Array.Clear(nameStands, 0, Zones);
            if (shown > 0)
            {
                standsNow.Clear();
                labels.Shown(standsNow);
                float ui = LabelSystem.UiScale, w = 2f / cam.pixelWidth, h = 2f / cam.pixelHeight;
                foreach ((LabelSpec spec, Rect letters, float em) in standsNow)
                {
                    if (!wordOf.TryGetValue(spec, out int i))
                    {
                        Under(labels, cam, spec, letters, em, ui);
                        continue;
                    }

                    if (spec.Hidden) continue;
                    wide[i] = letters.width;
                    Vector3 p = cam.WorldToScreenPoint(spec.Data);
                    if (p.z <= 0) continue;
                    Vector3 at = FrontierRoot.ToFrontier(spec.Data);
                    saidStands[i] = true;
                    said[i] = new Vector4(at.x, at.y, at.z, 0);
                    saidBox[i] = new Vector4((0.5f * letters.width + 24 * ui) * w, (0.5f * letters.height + 14 * ui) * h, (letters.center.x - p.x) * w, (letters.center.y - p.y) * h);
                }

            }

            bool any = false;
            float step = 5 * GraphTime.Delta;
            for (int i = 0; i < MaxWords; i++)
            {
                saidShown[i] = Mathf.MoveTowards(saidShown[i], saidStands[i] ? 1 : 0, step);
                said[i].w = (i == wordOf[oneLabel] && !asCaption ? 0.95f : 0.85f) * saidShown[i];
                any |= saidShown[i] > 0;
            }

            shadeRenderer.enabled = any;
            if (!any) return;
            Shader.SetGlobalVectorArray(SaidId, said);
            Shader.SetGlobalVectorArray(SaidBoxId, saidBox);
        }

        /// <summary>
        /// When a label names a land: where the line under it goes, clear of the name and of the room the label system keeps round
        /// both. Taken while the camera hardly moves, since the label was placed a frame ago.
        /// </summary>
        void Under(LabelSystem labels, Camera cam, LabelSpec spec, Rect letters, float em, float ui)
        {
            if (nameOf.Count > 1000) nameOf.Clear();
            if (!nameOf.TryGetValue(spec, out int z)) nameOf[spec] = z = Named(spec);
            if (z < 0 || spec.Hidden) return;
            if (names[z] != spec)
            {
                names[z] = spec;
                landLabels[z].Align = spec.Align;
                landText[z] = int.MinValue;
                nameKnown[z] = false;
            }

            nameStands[z] = true;
            Vector3 p = cam.WorldToScreenPoint(spec.Data);
            bool still = (p - nameAt[z]).sqrMagnitude < 0.1f;
            nameAt[z] = p;
            if (!still || p.z <= 0) return;
            // the letters' box is two pixels inside the letters, and these end 0.225 em inside their line
            float x = spec.Align == TMPro.TextAlignmentOptions.Left ? letters.xMin - 2 * ui : spec.Align == TMPro.TextAlignmentOptions.Right ? letters.xMax + 2 * ui : letters.center.x;
            float foot = letters.yMin - 0.225f * em - 2 * ui - 2 * labels.Padding - 1;
            // beside the pointer the app writes what it is over, if that has no card yet: the line goes under it
            Pick over = FrontierPicks.Hovered;
            if (over != null && (LandOf(over) < 0 || LandOf(over) != LandOf(FrontierState.Picked)))
            {
                float line = wide[wordOf[landLabels[z]]];
                if (line <= 0) line = 200 * ui;
                float left = spec.Align == TMPro.TextAlignmentOptions.Left ? x : spec.Align == TMPro.TextAlignmentOptions.Right ? x - line : x - 0.5f * line;
                Vector2 tip = PointerInput.Position;
                bool beside = left < tip.x + (30 + 8.5f * (over.Name?.Length ?? 0)) * ui && left + line > tip.x + 8 * ui;
                if (beside && foot > tip.y - 12 * ui && foot - 1.15f * SayPx * ui < tip.y + 18 * ui) foot = tip.y - 12 * ui;
            }

            Vector2 to = new Vector2(Mathf.Round(x - p.x), Mathf.Round(foot - p.y)) / ui - new Vector2(0, 0.575f * SayPx);
            nameKnown[z] = true;
            if ((to - under[z]).sqrMagnitude > 1) under[z] = to;
        }

        /// <summary>The land a label names, or -1: its name alone, in one line or two, or with a number on a line of its own.</summary>
        int Named(LabelSpec spec)
        {
            if (spec.Role != LabelRole.Name || spec.Priority <= AfterLands || spec.Text == null) return -1;
            string text = System.Text.RegularExpressions.Regex.Replace(spec.Text, "<[^>]*>", "");
            for (int z = 0; z < Zones; z++)
            {
                string name = land.Zones[z].name;
                int i = 0;
                while (i < name.Length && i < text.Length && (text[i] == name[i] || text[i] == '\n' && name[i] == ' ')) i++;
                if (i == name.Length && (i == text.Length || text[i] == '\n')) return z;
            }

            return -1;
        }

        // ---------------------------------------------------------------- what an event does to each land

        // what each land has to say about the event asked about, as a share or in millions of people, and the same as a key to its words
        readonly float[] say = new float[Zones], hits = new float[Zones];
        readonly int[] sayKey = new int[Zones];
        float saidYear = float.NaN, saidSea;
        FrontierFutures.Event saidOf;

        const int OfAll = 1_000_000, OfOwners = 2_000_000, OfPeople = 3_000_000;

        /// <summary>
        /// Weighs what the event does to each land: how much poorer its people are, or its owners where they lose most; with the sea
        /// raised, how many people cross the line it stands for. Returns the least worth a word, so that from afar seven at most speak.
        /// </summary>
        float Says(float year, bool afar)
        {
            bool line = FrontierState.Sea > 0.05f;
            if (what != saidOf || year != saidYear || FrontierState.Sea != saidSea)
            {
                saidOf = what;
                saidYear = year;
                saidSea = FrontierState.Sea;
                double dollars = FrontierLaw.Dollars(saidSea);
                float high = High(saidSea);
                for (int z = 0; z < Zones; z++)
                {
                    future.Effect(what, start, year, z, out float lo, out float ow);
                    if (line)
                    {
                        float before = land.RankOf(z, dollars), after = land.RankOf(z, dollars * Mathf.Pow(10, -Mathf.Lerp(lo, ow, high)));
                        say[z] = (float)(land.Population(z, year) / 1000 * (Mathf.Pow(10, -before) - Mathf.Pow(10, -after)));
                        sayKey[z] = OfPeople + Mathf.RoundToInt(say[z] * 10);
                    }
                    else
                    {
                        bool owners = Owners(lo, ow);
                        say[z] = owners ? ow : lo;
                        sayKey[z] = (owners ? OfOwners : OfAll) + Mathf.RoundToInt(20_000 * say[z]);
                    }

                    hits[z] = Mathf.Abs(say[z]);
                }

                Array.Sort(hits);
            }

            return Mathf.Max(line ? 0.8f : 0.008f, afar ? hits[Zones - 8] : 0);
        }

        /// <summary>Whether an event is mostly about those who live on what they own.</summary>
        static bool Owners(float low, float own) => Mathf.Abs(own) > 2.5f * Mathf.Abs(low);

        static string Said(int key)
        {
            if (key < OfAll + 500_000) return "≈" + FrontierFutures.Than((key - OfAll) / 20_000f, true);
            if (key < OfOwners + 500_000) return "owners ≈" + FrontierFutures.Than((key - OfOwners) / 20_000f, true);
            float millions = (key - OfPeople) / 10f, many = Mathf.Abs(millions);
            string n = Many(many < 10 || many >= 1000 ? many : many < 100 ? 5 * Mathf.Round(many / 5) : 10 * Mathf.Round(many / 10));
            return millions > 0 ? $"≈{n} fall below the line" : $"≈{n} rise above the line";
        }

        /// <summary>"253 million", "1.1 billion".</summary>
        static string Many(double millions) =>
            millions >= 1000 ? (millions / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " billion" : Math.Round(millions).ToString(CultureInfo.InvariantCulture) + " million";

        static bool Move(LabelSpec s, bool show, Vector3 at)
        {
            bool changed = s.Hidden == show;
            s.Hidden = !show;
            if (!show || (at - s.Data).sqrMagnitude < 1e-10f) return changed;
            s.Data = at;
            return true;
        }

        /// <summary>"≈0.9 to 1.7 times as rich by 2040": what eight worlds in ten hold.</summary>
        string Span(int zone, int year)
        {
            future.Range(land, zone, year, out float poor, out _, out float rich, out _);
            return string.Format(CultureInfo.InvariantCulture, "≈{0:0.0} to {1:0.0} times as rich by {2}", poor, rich, year);
        }

        // ---------------------------------------------------------------- cards

        /// <summary>The most words a card is shown with (FrontierCardPanel cuts the rest).</summary>
        const int CardWords = 60;

        /// <summary>Adds a row if the card can still be shown whole with it; rows are added in the order they matter.</summary>
        static void Row(Card card, string label, string value, float share = float.NaN, Color? color = null)
        {
            int words = Words(card.Title) + Words(card.Subtitle) + Words(card.Text) + Words(card.Source) + Words(label) + Words(value);
            foreach (CardRow r in card.Rows) words += Words(r.Label) + Words(r.Value);
            if (words <= CardWords) card.Row(label, value, share, color);
        }

        static int Words(string s)
        {
            int n = 0;
            for (int i = 0; s != null && i < s.Length; i++) if (!char.IsWhiteSpace(s[i]) && (i == 0 || char.IsWhiteSpace(s[i - 1]))) n++;
            return n;
        }

        Card EventCard(Pick pick)
        {
            if (!(pick.Data is FrontierFutures.Event e)) return null;
            float year = Mathf.Max(FrontierState.Year, future.First + 1);
            Card card = new Card { Title = e.name, Subtitle = e.sure ? "Almost certain" : "What if?", Text = e.line, Source = e.source, Accent = e.Color };
            if (!e.sure)
            {
                Row(card, "How often", e.chance, e.odds, e.Color);
                int n = future.Count(e.Index, year);
                Row(card, $"By {Mathf.RoundToInt(year)}", $"≈{n} of {future.Worlds} worlds", n / (float)future.Worlds, e.Color);
            }

            // what the lands themselves say of it in the year shown
            int hit = 0, best = 0;
            float least = 0, most = 0;
            bool hitOwners = false, bestOwners = false;
            for (int z = 0; z < Zones; z++)
            {
                future.Effect(e, what == e ? start : Mathf.RoundToInt(year), year, z, out float low, out float ow);
                bool owners = Owners(low, ow);
                float loss = owners && ow < 0 ? ow : low, gain = owners && ow > 0 ? ow : low;
                if (loss < least) (least, hit, hitOwners) = (loss, z, owners && ow < 0);
                if (gain > most) (most, best, bestOwners) = (gain, z, owners && ow > 0);
            }

            if (least < -0.004f) Row(card, "Hit hardest", $"{Who(hit, hitOwners)}, ≈{FrontierFutures.Than(least, true)}");
            if (e.fact != null) Row(card, e.fact[0], e.fact[1]);
            if (most > 0.008f) Row(card, "Gains most", $"{Who(best, bestOwners)}, ≈{FrontierFutures.Than(most, true)}");
            return card.Button("Let it go", () => FrontierState.Picked = null);
        }

        string Who(int zone, bool owners) => owners ? "Owners in " + future.Facts[zone].name : Start(future.Facts[zone].name);

        static string Start(string s) => char.ToUpperInvariant(s[0]) + s.Substring(1);

        Card LandCard(Pick pick)
        {
            if (pick.Zone < 0) return null;
            int z = pick.Zone, year = Mathf.RoundToInt(FrontierRoot.Year);
            FrontierLand.ZoneFacts f = land.Zones[z];
            FrontierFutures.LandFacts a = future.Facts[z];
            double now = f.gdpPerPerson * land.Income(z, FrontierState.Today);
            if (year <= FrontierState.Today)
            {
                Card past = new Card { Title = f.name, Subtitle = $"In {year}", Accent = FrontierLaw.People, Text = "Solid ground: this has happened. Move the year ahead to see it come loose.", Source = "Income: IMF." };
                double then = f.gdpPerPerson * land.Income(z, year);
                Row(past, "Income, a year each", FrontierLaw.Money(then, 2), (float)(then / Math.Max(then, now)), FrontierLaw.People);
                if (year < FrontierState.Today) Row(past, "Today", FrontierLaw.Money(now, 2), (float)(now / Math.Max(then, now)), FrontierLaw.Quiet);
                return past;
            }

            future.Range(land, z, year, out float poor, out _, out float rich, out int poorer);
            float k = Mathf.Clamp01((year - FrontierState.Today) / 24f), old = Mathf.Lerp(a.ages[4], a.ages2050[4], k), young = Mathf.Lerp(a.ages[0] + a.ages[1], a.ages2050[0] + a.ages2050[1], k);
            Card card = new Card
            {
                Title = f.name, Subtitle = $"What {year} may bring", Accent = FrontierLaw.People,
                Text = $"Eight worlds in ten lie between these. In {(poorer == 0 ? "none" : poorer.ToString(CultureInfo.InvariantCulture))} of {future.Worlds}, people earn less than today.",
                Source = "IMF to 2031, then assumed; spread: forecasts since 1950. Ages: UN."
            };
            Row(card, "Income in a poor world", "≈" + FrontierLaw.Money(now * poor, 2), poor / Mathf.Max(rich, 1), FrontierLaw.People);
            Row(card, "In a rich world", "≈" + FrontierLaw.Money(now * rich, 2), rich / Mathf.Max(rich, 1), FrontierLaw.People);
            Row(card, "Today", FrontierLaw.Money(now, 2), 1 / Mathf.Max(rich, 1), FrontierLaw.Quiet);
            Row(card, "65 and older", $"{Percent(a.ages[4])} to ≈{Percent(old)}", old, FrontierLaw.Quiet);
            Row(card, "Under 25", $"{Percent(a.ages[0] + a.ages[1])} to ≈{Percent(young)}", young, FrontierLaw.Quiet);
            return card;
        }

        static string Percent(float x) => Mathf.RoundToInt(100 * x) + "%";

        /// <summary>A hundred futures of a firm: as firms like it went (<see cref="ChainField"/>), or for one the field does not know as firms of its size and temper did.</summary>
        FrontierFutures.Sizes Futures(Pick pick, Body b, out bool counted)
        {
            ChainField field = ChainField.Now;
            ChainField.Fate fate = field?.FateOf(ChainLayer.NodeOfPick(pick));
            counted = fate != null;
            return counted ? FrontierFutures.Sizes.From(field, fate) : future.Of(b.value, Temper.From(b.temper));
        }

        Card CompanyCard(Pick pick)
        {
            if (pick.Name == null || !bodies.TryGetValue(pick.Name, out Body b)) return null;
            Temper temper = Temper.From(b.temper);
            FrontierFutures.Sizes s = Futures(pick, b, out bool counted);
            Color own = FrontierTiers.Color(FrontierTiers.Now.CompanyTier(b.id));
            Card card = new Card
            {
                Title = b.name, Subtitle = "In ten years", Accent = own,
                Text = counted ? $"Of 100 firms like this, ≈{s.Larger} are larger in ten years and ≈{s.Gone} are gone or bought." : $"Of 100 companies like this, ≈{s.Larger} are larger in ten years and ≈{s.Gone} are gone.",
                Source = counted ? "What became of 5,900 American firms, 2010 to 2025; larger by what stays there in a year." : "199 US companies, too few failures in it. That bold ones spread wider is assumed."
            };
            Row(card, "Worth today", FrontierLaw.Money(b.value * 1e9, 2));
            Row(card, "At least double", $"≈{s.Twice} of 100", s.Twice / 100f, own);
            Row(card, "Larger", $"≈{s.Larger} of 100", s.Larger / 100f, own);
            Row(card, "Less than half", $"≈{s.Half} of 100", s.Half / 100f, FrontierLaw.Quiet);
            Row(card, "Gone", $"≈{s.Gone} of 100", s.Gone / 100f, FrontierLaw.Quiet);
            if (!counted && temper.Words.Length > 0) Row(card, "Its temper", temper.Words);
            return card;
        }
    }
}
