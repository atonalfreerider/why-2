using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Newtonsoft.Json;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Where each dollar goes. Under the Money lens every land is a living circulation (<see cref="MoneyCircuit"/>): from everyone
    /// two rivers gather, one in leaps toward what is wanted, one low and dense away from what is feared, each in the colours of what
    /// it buys; from the summit city they go on to the largest companies; what those keep beyond the ordinary comes down on their
    /// owners as gold, wages fall back as rain on the working ground, and a few grains stay where people stand. A grain is the same
    /// amount of money a day in every land.
    /// </summary>
    public sealed class FrontierMoneyLayer : GraphLayer
    {
        public override int Order => 60;
        public override string[] Needs => FrontierLand.Alone;

        const string MoneyPath = "Data/frontier/money", CompaniesPath = "Data/frontier/companies";

        public override IEnumerable<string> RequiredTexts => new[] { MoneyPath, CompaniesPath };

        sealed class MoneyFile
        {
            public float grain;
            public float[] savers;
            public float[][] fifths;
            public List<LandMoney> lands;
        }

        sealed class CompanyFile
        {
            public List<MoneyCircuit.Company> companies;
        }

        /// <summary>Between these distances the finer grains and streams of the lands come up.</summary>
        const float FineFrom = 7.5f, FineTo = 4.5f;

        /// <summary>Between these the land under the focus parts into coins, and between those it makes way for one person's own rivers.</summary>
        const float CloseFrom = 1.7f, CloseTo = 1.0f, PersonFrom = 0.010f, PersonTo = 0.005f;

        /// <summary>Beyond this distance the names stand on the United States, whose people spend most, not on the land under the focus.</summary>
        const float World = 6.5f;

        /// <summary>A phone or a headset draws one grain in so many, each worth as much more.</summary>
        const int HandheldCut = 3;

        /// <summary>From the first distance on, all of it by the second, the rivers shine brighter by <see cref="Afar"/>: the world is seen in one look.</summary>
        const float AfarFrom = 5, AfarTo = 9, Afar = 0.5f;

        /// <summary>How much of what lies behind it a river hides, against its light: where two cross, the later one is seen, not a color of neither.</summary>
        const float Cover = 2.2f;

        FrontierLand land;
        MoneyFile money;
        LandMoney[] ofZone;
        MoneyCircuit[] circuits;
        FrontierMoneySigns signs;
        float[] stood;                 // how high a tile stood when the rivers were laid

        /// <summary>A tile's renderers, null where there is nothing: ground, sky, the finer parts of both, what falls, and what lies where it fell. Every other one rises with the land.</summary>
        MeshRenderer[][] parts;

        /// <summary>Which of the three groups a part belongs to: seen from afar, seen from nearer, falling or fallen.</summary>
        static readonly int[] GroupOf = { 0, 0, 1, 1, 2, 2 };

        /// <summary>A material a group for all lands, and another for the land under the focus, which alone gives way to its coins.</summary>
        readonly Material[] others = new Material[3], own = new Material[3];
        FrontierMoneyNear near;
        FrontierMoneyWords words;
        readonly float[] lit = new float[3], litOwn = new float[3];   // each group's light, for all lands and for the one under the focus
        float alone;                   // how far one looks into a company
        static readonly int GoldId = Shader.PropertyToID("_Gold"), CoverId = Shader.PropertyToID("_Cover");
        float shown;
        int focus = -1, version = -1, largest, cut = 1;

        /// <summary>What is known of a land's households, by its index; null before this layer is prepared.</summary>
        internal static LandMoney Of(int zone) => known != null && zone >= 0 && zone < known.Length ? known[zone] : null;

        static LandMoney[] known;

        void Awake() => cut = SystemInfo.deviceType == DeviceType.Handheld ? HandheldCut : 1;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            string text = ctx.Text(MoneyPath), firms = ctx.Text(CompaniesPath);
            if (land == null || text == null || firms == null) return;
            money = JsonConvert.DeserializeObject<MoneyFile>(text);
            money.grain *= cut;
            List<MoneyCircuit.Company> companies = JsonConvert.DeserializeObject<CompanyFile>(firms).companies;
            ofZone = new LandMoney[land.Zones.Count];
            foreach (LandMoney m in money.lands) ofZone[land.ZoneOf(m.id)] = m;
            known = ofZone;
            circuits = new MoneyCircuit[land.Tiles.Count];
            stood = new float[circuits.Length];
            largest = land.Zones[land.ZoneOf("USA")].Tiles[0];
            Parallel.For(0, circuits.Length, i =>
            {
                circuits[i] = new MoneyCircuit(land, i, FactsOf(i, companies));
                stood[i] = circuits[i].Stands;
            });
            signs = new FrontierMoneySigns(land, circuits);
        }

        MoneyCircuit.Facts FactsOf(int tile, List<MoneyCircuit.Company> companies)
        {
            FrontierLand.Tile t = land.Tiles[tile];
            LandMoney m = ofZone[t.Zone];
            double people = 0, most = 0;
            foreach (LandMoney q in money.lands) most = Math.Max(most, q.person);
            foreach (int other in land.Zones[t.Zone].Tiles) people += land.Tiles[other].people;
            List<MoneyCircuit.Company> own = companies.FindAll(c => c.tile == tile);
            own.Sort((a, b) => b.revenue.CompareTo(a.revenue));
            return new MoneyCircuit.Facts
            {
                Day = (float)(m.day / 1e9 * t.people / people), Fear = m.fear, Wages = m.wages, Owners = m.owners, Stays = m.stays,
                Wants = new Vector2(m.wants[0], m.wants[1]), Needs = new Vector2(m.needs[0], m.needs[1]),
                Rich = (float)(m.person / most), Grain = money.grain / 1e9f, Cut = cut, Savers = money.savers, Fifths = money.fifths, Companies = own
            };
        }

        /// <summary>The material of all rivers of money: Why/FrFlow that covers a little of what lies behind it.</summary>
        internal static Material RiverMaterial(string name, int queue)
        {
            Material m = FrontierFlows.Material(name, 1, queue);
            m.SetFloat(CoverId, Cover);
            return m;
        }

        public override void Upload(GraphContext ctx)
        {
            if (circuits == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            for (int g = 0; g < 3; g++)
            {
                others[g] = RiverMaterial("FrontierMoney", 3240 + g);
                own[g] = RiverMaterial("FrontierMoneyFocus", 3240 + g);
            }

            parts = new MeshRenderer[circuits.Length][];
            int few = 0, all = 0;
            for (int i = 0; i < parts.Length; i++)
            {
                MoneyCircuit c = circuits[i];
                FrontierMoneyMesh[] m = { c.Ground, c.Sky, c.GroundFine, c.SkyFine, c.Falls, c.Lies };
                parts[i] = new MeshRenderer[m.Length];
                for (int k = 0; k < m.Length; k++)
                {
                    all += m[k].VertexCount;
                    if (GroupOf[k] == 0) few += m[k].VertexCount;
                    parts[i][k] = Add(m[k], others[GroupOf[k]], c.Bounds);
                }
            }

            near = new FrontierMoneyNear(AddMesh);
            words = new FrontierMoneyWords(land, ofZone, money.grain);
            Debug.Log($"[Why] FrontierMoneyLayer: {all} vertices, {few} of them from afar");
        }

        MeshRenderer Add(FrontierMoneyMesh mesh, Material material, Bounds bounds)
        {
            if (mesh.VertexCount == 0) return null;
            MeshRenderer r = AddMesh("Money", mesh.ToMesh("Money", bounds), material);
            r.enabled = false;
            mesh.Clear(true);
            return r;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (near == null || !FrontierRoot.Ready) return;
            FrontierState.Ease(ref shown, FrontierState.Lens == Lens.Money);
            float light = FrontierRoot.Presence > 0 ? shown * (1 - FrontierRoot.True) : 0, d = FrontierRoot.Distance;
            Focus(FrontierRoot.FocusTile);
            if (focus < 0 || light <= 0 && lit[0] <= 0) return;
            Vector3 at = FrontierRoot.Focus, from = FrontierRoot.ToFrontier(rig.Cam.transform.position);
            if (light > 0)
            {
                if (version != FrontierRoot.Version) Rise();
                signs.Tick(d > World ? largest : focus, at, from);
                words.Name(signs);
            }

            float detail = Between(FineFrom, FineTo, d), close = Between(CloseFrom, CloseTo, d), person = Between(PersonFrom, PersonTo, d);
            // until its coins are made the land under the focus keeps its rivers as they are from afar
            float there = Mathf.Max(person, near.Tick(circuits[focus], focus, light * close * (1 - person), at, from));
            words.Name(near);
            Show(0, light * (1 + Afar * (1 - Between(AfarTo, AfarFrom, d))), close * there);
            Show(1, light * detail, close * there);
            Show(2, light * detail, Between(MoneyCircuit.FallsFrom, MoneyCircuit.FallsTo, d) * there);

            // while one looks into a company no gold of other lands stands behind it (for its own land: MoneyEye.Waits)
            float was = alone;
            FrontierState.Ease(ref alone, FrontierCompaniesLayer.Within);
            if (alone == was) return;
            foreach (Material m in others) m.SetFloat(GoldId, 1 - alone);
        }

        /// <summary>0 at a distance or further, 1 at another or closer.</summary>
        static float Between(float from, float to, float distance) =>
            Mathf.SmoothStep(0, 1, Mathf.InverseLerp(Mathf.Log(from), Mathf.Log(to), Mathf.Log(distance)));

        void Focus(int tile)
        {
            if (tile == focus) return;
            Dress(focus, others, lit);
            Dress(focus = tile, own, litOwn);
        }

        void Dress(int tile, Material[] materials, float[] light)
        {
            if (tile < 0) return;
            for (int k = 0; k < GroupOf.Length; k++)
            {
                if (parts[tile][k] == null) continue;
                parts[tile][k].sharedMaterial = materials[GroupOf[k]];
                parts[tile][k].enabled = light[GroupOf[k]] > 0;
            }
        }

        /// <summary>The rivers on the ground rise with it as the years pass.</summary>
        void Rise()
        {
            version = FrontierRoot.Version;
            for (int i = 0; i < parts.Length; i++)
            {
                Vector3 up = new Vector3(0, (circuits[i].Stands - stood[i]) * FrontierLaw.StepHeight * land.Lift, 0);
                for (int k = 0; k < GroupOf.Length; k += 2)
                    if (parts[i][k] != null) parts[i][k].transform.localPosition = up;
            }
        }

        /// <summary>Lights a group in all lands; in the one under the focus it fades by <paramref name="close"/>.</summary>
        void Show(int group, float light, float close)
        {
            float mine = light * (1 - close);
            if (lit[group] > 0 != light > 0)
                for (int i = 0; i < parts.Length; i++)
                    if (i != focus) Switch(i, group, light > 0);
            if (litOwn[group] > 0 != mine > 0) Switch(focus, group, mine > 0);
            if (lit[group] != light) FrontierFlows.SetAlpha(others[group], light);
            if (litOwn[group] != mine) FrontierFlows.SetAlpha(own[group], mine);
            lit[group] = light;
            litOwn[group] = mine;
        }

        void Switch(int tile, int group, bool on)
        {
            for (int k = 0; k < GroupOf.Length; k++)
                if (GroupOf[k] == group && parts[tile][k] != null) parts[tile][k].enabled = on;
        }
    }
}
