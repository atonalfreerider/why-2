using System.Collections.Generic;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What the states of each land spend, in two rivers (Tools/frontier/build_rivers.py).</summary>
    public sealed class StateRivers
    {
        public const string SharedKey = "frontier.rivers", Path = "Data/frontier/rivers";

        public sealed class Zone
        {
            public string id, capital, year, covers;
            public int tile;
            public float u, v;

            /// <summary>The part of all public spending that runs toward something wanted, 0 to 1; the rest runs from something feared.</summary>
            public float desire;

            /// <summary>The arms of each river: a plain name, and its share of all public spending.</summary>
            public object[][] wants, fears;

            /// <summary>Estimated, not published.</summary>
            public bool rough;
        }

        public Zone[] zones;
        Zone[] of;

        /// <summary>Those read last, or null: a state's card tells them too.</summary>
        internal static StateRivers Read { get; private set; }

        public static StateRivers Load(string json, FrontierLand land)
        {
            StateRivers r = Read = JsonConvert.DeserializeObject<StateRivers>(json);
            r.of = new Zone[land.Zones.Count];
            foreach (Zone z in r.zones)
            {
                int i = land.ZoneOf(z.id);
                if (i >= 0) r.of[i] = z;
            }

            return r;
        }

        /// <summary>A land's rivers by its index, or null.</summary>
        public Zone Of(int zone) => zone >= 0 && of != null && zone < of.Length ? of[zone] : null;

        /// <summary>Two rows for a state's card: the part of its spending in each river, and what most of it is for, whose colour the row has.</summary>
        internal void Tell(int zone, Card card)
        {
            if (!(Of(zone) is Zone z)) return;
            card.Row("Away from fear", $"≈{100 * (1 - z.desire):0}%: {z.fears[0][0]}; {z.fears[1][0]}", 1 - z.desire, FrontierTiers.Color(Tier(z.fears[0])));
            card.Row("Toward desire", $"≈{100 * z.desire:0}%: {z.wants[0][0]}; {z.wants[1][0]}", z.desire, FrontierTiers.Color(Tier(z.wants[0])));
        }

        /// <summary>What an arm of a river pays for.</summary>
        internal static Tier Tier(object[] arm) => FrontierTiers.Now.Arm((string)arm[0]);

        /// <summary>What a river pays for in all, as shares: matter, life, mind.</summary>
        internal static Vector3 Mix(object[][] arms)
        {
            Vector3 mix = Vector3.zero;
            float all = 0;
            foreach (object[] arm in arms)
            {
                float share = System.Convert.ToSingle(arm[1]);
                mix[(int)Tier(arm)] += share;
                all += share;
            }

            return mix / Mathf.Max(all, 1e-6f);
        }
    }

    /// <summary>
    /// The two rivers of a state, under the Power lens. Taxes run in the state's steel along the ground to the capital; from there the
    /// money leaves in two, in the colours of what it pays for. What holds off a fear arches over to the wall, the state's shield, and
    /// closes round it: each stretch of the wall is as long as the share that goes against one fear, and says which. What goes toward a
    /// desire branches to the cities in loose threads, and opens there. Both are as wide as the root of their money. Only one land shows
    /// them: the picked one, or the one before a near eye.
    /// </summary>
    public sealed class FrontierTreasuryLayer : GraphLayer
    {
        public override int Order => 64;

        public override IEnumerable<string> RequiredTexts => new[] { StateRivers.Path };

        /// <summary>The camera's distance from which the land in front shows its rivers without being picked, and where they give way to people.</summary>
        const float From = 4.4f, Full = 3.4f, PeopleFrom = 0.35f, PeopleTo = 0.12f;

        /// <summary>How bright it is among cities, where it would fill the view, against how it is seen with all of its land.</summary>
        const float Near = 0.3f;

        /// <summary>Half the width of a river that carries a billion dollars a day, in world units: a little less than in the Money lens, whose rivers have the land to themselves.</summary>
        const float HalfWidth = 0.0054f;

        /// <summary>World units a second.</summary>
        const float Pace = 0.16f;

        const float WallLight = 0.75f, BranchLight = 0.9f, TaxLight = 0.55f;

        const int Places = 30;

        FrontierLand land;
        StateRivers rivers;
        double[] spend;                                       // a state's spending as a share of its people's income
        Shoreline shore;
        FrontierMoneyMesh mesh;
        Mesh drawn;
        MeshRenderer body;
        Material material;
        readonly FrontierMoneyMesh.Place[] way = new FrontierMoneyMesh.Place[512];
        readonly List<(Vector3 At, string Name, float Share, Tier Tier)> falls = new List<(Vector3, string, float, Tier)>();
        uint dice;
        int zone = -1, version = -1;
        float shown, year = float.NaN, since;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            string json = ctx.Text(StateRivers.Path);
            if (land == null || json == null) return;
            rivers = StateRivers.Load(json, land);
            ctx.Share(StateRivers.SharedKey, rivers);
            shore = ctx.Shared<Shoreline>(Shoreline.SharedKey) ?? Shoreline.Trace(land);
            PowerFacts facts = PowerFacts.Of(ctx);
            spend = new double[land.Zones.Count];
            if (facts == null) return;
            foreach (PowerFacts.State s in facts.zones) spend[land.ZoneOf(s.id)] = s.spend;
        }

        public override void Upload(GraphContext ctx)
        {
            if (rivers == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            material = FrontierFlows.Material("FrontierTreasury", 1, 3246);
            mesh = new FrontierMoneyMesh();
            drawn = new Mesh { name = "FrontierTreasury" };
            body = AddMesh("Treasury", drawn, material);
            body.enabled = false;
        }

        /// <summary>What a zone's states spend for a person a day in the year shown, dollars.</summary>
        double PersonDay(int z) => spend[z] * land.Income(z, FrontierRoot.Year) / 365;

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (body == null || !FrontierRoot.Ready) return;
            Pick pick = FrontierState.Picked;
            float d = FrontierRoot.Distance;
            // a land that is picked shows its purse with the side of its card that tells how it is ruled
            bool lens = FrontierState.Lens == Lens.Power && FrontierRoot.Measure == Measure.Power && FrontierRoot.Presence > 0 && FrontierRoot.Known > 0.02f, picked = PowerWords.Ruled && pick != null && pick.Kind == "zone";
            int want = !lens ? -1 : picked ? pick.Zone : d < From && FrontierRoot.FocusTile >= 0 ? land.Tiles[FrontierRoot.FocusTile].Zone : -1;
            if (rivers.Of(want) == null) want = -1;
            FrontierState.Ease(ref shown, want >= 0 && want == zone);
            since += Time.deltaTime;
            if (want >= 0 && (want != zone ? shown < 0.02f : version != FrontierRoot.Version && since > 0.12f)) Lay(want);
            float light = shown * FrontierRoot.Known * (1 - FrontierRoot.True) * FrontierRoot.Presence * Mathf.InverseLerp(PeopleTo, PeopleFrom, d) * (picked ? Mathf.Lerp(Near, 1, Mathf.InverseLerp(0.25f, 1, d)) : Mathf.InverseLerp(From, Full, d));
            body.enabled = light > 0.002f;
            // the lens dims the lands, and with them whatever flows on them: not these
            if (body.enabled) FrontierFlows.SetAlpha(material, light / Mathf.Max(0.05f, FrontierGroundLayer.ZoneLight[zone]));
        }

        // ---------------------------------------------------------------- one land's rivers

        float Chance()
        {
            dice = dice * 1664525u + 1013904223u;
            uint h = (dice ^ dice >> 15) * 0x2C1B3C6Du;
            return ((h ^ h >> 13) >> 8) * (1f / 16777216f);
        }

        /// <summary>The ground at a place of a tile (2025 size) in the year shown, in steps, never under the sea.</summary>
        float Ground(int tile, Vector2 at) =>
            Mathf.Max(0, land.StepsDrawn(land.Tiles[tile].Zone, FrontierLaw.GroundRank(land.Rank(tile, at * land.Grow(tile), false).x)));

        static float HalfOf(double billions) => HalfWidth * Mathf.Sqrt((float)billions);

        /// <summary>Lays the rivers of a land as it is in the year shown, in place of what was there.</summary>
        void Lay(int z)
        {
            bool other = z != zone;
            zone = z;
            version = FrontierRoot.Version;
            since = 0;
            dice = 64;
            falls.Clear();
            StateRivers.Zone r = rivers.Of(z);
            double day = PersonDay(z), billions = day * land.Population(z, FrontierRoot.Year) / 1e6;   // people are in thousands
            Vector2 capital = new Vector2(r.u, r.v);
            Vector3 spring = new Vector3(capital.x, capital.y, Ground(r.tile, capital));
            float top = FrontierLaw.Money(day * 365);
            mesh.Clear();
            Taxes(r.tile, spring);
            Vector3 fear = Shield(r, spring, top, HalfOf(billions * (1 - r.desire))), desire = Branches(r, spring, billions * r.desire);
            Bounds all = new Bounds(new Vector3(land.Centre(r.tile).x, 0.5f, land.Centre(r.tile).y), new Vector3(4, 6, 4) * Mathf.Max(1, land.Tiles[r.tile].half * land.Grow(r.tile)));
            mesh.Fill(drawn, all);
            if (!other && Mathf.Abs(year - FrontierRoot.Year) < 0.5f) return;
            year = FrontierRoot.Year;
            Say(r, day, fear, desire);
        }

        /// <summary>What the people pay in: steel, the state's, that runs along the ground to the capital from all over the land.</summary>
        void Taxes(int tile, Vector3 spring)
        {
            FrontierLand.Tile t = land.Tiles[tile];
            int n = land.Size, start = tile * n * n;
            float cell = 2 * t.half / n;
            for (int tries = 0, laid = 0; tries < 2000 && laid < 260; tries++)
            {
                int i = 2 + (int)(Chance() * (n - 4)), j = 2 + (int)(Chance() * (n - 4));
                if (land.Field[start + j * n + i].y < 0.02f) continue;
                Vector3 from = new Vector3((i + 0.5f) * cell - t.half, (j + 0.5f) * cell - t.half, 0);
                float far = new Vector2(from.x - spring.x, from.y - spring.y).magnitude;
                if (far > 0.9f || Chance() < 0.4f * far) continue;
                mesh.Grain(tile, from, spring, new Vector2((Chance() - 0.5f) * 0.4f * far, 0), Chance(), Mathf.Max(1.2f, far / (0.6f * Pace)), 1f + 0.8f * Chance(), 0.0010f, FrontierLaw.State, TaxLight * (0.6f + 0.8f * Chance()), false);
                laid++;
            }
        }

        // ---------------------------------------------------------------- away from fear: over to the wall, and round it

        /// <summary>The river away from fear. Returns the crest of its arch.</summary>
        Vector3 Shield(StateRivers.Zone r, Vector3 spring, float top, float half)
        {
            Shoreline.Loop wall = Around(r.tile);
            if (wall.Count == 0) return spring;
            float start = Nearest(wall, spring), total = 0;
            Vector2 foot = shore.At(wall, start);
            Vector3 crest = Arch(r.tile, spring, new Vector3(foot.x, foot.y, top), half, StateRivers.Mix(r.fears));
            foreach (object[] arm in r.fears) total += Share(arm);

            // whose stretch a part of the way round is, counted from the foot of the arch in the middle of the first one
            Color Wears(float round)
            {
                float left = Mathf.Repeat(round + 0.5f * Share(r.fears[0]) / total, 1) * total;
                foreach (object[] arm in r.fears)
                {
                    left -= Share(arm);
                    if (left <= 0) return FrontierTiers.Light(StateRivers.Tier(arm));
                }

                return FrontierTiers.Light(StateRivers.Tier(r.fears[0]));
            }

            // round the wall both ways from there, less and less; and a stretch for each fear, as long as its share
            for (int side = -1; side <= 1; side += 2)
            {
                float reach = 0.5f * wall.Count;
                int n = Mathf.Clamp(Mathf.CeilToInt(reach * wall.Step / 0.012f), 12, way.Length - 1);
                for (int band = 0; band < 3; band++)
                {
                    for (int i = 0; i <= n; i++)
                    {
                        float s = i / (float)n, wide = half * 0.7f * Mathf.Lerp(1, 0.35f, s) * (band == 0 ? 2.2f : band == 1 ? 0.9f : 0.16f);
                        Vector2 p = Round(wall, start + side * reach * s, 2.5f * wide);
                        way[i] = new FrontierMoneyMesh.Place
                        {
                            At = new Vector3(p.x, p.y, top), Half = wide, Tint = Wears(side * 0.5f * s), Light = WallLight * (band == 0 ? 0.10f : band == 1 ? 0.42f : 0.9f)
                        };
                    }

                    mesh.Ribbon(r.tile, way, n + 1, band == 0 ? 0 : 0.5f, band == 0 ? 0 : Pace, 0.45f, Chance());
                }

                int grains = Mathf.RoundToInt(60 * reach * wall.Step);
                const float hop = 0.10f;
                for (int i = 0; i < grains; i++)
                {
                    float at = start + side * Chance() * reach;
                    Vector2 a = shore.At(wall, at), b = shore.At(wall, at + side * hop / wall.Step);
                    Vector3 off = new Vector3(Chance() - 0.5f, Chance() - 0.5f, (Chance() - 0.5f) / FrontierLaw.StepHeight) * (1.6f * half);
                    mesh.Grain(r.tile, new Vector3(a.x, a.y, top) + off, new Vector3(b.x, b.y, top) + off, Vector2.zero, Chance(), hop / Pace, 0.9f + 0.8f * Chance(), 0.0008f, Wears((at - start) / wall.Count), WallLight * (0.5f + Chance()));
                }
            }

            float gone = -0.5f * Share(r.fears[0]) / total;
            foreach (object[] arm in r.fears)
            {
                float part = Share(arm) / total;
                Vector2 mid = shore.At(wall, start + (gone + 0.5f * part) * wall.Count), end = shore.At(wall, start + (gone + part) * wall.Count);
                falls.Add((new Vector3(mid.x, mid.y, top), (string)arm[0], Share(arm), StateRivers.Tier(arm)));
                Post(r.tile, new Vector3(end.x, end.y, top));
                gone += part;
            }

            return crest;
        }

        /// <summary>Where one stretch of the wall ends and the next begins.</summary>
        void Post(int tile, Vector3 at)
        {
            way[0] = new FrontierMoneyMesh.Place { At = at - new Vector3(0, 0, 0.12f), Half = 0.0035f, Tint = FrontierLaw.State, Light = 0.5f };
            way[1] = new FrontierMoneyMesh.Place { At = at + new Vector3(0, 0, 0.42f), Half = 0.0035f, Tint = FrontierLaw.State, Light = 0.5f };
            mesh.Ribbon(tile, way, 2, 0.8f);
        }

        // ---------------------------------------------------------------- toward desire: to the cities

        /// <summary>The river toward desire: an arm for each city, of loose threads. Returns the crest of the first.</summary>
        Vector3 Branches(StateRivers.Zone r, Vector3 spring, double billions)
        {
            List<Vector2> cities = Cities(r.tile, spring);
            Vector3 crest = spring;
            if (cities.Count == 0) return crest;
            float total = 0;
            foreach (object[] arm in r.wants) total += Share(arm);
            Vector2 middle = Vector2.zero;
            foreach (Vector2 c in cities) middle += c / cities.Count;
            Vector3 over = new Vector3(Mathf.Lerp(spring.x, middle.x, 0.35f), Mathf.Lerp(spring.y, middle.y, 0.35f), spring.z + 3.4f);
            for (int i = 0; i < r.wants.Length; i++)
            {
                Vector2 to = cities[i % cities.Count];
                float half = HalfOf(billions * Share(r.wants[i]) / total), ground = Ground(r.tile, to);
                if (i < cities.Count)
                {
                    Vector3 end = new Vector3(to.x, to.y, ground);
                    Tier buys = StateRivers.Tier(r.wants[i]);
                    Vector3 top = Curve(r.tile, spring, over, end, half, buys);
                    if (i == 0) crest = top;
                    Bloom(r.tile, end, 0.035f + 2f * half, FrontierTiers.Light(buys));
                    falls.Add((end, (string)r.wants[i][0], Share(r.wants[i]), buys));
                }
            }

            return crest;
        }

        Vector3 Curve(int tile, Vector3 from, Vector3 over, Vector3 to, float half, Tier buys)
        {
            Vector3 On(float s) => (1 - s) * (1 - s) * from + 2 * s * (1 - s) * over + s * s * to;
            Color tint = FrontierTiers.Light(buys);
            for (int i = 0; i < Places; i++)
            {
                float s = i / (Places - 1f), open = 4 * s * (1 - s);
                way[i] = new FrontierMoneyMesh.Place
                {
                    At = On(s), Half = half * (0.8f + 0.9f * open), Tint = new Color(buys == Tier.Matter ? 1 : 0, buys == Tier.Life ? 1 : 0, (int)buys), Aside = 0.4f + 0.6f * open,
                    Light = 0.62f * BranchLight * Mathf.SmoothStep(0, 1, 10 * s) * Mathf.SmoothStep(0, 1, 14 * (1 - s))
                };
            }

            mesh.Ribbon(tile, way, Places, 1.2f, 1.5f * Pace, 0.4f, Chance(), true);
            Vector3 line = to - from;
            float length = new Vector3(line.x, line.y, 0).magnitude + 0.5f;
            int grains = Mathf.RoundToInt(Mathf.Clamp(130 * length * (0.4f + half / 0.01f), 24, 420));
            // a grain's own path bends once: three hops follow the curve
            for (int i = 0; i < grains; i++)
            {
                float s = Chance() * 0.67f, e = s + 0.33f;
                Vector3 a = On(s), b = On(e), m = On(0.5f * (s + e)) - 0.5f * (a + b), off = new Vector3(Chance() - 0.5f, Chance() - 0.5f, (Chance() - 0.5f) / FrontierLaw.StepHeight) * (2.6f * half);
                Vector2 d = new Vector2(b.x - a.x, b.y - a.y);
                float bow = (m.x * -d.y + m.y * d.x) / Mathf.Max(d.magnitude, 1e-5f);
                mesh.Grain(tile, a + off, b + off, new Vector2(bow, m.z), Chance(), 0.22f * length / Pace, 0.9f + 0.8f * Chance(), 0.0008f, tint, BranchLight * (0.5f + Chance()), true);
            }

            return On(0.45f);
        }

        // ---------------------------------------------------------------- parts of both

        /// <summary>The dense arch over to the wall: a red, a green and a blue current side by side. Returns its highest place.</summary>
        /// <param name="buys">How much of it each has.</param>
        Vector3 Arch(int tile, Vector3 from, Vector3 to, float half, Vector3 buys)
        {
            Vector2 d = new Vector2(to.x - from.x, to.y - from.y);
            float far = d.magnitude, arc = 1.7f + 1.1f * far;
            Vector3 On(float s) => Vector3.Lerp(from, to, s) + new Vector3(0, 0, arc) * (4 * s * (1 - s));
            Color tint = new Color(buys.x, buys.y, (int)FrontierTiers.Most(buys.x, buys.y, buys.z));
            for (int i = 0; i < Places; i++)
            {
                float s = i / (Places - 1f);
                way[i] = new FrontierMoneyMesh.Place { At = On(s), Half = half, Tint = tint, Light = 0.6f * WallLight * Mathf.SmoothStep(0, 1, 10 * s) };
            }

            mesh.Ribbon(tile, way, Places, 0.8f, Pace, 0.4f, Chance(), true);

            float length = far + 2 * arc * FrontierLaw.StepHeight;
            int grains = Mathf.RoundToInt(Mathf.Clamp(60 * length * (0.4f + half / 0.01f), 20, 320));
            for (int i = 0; i < grains; i++)
            {
                // each keeps to the current of its colour
                Tier t = MoneyRiver.What(buys, Chance());
                float lo = t == Tier.Matter ? 0 : t == Tier.Life ? buys.x : buys.x + buys.y, place = lo + buys[(int)t] * (0.15f + 0.7f * Chance());
                mesh.Grain(tile, from, to, new Vector2(0, arc), Chance(), length / Pace * (0.8f + 0.4f * Chance()), 0.9f + 0.8f * Chance(), 0.0008f, FrontierTiers.Light(t), WallLight * (0.5f + Chance()), false, (2 * place - 1) * half);
            }

            return On(0.5f);
        }

        /// <summary>Where an arm falls on a city it opens.</summary>
        void Bloom(int tile, Vector3 at, float size, Color tint)
        {
            const int petals = 6, n = 9;
            float turn = Chance();
            for (int k = 0; k < petals; k++)
            {
                float a = (k + turn) * Mathf.PI * 2 / petals;
                Vector3 to = new Vector3(Mathf.Cos(a) * size, Mathf.Sin(a) * size, 0);
                for (int i = 0; i < n; i++)
                {
                    float s = i / (n - 1f);
                    way[i] = new FrontierMoneyMesh.Place
                    {
                        At = at + to * s + new Vector3(0, 0, 0.55f * size / FrontierLaw.StepHeight * 4 * s * (1 - 0.8f * s)), Half = 0.16f * size * Mathf.Sin(Mathf.PI * Mathf.Lerp(0.05f, 1, s)), Tint = tint, Light = 0.7f * (1 - 0.6f * s)
                    };
                }

                mesh.Ribbon(tile, way, n, 0.5f);
            }
        }

        static float Share(object[] arm) => System.Convert.ToSingle(arm[1]);

        /// <summary>The wall round a tile's main land: its longest outline.</summary>
        Shoreline.Loop Around(int tile)
        {
            Shoreline.Loop best = default;
            foreach (Shoreline.Loop l in shore.Loops) if (l.Tile == tile && l.Length > best.Length) best = l;
            return best;
        }

        /// <summary>A place on an outline as a wide stream runs by it: no corner sharper than <paramref name="reach"/> world units, or its edges would stand out as spikes.</summary>
        Vector2 Round(Shoreline.Loop l, float at, float reach)
        {
            const int side = 5;
            Vector2 sum = Vector2.zero;
            float all = 0;
            for (int k = -side; k <= side; k++)
            {
                float w = side + 1 - Mathf.Abs(k);
                sum += w * shore.At(l, at + k * reach / (side * l.Step));
                all += w;
            }

            return sum / all;
        }

        float Nearest(Shoreline.Loop l, Vector2 at)
        {
            float best = float.PositiveInfinity;
            int near = 0;
            for (int i = 0; i < l.Count; i += 2)
            {
                float d = (shore.Points[l.Start + i] - at).sqrMagnitude;
                if (d >= best) continue;
                best = d;
                near = i;
            }

            return near;
        }

        /// <summary>The largest cities of a tile that stand clear of its capital.</summary>
        List<Vector2> Cities(int tile, Vector2 capital)
        {
            List<Vector2> at = new List<Vector2>();
            foreach (FrontierLand.City c in land.Cities)
            {
                Vector2 p = new Vector2(c.u, c.v);
                if (c.tile == tile && (p - capital).magnitude > 0.12f && at.Count < 5) at.Add(p);
            }

            return at;
        }

        // ---------------------------------------------------------------- the words

        /// <summary>The two sums, in the words of the Money lens, and from near what each stretch and each branch is for.</summary>
        void Say(StateRivers.Zone r, double day, Vector3 fear, Vector3 desire)
        {
            FrontierLabels.Clear(this);
            Sum(r.tile, fear, "away from fear", day * (1 - r.desire), new Vector2(38, 26));
            Sum(r.tile, desire, "toward desire", day * r.desire, new Vector2(0, 30));
            foreach ((Vector3 at, string name, float share, Tier tier) in falls)
            {
                FrontierLabels.Add(this, new LabelSpec
                {
                    Text = $"{name} <color=#{ColorUtility.ToHtmlStringRGB(GraphStyle.Text)}>{(r.rough ? "≈" : "")}{100 * share:0}%</color>", Role = LabelRole.Name, SizePx = 14, Priority = 7 + share, Color = FrontierTiers.Word(tier),
                    PixelOffset = new Vector2(0, 26), Align = TextAlignmentOptions.Center, Plate = Behind
                }, r.tile, at.x, at.y, at.z, 0, PeopleFrom, From, Shown);
            }

            FrontierLabels.Publish(this);
        }

        void Sum(int tile, Vector3 at, string name, double day, Vector2 off)
        {
            FrontierLabels.Add(this, new LabelSpec
            {
                Text = $"{name}\n<size=76%>≈{FrontierLaw.Money(day, 2)} a day per person</size>", Role = LabelRole.Name, SizePx = 18, Priority = 11,
                Color = GraphStyle.Text, PixelOffset = off, Align = off.x < 0 ? TextAlignmentOptions.Right : off.x > 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, Plate = Behind
            }, tile, at.x, at.y, at.z, 0, PeopleFrom, 14, Shown);
        }

        static readonly Color Behind = new Color(0.01f, 0.015f, 0.025f, 0.72f);

        bool Shown() => shown > 0.5f && body.enabled && FrontierRoot.Known > 0.5f;
    }
}
