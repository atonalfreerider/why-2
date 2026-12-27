using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Lines over the water that ride with the lands: each a row of one texture (x, z, half its width, its light), sampled evenly
    /// from end to end. A point of the water moves with the coasts around it, the nearest most.
    /// </summary>
    internal sealed class SeaRoads
    {
        public const int Samples = 256;

        /// <summary>Rows that follow the lands in one frame while a year goes by.</summary>
        const int RowsAFrame = 6;

        struct Along
        {
            public int A, B;
            public float T, Light;
        }

        readonly FrontierLand land;
        readonly List<Vector3> points = new List<Vector3>();      // x, z, half width at the 2025 layout
        readonly List<int> starts = new List<int>();
        readonly List<Along[]> rows = new List<Along[]>();
        readonly List<float> lengths = new List<float>();
        readonly List<Dictionary<int, float>> joints = new List<Dictionary<int, float>>();
        float[] weights, grown, off;                              // off: how far from every coast a point stays, below nothing in a canal
        Vector2[] centres, shifted;
        Vector3[] now;
        Vector4[] texels;
        Texture2D texture;
        int version = -1, next;                                   // next: the row that follows the lands next, past the last when all have

        public SeaRoads(FrontierLand land) => this.land = land;

        public int Rows => rows.Count;
        public Texture2D Texture => texture;

        /// <summary>World units from end to end of a row.</summary>
        public float Length(int row) => lengths[row];

        /// <summary>How far along a row, 0 to 1, the far end of a stretch lies (its number, counted from 1), or -1 when the row does not take it.</summary>
        public float Joint(int row, int stretch) => joints[row].TryGetValue(stretch, out float at) ? at / lengths[row] : -1;

        /// <summary>A stretch of water, as x, z, half width one after the other; its number counts from 1.</summary>
        public int Stretch(float[] v)
        {
            starts.Add(points.Count);
            for (int i = 0; i + 2 < v.Length; i += 3) points.Add(new Vector3(v[i], v[i + 1], v[i + 2]));
            return starts.Count;
        }

        /// <summary>A row over stretches (negative: backwards, 0: over the map's edge, where its light goes out and comes back).</summary>
        public int Row(IReadOnlyList<int> way, float ends = 0.07f, float edge = 0.55f)
        {
            List<int> p = new List<int>();
            List<int> gaps = new List<int>();
            Dictionary<int, int> stops = new Dictionary<int, int>();
            foreach (int w in way)
            {
                if (w == 0)
                {
                    gaps.Add(p.Count);
                    continue;
                }

                int k = Mathf.Abs(w) - 1, from = starts[k], to = (k + 1 < starts.Count ? starts[k + 1] : points.Count) - 1;
                bool joined = p.Count > 0 && !(gaps.Count > 0 && gaps[gaps.Count - 1] == p.Count);
                for (int i = w > 0 ? from : to; w > 0 ? i <= to : i >= from; i += w > 0 ? 1 : -1)
                {
                    if (!(joined && i == (w > 0 ? from : to))) p.Add(i);
                    if (i == to) stops[k + 1] = p.Count - 1;
                }
            }

            float[] at = new float[p.Count];
            for (int i = 1; i < p.Count; i++) at[i] = at[i - 1] + (gaps.Contains(i) ? 0 : Flat(points[p[i]] - points[p[i - 1]]).magnitude);
            float length = at[p.Count - 1];
            Along[] row = new Along[Samples];
            for (int s = 0, i = 0; s < Samples; s++)
            {
                float want = length * s / (Samples - 1);
                while (i < p.Count - 2 && at[i + 1] < want) i++;
                float side = at[i + 1] - at[i], light = Mathf.SmoothStep(0, 1, want / ends) * Mathf.SmoothStep(0, 1, (length - want) / ends);
                foreach (int g in gaps) light *= Mathf.SmoothStep(0, 1, (Mathf.Abs(want - at[g]) - 0.06f) / edge);
                row[s] = new Along { A = p[i], B = p[i + 1], T = side > 1e-6f ? (want - at[i]) / side : gaps.Contains(i + 1) && want > at[i] ? 1 : 0, Light = light };
            }

            Dictionary<int, float> joint = new Dictionary<int, float>();
            foreach (KeyValuePair<int, int> e in stops) joint[e.Key] = at[e.Value];
            joints.Add(joint);
            rows.Add(row);
            lengths.Add(length);
            return rows.Count - 1;
        }

        static Vector2 Flat(Vector3 p) => new Vector2(p.x, p.y);

        /// <summary>How much each point follows each land (worker thread, once all stretches are in).</summary>
        public void Anchor()
        {
            int n = land.Tiles.Count;
            weights = new float[points.Count * n];
            centres = new Vector2[n];
            shifted = new Vector2[n];
            grown = new float[n];
            now = new Vector3[points.Count];
            off = new float[points.Count];
            texels = new Vector4[rows.Count * Samples];
            for (int t = 0; t < n; t++) centres[t] = land.Centre(t);
            for (int i = 0; i < points.Count; i++)
            {
                off[i] = Mathf.Min(Clear, -land.Coast(Flat(points[i]), out _));
                float sum = 0;
                for (int t = 0; t < n; t++)
                {
                    Vector2 m = Flat(points[i]) - centres[t];
                    float h = land.Tiles[t].half;
                    float beyond = new Vector2(Mathf.Max(0, Mathf.Abs(m.x) - h), Mathf.Max(0, Mathf.Abs(m.y) - h)).magnitude;
                    float gap = Mathf.Max(0, beyond - Mathf.Min(0, land.Rank(t, m, false).y)) + 0.05f;
                    float w = 1 / (gap * gap * gap);
                    weights[i * n + t] = w;
                    sum += w;
                }

                for (int t = 0; t < n; t++) weights[i * n + t] /= sum;
            }
        }

        public Texture2D Create(string name)
        {
            if (now == null) Anchor();
            texture = new Texture2D(Samples, rows.Count, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Refresh(all: true);
            return texture;
        }

        /// <summary>A place of a row now, at a share of its length: x, z, half width, light.</summary>
        public Vector4 At(int row, float s)
        {
            float x = Mathf.Clamp01(s) * (Samples - 1);
            int i = Mathf.Min((int)x, Samples - 2);
            return Vector4.Lerp(texels[row * Samples + i], texels[row * Samples + i + 1], x - i);
        }

        /// <summary>Follows the lands when they have moved, a few rows a frame; true while it does.</summary>
        public bool Refresh(bool all = false)
        {
            if (all || next >= rows.Count)
            {
                if (!all && (version == FrontierRoot.Version || !Moved())) return false;
                version = FrontierRoot.Version;
                Follow();
                next = 0;
            }

            for (int last = all ? rows.Count : Mathf.Min(rows.Count, next + RowsAFrame); next < last; next++) Sample(next);
            texture.SetPixelData(texels, 0);
            texture.Apply(false, false);
            return true;
        }

        /// <summary>Whether a land lies elsewhere or has another size than when the points last followed it. As the camera closes in, only the heights change.</summary>
        bool Moved()
        {
            for (int t = 0; t < grown.Length; t++)
            {
                float g = land.Grow(t);
                if (Mathf.Abs(g - grown[t]) > 1e-5f * g || (land.Centre(t) - centres[t] * g - shifted[t]).sqrMagnitude > 1e-9f) return true;
            }

            return false;
        }

        /// <summary>World units a road keeps from a coast, or as many as it had among the lands of 2025.</summary>
        const float Clear = 0.05f;

        const int Rounds = 6;

        /// <summary>Lands of other sizes have come over some points: these go out to the open water, and those beside them follow, so that the road stays one line.</summary>
        void Afloat()
        {
            for (int round = 0; round <= Rounds; round++)
            {
                bool aground = false;
                for (int i = 0; i < now.Length; i++)
                {
                    float over = land.Coast(Flat(now[i]), out Vector2 inland) + off[i];
                    if (over <= 0.002f || inland.sqrMagnitude < 1e-12f) continue;
                    aground = true;
                    now[i] -= (Vector3)(inland.normalized * over);
                }

                if (!aground || round == Rounds) return;
                for (int s = 0; s < starts.Count; s++)
                {
                    int last = (s + 1 < starts.Count ? starts[s + 1] : now.Length) - 1;
                    Vector3 before = now[starts[s]];
                    for (int i = starts[s] + 1; i < last; i++)
                    {
                        Vector3 here = now[i], middle = 0.5f * (before + now[i + 1]);
                        now[i] = new Vector3(Mathf.Lerp(here.x, middle.x, 0.5f), Mathf.Lerp(here.y, middle.y, 0.5f), here.z);
                        before = here;
                    }
                }
            }
        }

        /// <summary>For the check: points of the roads that lie on land though the lands of 2025 leave them water.</summary>
        internal int Aground()
        {
            Follow();
            int n = 0;
            for (int i = 0; i < now.Length; i++) n += off[i] > 0.004f && land.Coast(Flat(now[i]), out _) > 0 ? 1 : 0;
            return n;
        }

        internal int Points => points.Count;

        /// <summary>Where every point is among the lands of the year shown.</summary>
        void Follow()
        {
            int n = land.Tiles.Count;
            for (int t = 0; t < n; t++)
            {
                grown[t] = land.Grow(t);
                shifted[t] = land.Centre(t) - centres[t] * grown[t];
            }

            for (int i = 0; i < now.Length; i++)
            {
                float x = 0, z = 0, g = 0;
                for (int t = 0, k = i * n; t < n; t++, k++)
                {
                    float w = weights[k];
                    x += w * shifted[t].x;
                    z += w * shifted[t].y;
                    g += w * grown[t];
                }

                Vector3 p = points[i];
                now[i] = new Vector3(x + p.x * g, z + p.y * g, p.z);
            }

            Afloat();
        }

        void Sample(int r)
        {
            Along[] row = rows[r];
            int o = r * Samples;
            for (int s = 0; s < Samples; s++)
            {
                Vector3 p = Vector3.Lerp(now[row[s].A], now[row[s].B], row[s].T);
                texels[o + s] = new Vector4(p.x, p.y, p.z, row[s].Light);
            }

            // the bends where two stretches meet
            for (int round = 0; round < 3; round++)
            {
                Vector4 before = texels[o];
                for (int s = 1; s < Samples - 1; s++)
                {
                    Vector4 here = texels[o + s], after = texels[o + s + 1];
                    if (here.w > 0.001f && Mathf.Abs(after.x - before.x) < 1)
                    {
                        texels[o + s] = new Vector4(0.25f * before.x + 0.5f * here.x + 0.25f * after.x, 0.25f * before.y + 0.5f * here.y + 0.25f * after.y,
                            0.25f * before.z + 0.5f * here.z + 0.25f * after.z, here.w);
                    }

                    before = here;
                }
            }
        }
    }

    /// <summary>
    /// What the lands send each other: ships of light on the sea roads through the straits, as many as the measured trade is worth, each
    /// side of a road with its direction. A ship has the colour of what it carries (fuel, ores and machines red, food and medicine green,
    /// chips red or blue), and software and advice run beside them as blue sparks that need no ship; so a road has the mix of what is
    /// sent. They float, so they rise with the sea. Where a strait is all but shut the ships wait before it. The straits have their
    /// names, with one number each; a picked land keeps only its own trade bright.
    /// </summary>
    public sealed class FrontierTradeLayer : GraphLayer
    {
        public override int Order => 63;
        public override string[] Needs => FrontierLand.Alone;

        public override IEnumerable<string> RequiredTexts => new[] { PowerFacts.Path };

        /// <summary>Ships and sparks on the water, all roads together, and world units one goes in a second.</summary>
        const int Ships = 24_000;

        const float Speed = 0.05f;

        /// <summary>Trade of the others while a land is picked, and of its own.</summary>
        const float Others = 0.035f, Own = 1.35f;

        /// <summary>How far from the middle of a road its outermost ship sails, in half widths of the road.</summary>
        internal const float Spread = 1.3f;

        /// <summary>
        /// The lanes on each side of a road, in half widths of it, by tier: mind along the middle, life beside it, matter outside. From
        /// afar ships that lie over each other would add up to a colour of nobody's.
        /// </summary>
        static readonly Vector2[] Lanes = { new Vector2(0.66f, Spread), new Vector2(0.40f, 0.60f), new Vector2(0.05f, 0.34f) };

        /// <summary>World units the queue before a shut strait is long.</summary>
        const float Queue = 0.30f;

        /// <summary>As many rows as the shader's array holds.</summary>
        const int Rows = 96;

        static readonly int ShowId = Shader.PropertyToID("_Show"), RoadId = Shader.PropertyToID("_Road"), WayId = Shader.PropertyToID("_Way");

        FrontierLand land;
        PowerFacts facts;
        SeaRoads roads;
        readonly PowerMesh ships = new PowerMesh();
        Material material;
        MeshRenderer shipRenderer;
        readonly Vector4[] ways = new Vector4[Rows];
        readonly List<(PowerFacts.Strait strait, LabelSpec label, int said)> names = new List<(PowerFacts.Strait, LabelSpec, int)>();
        readonly List<Pick> picks = new List<Pick>();
        int[] from, to;
        float[] waits;                                        // the share of a way's ships that lie before a shut strait, once it is shut
        float own, whole, shutFrom, sailed;                   // sailed: seconds as the ships count them
        int spare = 1;

        void Awake() => spare = SystemInfo.deviceType == DeviceType.Handheld ? 3 : 1;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            facts = PowerFacts.Of(ctx);
            if (land == null || facts == null) return;
            roads = new SeaRoads(land);
            foreach (float[] r in facts.roads) roads.Stretch(r);
            int count = Mathf.Min(facts.ways.Count, Rows);
            from = new int[count];
            to = new int[count];
            waits = new float[count];
            double all = 0;
            for (int i = 0; i < count; i++)
            {
                PowerFacts.Way w = facts.ways[i];
                int row = roads.Row(w.way);
                from[i] = land.ZoneOf(w.from);
                to[i] = land.ZoneOf(w.to);
                for (int back = 0; back < 2; back++) all += w.bn[back] * (1 + FrontierTiers.Now.Sails(i, back == 1).w) * roads.Length(row);
            }

            roads.Anchor();
            // the strait that is all but shut: the only one whose ships cannot go round
            PowerFacts.Strait gulf = facts.straits.Find(s => s.shut != null && s.id == "hormuz");
            shutFrom = gulf?.shut[0] ?? float.PositiveInfinity;
            foreach (PowerFacts.Strait s in facts.straits)
            {
                Vector4 mark = new Vector4(-1, s.tile, s.u, s.v);
                int k = ships.Count;
                for (int part = 0; part < 2; part++)
                {
                    for (int c = 0; c < 4; c++) ships.Add(mark, Beside(s), new Vector4(part, 0, 0, 0), new Vector4(part == 0 ? c % 2 * 2 - 1 : c % 2, c / 2 * 2 - 1));
                    ships.Quad(k + 4 * part, k + 4 * part + 1, k + 4 * part + 2, k + 4 * part + 3);
                }
            }

            System.Random chance = new System.Random(63);
            float Next() => (float)chance.NextDouble();
            for (int row = 0; row < count; row++)
            {
                PowerFacts.Way w = facts.ways[row];
                float length = roads.Length(row), neck = gulf != null ? roads.Joint(row, gulf.road) : -1;
                if (neck >= 0) waits[row] = 1 - gulf.shut[1];
                for (int back = 0; back < 2; back++)
                {
                    // as many a second as the trade is worth, whatever the length of the way
                    Vector4 sends = FrontierTiers.Now.Sails(row, back == 1);
                    int n = Mathf.RoundToInt((float)(Ships * w.bn[back] * length / all) / spare), sparks = Mathf.RoundToInt(n * sends.w);
                    float dir = back == 0 ? 1 : -1, ahead = land.Zones[back == 0 ? from[row] : to[row]].state.temper[0];
                    // the queue starts a little before the neck, on the side it comes from
                    float before = neck >= 0 ? neck - dir * 0.05f / length : -1, queue = Mathf.Min(Queue / length, dir > 0 ? before : 1 - before);
                    float turn = Next();
                    for (int i = 0; i < n + sparks; i++)
                    {
                        bool spark = i >= n;
                        float laps = Speed * (0.85f + 0.3f * Next()) / length, start = spark ? (i - n + 0.8f * Next()) / sparks : (i + 0.8f * Next()) / n;
                        // steps of the golden ratio: the shares come out right among few ships too
                        float what = Mathf.Repeat(turn + 0.618034f * i, 1);
                        Tier tier = spark ? Tier.Mind : what < sends.x ? Tier.Matter : what < sends.x + sends.y ? Tier.Life : Tier.Mind;
                        Vector2 lane = Lanes[(int)tier];
                        ships.Light(new Vector4(row, start, dir, Mathf.Lerp(lane.x, lane.y, Next())), new Vector4(laps, Next(), spark ? -1 : before, queue), new Vector4(ahead, (int)tier, spark ? 1 : 0, 0));
                    }
                }
            }
        }

        public override void Upload(GraphContext ctx)
        {
            if (roads == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            material = new Material(Shader.Find("Why/FrWall")) { name = "FrontierShips" };
            material.renderQueue += 1;
            material.EnableKeyword("FR_SHIP");
            material.SetTexture(RoadId, roads.Create("FrontierRoads"));
            int count = ships.Count / 3;
            shipRenderer = AddMesh("Ships", ships.Upload("FrontierShips"), material);
            shipRenderer.enabled = false;
            for (int i = 0; i < from.Length; i++) ways[i] = new Vector4(1, 1, 0, 0);
            NameStraits();
            FrontierCards.Register("strait", StraitCard);
            Debug.Log($"[Why] FrontierTradeLayer: {count} ships and sparks on {roads.Rows} ways, {names.Count} straits");
        }

        // ---------------------------------------------------------------- the straits

        /// <summary>Where the names stand beside their straits, pixels: from near, and from afar, where the water is. Left of it they end there.</summary>
        static readonly Dictionary<string, Vector4> beside = new Dictionary<string, Vector4>(StringComparer.Ordinal)
        {
            { "taiwanStrait", new Vector4(-104, 34, 172, 28) }, { "malacca", new Vector4(-34, -28, -6, -84) }, { "hormuz", new Vector4(150, 96, 58, 76) },
            { "suezBab", new Vector4(-34, 18, -36, 14) }, { "panama", new Vector4(-34, -20, -44, -24) }
        };

        /// <summary>From where on the names stand as from afar: camera distance, from and to.</summary>
        const float NearFrom = 4f, FarFrom = 9f;

        /// <summary>Halfway between them a name that stands on another side from afar goes over to it.</summary>
        const float TurnsAt = 0.5f * (NearFrom + FarFrom);

        float farShown = -1, named = 1;

        void NameStraits()
        {
            FrontierLabels.Clear(this);
            FrontierPicks.Clear(this);
            foreach (PowerFacts.Strait s in facts.straits)
            {
                Vector4 off = Beside(s);
                Name(s, new Vector2(off.x, off.y), 1.2f, Turns(off) ? TurnsAt : 16);
                if (Turns(off)) Name(s, new Vector2(off.z, off.w), TurnsAt, 16);
                Pick pick = new Pick { Kind = "strait", Name = s.name, Zone = -1, Tile = s.tile, U = s.u, V = s.v, Steps = 0, Data = s };
                FrontierPicks.Add(this, pick, 26, 0.4f, 16, () => whole > 0.5f);
                picks.Add(pick);
            }

            FrontierLabels.Publish(this);
            FrontierSearchables.Register("strait", () => picks);
        }

        /// <summary>Behind the names: a road that runs under one is not to be read through it.</summary>
        static readonly Color Covers = FrontierPowerLayer.Behind.WithAlpha(0.9f);

        void Name(PowerFacts.Strait s, Vector2 off, float from, float to)
        {
            LabelSpec label = new LabelSpec
            {
                Text = Says(s, Said(s)), Role = LabelRole.Name, Color = GraphStyle.Text, Plate = Covers, PixelOffset = off,
                Align = off.x > 0 ? TMPro.TextAlignmentOptions.Left : TMPro.TextAlignmentOptions.Right, Priority = 7.5f
            };
            FrontierLabels.Add(this, label, s.tile, s.u, s.v, 0, 0, from, to, () => whole > 0.5f && Room);
            names.Add((s, label, Said(s)));
        }

        /// <summary>From afar the names stand where there is water beside today's lands; among the lands of earlier years only from near.</summary>
        bool Room => farShown < 0.5f || FrontierRoot.Year > 2012;

        /// <summary>The name stands on one side of its strait from near and on the other from afar.</summary>
        static bool Turns(Vector4 beside) => beside.x * beside.z < 0;

        static Vector4 Beside(PowerFacts.Strait s) => beside.TryGetValue(s.id, out Vector4 b) ? b : new Vector4(30, 20, 30, 20);

        /// <summary>Which of a strait's sentences holds in the year shown.</summary>
        static int Said(PowerFacts.Strait s)
        {
            int k = 0;
            for (int i = 1; i < s.says.Count; i++) if (PowerFacts.Now >= Convert.ToSingle(s.says[i][0], CultureInfo.InvariantCulture)) k = i;
            return k;
        }

        /// <summary>What a sentence about a strait speaks of: ships carry matter most, only chips are a matter of mind as well.</summary>
        static Tier Deals(string says)
        {
            Vector3 chips = FrontierTiers.Now.Goods("chips");
            return says.Contains("chips") ? FrontierTiers.Most(chips.x, chips.y, chips.z) : Tier.Matter;
        }

        /// <summary>A strait's name, and its number in the years for which there is one.</summary>
        static string Says(PowerFacts.Strait s, int k) =>
            k >= 0 && (string)s.says[k][1] is { Length: > 0 } number ? $"{s.name}\n<size=88%><color=#{ColorUtility.ToHtmlStringRGB(FrontierTiers.Word(Deals(number)))}>{number}</color></size>" : s.name;

        Card StraitCard(Pick pick)
        {
            if (!(pick.Data is PowerFacts.Strait s)) return null;
            Card card = new Card { Title = s.name, Subtitle = "A narrow place on the sea", Text = s.text, Accent = FrontierTiers.Color(Tier.Matter) };
            string source = "";
            foreach (PowerFacts.Line l in s.rows)
            {
                card.Row(l.label, l.value, l.share, FrontierTiers.Color(Deals(l.label)));
                string who = l.of.source.Split(',')[0];
                if (!source.Contains(who)) source += (source.Length > 0 ? "; " : "") + $"{who}, {l.of.when.Split('-')[0]}";
            }

            card.Source = source + ". Which way a ship takes, and what is on it, is assumed from what the lands trade.";
            return card;
        }

        // ---------------------------------------------------------------- each frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!FrontierRoot.Ready || shipRenderer == null || FrontierRoot.Away) return;
            // its ways lie between the lands as they are by power
            FrontierState.Ease(ref own, FrontierState.Lens == Lens.Power && FrontierRoot.Measure == Measure.Power);
            // closer in, and only where the lands lie as they have been: which roads there will be nobody knows
            float full = whole = Mathf.SmoothStep(0, 1, own) * (1 - FrontierRoot.True) * FrontierRoot.Between * FrontierRoot.Firm;
            shipRenderer.enabled = full > 0.002f;
            if (!shipRenderer.enabled) return;
            roads.Refresh();
            Pick pick = FrontierState.Picked;
            int zone = pick != null && pick.Kind == "zone" ? pick.Zone : -1;
            float year = PowerFacts.Now, glide = 1 - Mathf.Exp(-5f * GraphTime.Delta);
            for (int i = 0; i < from.Length; i++)
            {
                // before 2025 less was made, so less was sent (assumed: as the incomes of both lands together)
                float share = Mathf.Sqrt(PowerFacts.Made(land, from[i], FrontierRoot.Year) * PowerFacts.Made(land, to[i], FrontierRoot.Year));
                float[] then = facts.ways[i].then;
                if (then != null) share *= year < then[0] ? then[1] : then[2];
                float light = zone < 0 ? 1 : from[i] == zone || to[i] == zone ? Own : Others;
                Vector4 want = new Vector4(share, light, year >= shutFrom ? waits[i] : 0, 0);
                ways[i] = Vector4.Lerp(ways[i], want, glide);
            }

            material.SetVectorArray(WayId, ways);
            float far = Mathf.Round(24 * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(NearFrom, FarFrom, FrontierRoot.Distance))) / 24;
            bool moved = far != farShown;
            farShown = far;
            sailed += GraphTime.Delta * FrontierPowerLayer.Pace(1.6f);
            named = Mathf.MoveTowards(named, Room ? 1 : 0, 3 * GraphTime.Delta);
            material.SetVector(ShowId, new Vector4(full, named * Mathf.InverseLerp(14, 12, FrontierRoot.Distance) * Mathf.InverseLerp(1f, 1.5f, FrontierRoot.Distance), far, sailed));
            // their rings float
            foreach (Pick p in picks) p.Steps = FrontierRoot.Sea;
            if (moved) ctx.Labels.MarkDirty();
            for (int i = 0; i < names.Count; i++)
            {
                (PowerFacts.Strait s, LabelSpec label, int said) = names[i];
                // among all lands the ring and its name, closer what goes on there
                int now = far > 0.5f && !FrontierWalk.Running ? -1 : Said(s);
                if (moved)
                {
                    Vector4 b = Beside(s);
                    if (!Turns(b)) label.PixelOffset = Vector2.Lerp(new Vector2(b.x, b.y), new Vector2(b.z, b.w), far);
                }

                if (now == said) continue;
                names[i] = (s, label, now);
                ctx.Labels.SetText(label, Says(s, now));
            }
        }
    }
}
