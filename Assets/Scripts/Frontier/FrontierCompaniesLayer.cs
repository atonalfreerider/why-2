using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// Companies as living bodies: each floats over its headquarters at the height of its value, a bell of grains of what it works on around
    /// the nerves of those who work in it, its chief executive at the crown, and gold inside it if it keeps more than an ordinary tenth. All
    /// are drawn by one mesh of few lights; the one or two the camera is close to open into a finer one, with their nerves, their board and
    /// the arms that feed them.
    /// </summary>
    public sealed class FrontierCompaniesLayer : GraphLayer
    {
        public override int Order => 62;
        public override string[] Needs => FrontierLand.Alone;

        public const string Kind = "company";
        const string DataPath = "Data/frontier/companies";

        /// <summary>Bodies open at once, and the most lights a staff gets close up.</summary>
        const int Slots = 2, MostStaff = 4400;

        /// <summary>
        /// Pixels one unit of a body's shape covers (about its half width): where the body one looks at opens, and what makes any
        /// other step aside, so none hangs like a balloon between the eye and the land.
        /// </summary>
        const float OpenFromPx = 100f, OpenPx = 160f, AsidePx = 84f;

        /// <summary>From this camera distance on a body floats over other lands than its own, and is tied down to it.</summary>
        const float ThreadsFrom = 3.4f;

        /// <summary>How much of its light the land keeps behind an opened body.</summary>
        const float LandBehind = 0.09f;   // in linear light: seen, about a third, so that the lands' gold does not outshine the body's own

        static readonly int DataId = Shader.PropertyToID("_CoData"), LifeId = Shader.PropertyToID("_CoLife"), LookId = Shader.PropertyToID("_CoLook"), BodyId = Shader.PropertyToID("_Body"), FootId = Shader.PropertyToID("_Foot"), GrowId = Shader.PropertyToID("_Grow");

        sealed class DataFile
        {
            public List<Company> companies;
            public List<CompanyLink> links;
        }

        /// <summary>A body opened: the one company it is now, and how far.</summary>
        sealed class Opened
        {
            public Company Company;
            public float Open;
            public Material Shell, Line, Lights;
            public MeshRenderer ShellOn, LineOn, LightsOn;
            public Mesh Mesh;
        }

        static FrontierCompaniesLayer instance;

        /// <summary>When true, highlights the major global company HQs on the West-to-East map with clear seat threads and labels.</summary>
        public static bool HqShowcase { get; set; }

        static readonly HashSet<string> HqLeaders = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "nvidia", "tsmc", "asml", "apple", "microsoft", "alphabet", "amazon", "sk_hynix", "samsung", "meta"
        };

        FrontierLand land;
        readonly List<Company> companies = new List<Company>(), byRank = new List<Company>();
        readonly List<CompanyLink> links = new List<CompanyLink>();
        readonly Dictionary<string, Company> byId = new Dictionary<string, Company>(StringComparer.Ordinal);
        FrontierCompanyBody.Build farLarge, farRest, shellLarge, shellRest, closeLights, closeShell;
        bool handheld;

        readonly Opened[] slots = new Opened[Slots];
        MeshRenderer farLargeOn, farRestOn, shellLargeOn, shellRestOn, lineLargeOn, lineRestOn, linksOn;
        MeshFilter linksMesh;
        Material linksMaterial;

        Texture2D data, lifeTexture;
        Vector4[] life;
        Vector3[] at;
        Vector2[] spot, broad, namedAt;
        Vector3[] namedHalf;
        float[] px, unnamed, nameEm;
        int[] place, taken, lit;
        int drawn, named, lits;
        bool[] tied, chosen, crowded, roled;
        Company picked, resting, hovered;
        float level = 0.6f, crown, ties, opened, sinceChosen = 1;

        readonly object insideLabels = new object();
        LabelSpec[] names;
        LabelSpec[] inside;
        Company insideOf;

        Action<CameraRig> waiting;

        void Awake() => handheld = SystemInfo.deviceType == DeviceType.Handheld;

        public override IEnumerable<string> RequiredTexts => new[] { DataPath };

        /// <summary>Those drawn wherever the camera is: the world's largest and the first of every land.</summary>
        static bool Large(Company c) => c.Rank < 14 || c.LandRank == 0;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            string json = ctx.Text(DataPath);
            if (land == null || string.IsNullOrEmpty(json)) return;
            DataFile file = JsonConvert.DeserializeObject<DataFile>(json);
            foreach (Company c in file.companies)
            {
                c.Zone = land.ZoneOf(c.zone);
                if (c.Zone < 0 || c.tile < 0 || c.tile >= land.Tiles.Count) continue;
                c.Index = companies.Count;
                c.Steps = FrontierLaw.Money(c.value * 1e9);
                c.Temper = Temper.From(c.temper);
                c.Works = FrontierTiers.Now.Company(c.id);
                // what its people are paid is not in the research: taken as what a person of its land produces
                c.Body = new FrontierCompanyBody(c, c.employees * land.Zones[c.Zone].gdpPerPerson / 1e9);
                c.Pick = new Pick { Kind = Kind, Id = c.id, Name = c.name, Zone = c.Zone, Tile = c.tile, U = c.bu, V = c.bv, Steps = c.Steps, Data = c };
                companies.Add(c);
                byId[c.id] = c;
            }

            byRank.AddRange(companies);
            byRank.Sort((a, b) => b.value.CompareTo(a.value));
            List<Company> order = byRank;
            Dictionary<int, int> inLand = new Dictionary<int, int>();
            for (int i = 0; i < order.Count; i++)
            {
                order[i].Rank = i;
                inLand.TryGetValue(order[i].Zone, out int n);
                order[i].LandRank = n;
                inLand[order[i].Zone] = n + 1;
            }

            foreach (CompanyLink l in file.links ?? new List<CompanyLink>())
            {
                if (byId.TryGetValue(l.from, out l.From) && byId.TryGetValue(l.to, out l.To)) links.Add(l);
            }

            float cut = handheld ? 0.34f : 1;
            farLarge = new FrontierCompanyBody.Build();
            farRest = new FrontierCompanyBody.Build();
            shellLarge = new FrontierCompanyBody.Build();
            shellRest = new FrontierCompanyBody.Build();
            float widest = order.Count > 0 ? order[0].r : 1;
            foreach (Company c in companies)
            {
                float share = c.r / widest;
                int skin = Mathf.Clamp(Mathf.RoundToInt(FrontierCompanyBody.FarSkin * share * share * cut), handheld ? 24 : 70, FrontierCompanyBody.FarSkin);
                int staff = Mathf.Min(Mathf.CeilToInt((float)(c.employees / FrontierCompanyBody.FarStaff) * cut), MostStaff);
                bool large = Large(c);
                (large ? farLarge : farRest).Far(c, skin, staff);
                int round = share > 0.55f ? 40 : share > 0.3f ? 28 : 18;
                (large ? shellLarge : shellRest).Shell(c.Index, round, round / 4 + 1, 2);
            }

            closeLights = new FrontierCompanyBody.Build();
            closeLights.Near(handheld ? MostStaff / 3 : MostStaff, cut);
            closeShell = new FrontierCompanyBody.Build();
            closeShell.Shell(-1, 96, 30, 6);
        }

        public override void Upload(GraphContext ctx)
        {
            instance = this;
            if (land == null || !FrontierRoot.Ready || companies.Count == 0) return;
            transform.SetParent(FrontierRoot.Transform, false);
            at = new Vector3[companies.Count];
            spot = new Vector2[companies.Count];
            broad = new Vector2[companies.Count];
            namedAt = new Vector2[companies.Count];
            namedHalf = new Vector3[companies.Count];
            px = new float[companies.Count];
            unnamed = new float[companies.Count];
            place = new int[companies.Count];
            taken = new int[companies.Count];
            lit = new int[companies.Count];
            nameEm = new float[companies.Count];
            tied = new bool[companies.Count];
            chosen = new bool[companies.Count];
            crowded = new bool[companies.Count];
            roled = new bool[companies.Count];
            life = new Vector4[2 * companies.Count];
            data = Table("CompanyData", FrontierCompanyBody.Numbers, companies.Count);
            Vector4[] rows = new Vector4[FrontierCompanyBody.Numbers * companies.Count];
            foreach (Company c in companies) c.Body.Write(rows, c.Index * FrontierCompanyBody.Numbers);
            data.SetPixelData(rows, 0);
            data.Apply(false, true);
            lifeTexture = Table("CompanyLife", companies.Count, 2);
            lifeTexture.SetPixelData(life, 0);
            lifeTexture.Apply(false);
            Shader.SetGlobalTexture(DataId, data);
            Shader.SetGlobalTexture(LifeId, lifeTexture);

            Material shell = Dark("CompanyShells", 0), line = Dark("CompanyLines", 1.1f), lights = Lit("CompanyLights");
            Mesh large = shellLarge.ToMesh("CompanyShellsLarge"), rest = shellRest.ToMesh("CompanyShells");
            lineLargeOn = AddMesh("Company lines, large", large, line);
            lineRestOn = AddMesh("Company lines", rest, line);
            shellLargeOn = AddMesh("Company shells, large", large, shell);
            shellRestOn = AddMesh("Company shells", rest, shell);
            farLargeOn = AddMesh("Company lights, large", farLarge.ToMesh("CompanyLightsLarge"), lights);
            farRestOn = AddMesh("Company lights", farRest.ToMesh("CompanyLights"), lights);

            Mesh one = closeShell.ToMesh("CompanyShellClose");
            for (int i = 0; i < Slots; i++)
            {
                Opened s = slots[i] = new Opened { Shell = Dark("CompanyShell" + i, 0), Line = Dark("CompanyLine" + i, 1.2f), Lights = Lit("CompanyLights" + i) };
                s.Mesh = closeLights.ToMesh("CompanyLightsClose" + i);
                s.LineOn = AddMesh("Open company line " + i, one, s.Line);
                s.ShellOn = AddMesh("Open company shell " + i, one, s.Shell);
                s.LightsOn = AddMesh("Open company lights " + i, s.Mesh, s.Lights);
                s.LineOn.enabled = s.ShellOn.enabled = s.LightsOn.enabled = false;
            }

            linksMaterial = FrontierFlows.Material("CompanyLinks");
            linksOn = AddMesh("Company links", new Mesh { name = "CompanyLinks" }, linksMaterial);
            linksMesh = linksOn.GetComponent<MeshFilter>();
            linksOn.enabled = false;

            FrontierRoot.Perch = Perch;
            FrontierRoot.Touch = Touch;
            Names();
            Points();
            FrontierCards.Register(Kind, Write);
            FrontierSearchables.Register(Kind, All);
            FrontierState.PickedChanged += OnPicked;
            FrontierShots.Setting("hq", v => HqShowcase = v != "0");
            FrontierShots.Setting("company", id => waiting += _ =>
            {
                if (id == "none") FrontierState.Picked = null;
                else if (Find(id.Replace('_', ' '), out Pick p) || Find(id, out p)) FrontierState.Picked = p;
                else Debug.LogError($"[Why] companies: nobody knows '{id}'");
            });
            FrontierShots.Setting("inside", id => waiting += rig =>
            {
                string[] v = id.Split(',');
                if (!Find(v[0].Replace('_', ' '), out Pick p) && !Find(v[0], out p)) Debug.LogError($"[Why] companies: nobody knows '{id}'");
                else
                {
                    float far = v.Length > 1 ? float.Parse(v[1], CultureInfo.InvariantCulture) : 1;
                    // coming from afar the peaks and the bodies still stand high for a frame: the rig would lift the eye over them, or let it
                    // fall from the body to the ground if that frame is a slow one
                    int left = 6;
                    void Look(CameraRig r)
                    {
                        resting = (Company)p.Data;
                        FrontierRoot.Arrive(r, PoseInside(resting, r.Pose, far), 0, resting.tile);
                        if (--left > 0) waiting += Look;
                    }

                    Look(rig);
                }
            });
            Debug.Log($"[Why] FrontierCompaniesLayer: {companies.Count} companies, {links.Count} links, {(farLarge.Indices + farRest.Indices) / 3} lights, {closeLights.Indices / 3} in an opened one");
            int before = closeLights.BeforeStaff;
            staffFrom = before;
            farLarge = farRest = shellLarge = shellRest = closeLights = closeShell = null;
        }

        int staffFrom;

        void OnDestroy()
        {
            FrontierState.PickedChanged -= OnPicked;
            HqShowcase = false;
            if (instance == this) instance = null;
            if (data != null) Destroy(data);
            if (lifeTexture != null) Destroy(lifeTexture);
        }

        static Texture2D Table(string name, int wide, int high) => new Texture2D(wide, high, TextureFormat.RGBAFloat, false, true)
        {
            name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
        };

        /// <summary>The dark body that hides what is behind it, or (grown by some pixels, drawn first) the line round it.</summary>
        static Material Dark(string name, float grow)
        {
            Material m = new Material(Shader.Find("Why/FrCompany")) { name = name, renderQueue = grow > 0 ? 2049 : 2050 };
            m.SetShaderPassEnabled("SRPDefaultUnlit", false);
            m.SetFloat(GrowId, grow);
            return m;
        }

        static Material Lit(string name)
        {
            Material m = new Material(Shader.Find("Why/FrCompany")) { name = name, renderQueue = 2900 };
            m.SetShaderPassEnabled("UniversalForward", false);
            return m;
        }

        // ---------------------------------------------------------------- finding, flying

        IEnumerable<Pick> All()
        {
            foreach (Company c in byRank) yield return c.Pick;
        }

        /// <summary>The company of an id ("coca_cola") or a name ("Coca-Cola", or a part of it: "Google"); the largest when several fit.</summary>
        public static bool Find(string idOrName, out Pick pick)
        {
            pick = null;
            if (instance == null || string.IsNullOrWhiteSpace(idOrName)) return false;
            Company best = instance.byId.TryGetValue(idOrName, out Company c) ? c : null;
            for (int loose = 0; loose < 3 && best == null; loose++)
            {
                foreach (Company d in instance.companies)
                {
                    int found = d.name.IndexOf(idOrName, StringComparison.OrdinalIgnoreCase);
                    bool fits = loose > 0 ? found == 0 || loose > 1 && found > 0 : found == 0 && (idOrName.Length == d.name.Length || idOrName.Length == d.Short.Length);
                    if (fits && (best == null || d.Rank < best.Rank)) best = d;
                }
            }

            pick = best?.Pick;
            return best != null;
        }

        /// <summary>The height a body's middle has once the camera stands at a distance (the lands flatten as it comes down).</summary>
        Vector3 Settled(Company c, float distance)
        {
            return At(c, FrontierRoot.LiftAt(distance));
        }

        Vector3 At(Company c, float lift)
        {
            Vector2 centre = land.Centre(c.tile);
            float g = land.Grow(c.tile), y = FrontierLaw.Shown(c.Steps) * FrontierLaw.StepHeight * lift;
            Vector3 p = new Vector3(centre.x + c.bu * g, Mathf.Max(y, c.Body.Scale * 0.9f * FrontierRoot.True), centre.y + c.bv * g);
            return FrontierGlobe.Wrap(p, FrontierGlobe.Globe, FrontierGlobe.Spin);
        }

        /// <summary>Where the eye rests on a body, from its middle: between the crown and the ends of its arms.</summary>
        static float Rest(Company c) => 0.5f * (c.Body.Top - c.Body.Reach) * 0.8f;

        /// <summary>
        /// How the camera looks into a body, and how much more of the screen the card takes than the ruler across from it. On a screen held
        /// upright the body stands between the words at the head and the card: so far down these reach, and so far up a card with three lines
        /// of text, and with every line more, each of about so many letters (in pixels of a screen 1080 wide).
        /// </summary>
        const float InsidePitch = 25, CardPx = 210, HeadPx = 450, TallCardPx = 1112, LinePx = 42, LineLetters = 44;

        CameraPose PoseInside(Company c, CameraPose from, float far)
        {
            float cos = Mathf.Cos(InsidePitch * Mathf.Deg2Rad), sin = Mathf.Sin(InsidePitch * Mathf.Deg2Rad);
            GraphRoot root = GraphRoot.Instance;
            float aspect = root != null ? root.Rig.Cam.aspect : 1.78f;
            // as tall as the frame has room for, and on a screen held upright as wide
            float tall = ((c.Body.Top + c.Body.Reach) * cos + 1.7f * c.Body.Scale * sin) / 0.62f, wide = 3.4f * c.Body.Scale / aspect, above = 0, rim = 0;
            bool upright = FrontierState.Picked != null && aspect < 1;
            if (upright)
            {
                float high = Screen.height / ScreenLayout.UiScale, card = TallCardPx + LinePx * Mathf.Max(0, Lines(Write(c.Pick).Text) - 3), slope = 2 / root.Rig.Cam.projectionMatrix[1, 1];
                rim = 0.55f * c.Body.Scale * sin;   // so much lower hangs its near edge
                tall = ((c.Body.Top - c.Body.Bottom) * cos + rim) / (slope * Mathf.Max(0.1f, 1 - (HeadPx + card) / high));
                above = 0.5f * slope * (card - HeadPx) / high;
            }

            from.Distance = Mathf.Max(0.03f, Mathf.Max(tall, wide) * far);
            FrontierRoot.Pretend(c.tile, from.Distance);
            Vector3 p = Settled(c, from.Distance);
            FrontierRoot.Restore();
            p.y += Rest(c);
            // the card of what is picked takes the right edge of a wide screen: the body stands in the middle of the rest
            float aside = FrontierState.Picked != null ? CardPx / 1304f * Mathf.InverseLerp(1.2f, 1.6f, aspect) : 0;
            float below = (0.5f * (c.Body.Top + c.Body.Bottom - rim / cos) - Rest(c)) / from.Distance, before = 0;
            if (upright) before = Mathf.Clamp((above * (1 - below * sin) - below * cos) / (sin - above * cos), 0, 0.95f * HoldUpright * c.Body.Scale / from.Distance);
            from.Target = FrontierRoot.ToWorld(p) + Quaternion.Euler(0, from.Yaw, 0) * new Vector3(0.5f * aside, 0, -before) * from.Distance;
            from.Pitch = InsidePitch;
            return from;
        }

        /// <summary>About how many lines a text takes on a screen held upright.</summary>
        static int Lines(string text)
        {
            int n = 0;
            foreach (string part in text.Split('\n')) n += Mathf.CeilToInt(part.Length / LineLetters);
            return n;
        }

        void GoInside(Company c)
        {
            GraphRoot root = GraphRoot.Instance;
            if (root == null) return;
            CameraPose p = PoseInside(c, root.Rig.Pose, 1);
            FrontierRoot.Arrive(root.Rig, p, 2.4f, c.tile);
        }

        // the camera may rest on a body as it rests on the ground: the target of a view into one stays up there
        float Perch(Vector3 world, float under)
        {
            if (resting == null) return under;
            Vector3 p = FrontierRoot.ToFrontier(world), b = at[resting.Index];
            float reach = Hold(resting) * resting.Body.Scale, dx = b.x - p.x, dz = b.z - p.z;
            return dx * dx + dz * dz > reach * reach ? under : FrontierRoot.ToWorld(new Vector3(p.x, b.y + Rest(resting), p.z)).y;
        }

        /// <summary>
        /// How far from a body's middle, in units of its shape, the camera's target still belongs to it. On a screen held upright one looks
        /// at a place well before the body, so that it stands above its card.
        /// </summary>
        float Hold(Company c) => ScreenLayout.IsPortrait && (c == picked || c == resting) ? HoldUpright : HoldWide;

        const float HoldWide = 1.7f, HoldUpright = 6;

        /// <summary>The body the camera's target is at: over its place, and nearer to its height than to the ground's.</summary>
        Company RestingOn(Vector3 focus)
        {
            Company found = null;
            float nearest = HoldWide * HoldWide;
            foreach (Company c in companies)
            {
                Vector3 b = at[c.Index];
                float dx = b.x - focus.x, dz = b.z - focus.z, off = (dx * dx + dz * dz) / (c.Body.Scale * c.Body.Scale), hold = Hold(c);
                if (off >= (hold > HoldWide ? hold * hold : nearest)) continue;
                float ground = land.GroundAt(new Vector2(focus.x, focus.z));
                if (focus.y < Mathf.Lerp(ground, b.y + Rest(c), 0.6f)) continue;
                if (hold > HoldWide) return c;
                nearest = off;
                found = c;
            }

            return found;
        }

        // the wheel goes to the body under the pointer, not to the land behind it
        Vector3? Touch(Ray ray, Vector3? ground)
        {
            Vector3 from = FrontierRoot.ToFrontier(ray.origin), way = FrontierRoot.Transform.InverseTransformDirection(ray.direction);
            float nearest = float.MaxValue;
            foreach (Company c in companies)
            {
                if (life[c.Index].x < 0.5f || px[c.Index] < 20) continue;
                Vector3 b = at[c.Index] - from;
                float along = Vector3.Dot(b, way);
                if (along <= 0 || along >= nearest || (b - way * along).sqrMagnitude > c.Body.Scale * c.Body.Scale) continue;
                nearest = along;
            }

            return nearest < float.MaxValue ? FrontierRoot.ToWorld(from + way * nearest) : ground;
        }

        // ---------------------------------------------------------------- one frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (at == null || !FrontierRoot.Ready) return;
            bool here = FrontierRoot.Presence > 0.01f;
            if (!here)
            {
                farLargeOn.enabled = farRestOn.enabled = shellLargeOn.enabled = shellRestOn.enabled = lineLargeOn.enabled = lineRestOn.enabled = linksOn.enabled = false;
                foreach (Opened s in slots) s.LineOn.enabled = s.ShellOn.enabled = s.LightsOn.enabled = false;
                return;
            }

            if (waiting != null)
            {
                Action<CameraRig> act = waiting;
                waiting = null;
                act(rig);
            }

            // pixels are those of a screen of 1080 lines, so a finer one shows the same picture
            float dt = GraphTime.Delta, dot = ScreenLayout.UiScale, wide = FrontierRoot.PixelsAtOne / dot;
            Lens lens = FrontierState.Lens;
            FrontierState.Ease(ref level, lens == Lens.Money, lens == Lens.People ? 0.72f : lens == Lens.Future ? 0.45f : lens == Lens.Power ? 0.4f : 0.5f, 1.6f);
            // the values are today's: earlier they were not these, later nobody knows
            float year = FrontierRoot.Year, today = Mathf.InverseLerp(2022.5f, 2024.8f, year) * Mathf.Lerp(1, 0.35f, Mathf.InverseLerp(2027, 2032, year));
            Vector3 eye = FrontierRoot.ToFrontier(rig.Cam.transform.position);
            hovered = FrontierPicks.Hovered?.Data as Company;
            Company first = null, second = null;
            float firstPx = OpenFromPx, secondPx = OpenFromPx, d = FrontierRoot.Distance;
            // where the whole world is in sight a dozen, and the first of each land; on the way down those of a land that are large enough to see
            float near = Mathf.InverseLerp(5.6f, 3.6f, d), need = Mathf.Lerp(16, 21, Mathf.InverseLerp(4f, 2.6f, d));
            Vector2 half = 0.5f / dot * new Vector2(rig.Cam.pixelWidth, rig.Cam.pixelHeight);
            for (int i = 0; i < companies.Count; i++) at[i] = At(companies[i], land.Lift);
            resting = d < 3.2f ? RestingOn(FrontierRoot.ToFrontier(rig.Pose.Target)) : null;
            bool within = opened > 0.3f, rest = false, flat = !rig.Cam.stereoEnabled;
            drawn = 0;
            Matrix4x4 view = rig.Cam.projectionMatrix * rig.Cam.worldToCameraMatrix * FrontierRoot.Transform.localToWorldMatrix;
            Choose(view, d, lens, dt);
            foreach (Company c in byRank)
            {
                int i = c.Index;
                float away = (at[i] - eye).magnitude, p = px[i] = c.Body.Scale * wide / Mathf.Max(1e-4f, away);
                Vector4 v = life[i];
                bool there = v.x > 0.5f, own = c == picked, tie = tied[i], hq = HqShowcase && HqLeaders.Contains(c.id);
                bool looked = own || c == hovered || c == resting || hq;
                spot[i] = On(view, at[i], half);
                broad[i] = p * Stretch(spot[i] / wide);
                bool seen = looked || tie || Asked(c, lens) && !FrontierSky.Is(FrontierState.Picked) && (c.Rank < 5 || c.LandRank == 0 && p > 5 || near > 0 && p > (c.LandRank < 5 ? Mathf.Lerp(16, 7, near) : need) * (there ? 1 : 1.12f));
                if (!looked && (p > AsidePx * (there ? 1 : 0.85f) || away < 0.5f * d || within && !tie && p > 12)) seen = false;
                // one that the frame's edge would cut stays out of it
                if (!looked && flat && p > 30 && !(Framed(view, at[i], 1) && Framed(view, at[i] + Vector3.up * (1.1f * c.Body.Top), 1))) seen = false;
                // where two would cover each other, the smaller waits until the camera comes closer
                if (seen && !looked && !tie && (Covered(i, there ? 0.62f : 0.76f) || Before(i, eye, there ? 0.7f : 0.85f))) seen = false;
                if (seen) taken[drawn++] = i;
                v.x = Mathf.MoveTowards(v.x, seen && today > 0.01f ? 1 : 0, dt * 2.2f);
                float light = picked == null ? (hq ? 1.15f : level) : own || tie ? Mathf.Max(level, 0.95f) : 0.12f;
                if (c == hovered) light = Mathf.Max(light * 1.3f, 0.9f);
                if (p > OpenFromPx) light = Mathf.Lerp(light, Mathf.Max(light, 1), Mathf.InverseLerp(OpenFromPx, OpenPx, p));
                v.y = Mathf.MoveTowards(v.y, light * today, dt * 2.2f);
                v.z = 0;
                v.w = Mathf.MoveTowards(v.w, own || lens == Lens.Money ? 1 : 0.35f, dt * 1.5f);
                life[i] = v;
                Vector4 seat = life[companies.Count + i];
                // from afar every body in sight has its thread: it floats over other lands than its own
                seat.x = Mathf.MoveTowards(seat.x, looked || tie || picked == null && (chosen[i] && !crowded[i] || seen && d > ThreadsFrom) ? 1 : 0, dt * 2);
                life[companies.Count + i] = seat;
                if (v.x > 0 && !Large(c)) rest = true;
                if (!looked || p <= secondPx || v.x < 0.5f || !Framed(view, at[i], 1 + p / half.y)) continue;
                if (p > firstPx)
                {
                    second = first;
                    secondPx = Mathf.Max(OpenFromPx, firstPx);
                    first = c;
                    firstPx = p;
                }
                else
                {
                    second = c;
                    secondPx = p;
                }
            }

            Open(first, second, dt);
            // the land behind an opened body steps back: one looks at what is in it
            FrontierGroundLayer.Dim(this, Mathf.Lerp(1, LandBehind, Mathf.SmoothStep(0, 1, opened)));
            lifeTexture.SetPixelData(life, 0);
            lifeTexture.Apply(false);
            crown = Mathf.MoveTowards(crown, picked != null ? 1 : 0, dt * 2);
            float threads = Mathf.Max(FrontierRoot.True, Mathf.InverseLerp(5f, 3.4f, d) * Mathf.Lerp(0.35f, 1, Mathf.InverseLerp(0.3f, 1f, d)));
            threads = Mathf.Max(threads, Mathf.InverseLerp(ThreadsFrom, 5f, d)); // which body has one is chosen above, also while one is picked
            Shader.SetGlobalVector(LookId, new Vector4(picked?.Index ?? -1, crown, threads, Mathf.InverseLerp(4.5f, 7.5f, d)));

            bool large = today > 0.01f;
            farLargeOn.enabled = shellLargeOn.enabled = lineLargeOn.enabled = large;
            farRestOn.enabled = shellRestOn.enabled = lineRestOn.enabled = rest;
            ties = Mathf.MoveTowards(ties, picked != null ? 1 : 0, dt * 2);
            linksOn.enabled = picked != null && ties > 0.01f;
            // looking into a body, one looks at what is in it
            if (linksOn.enabled) FrontierFlows.SetAlpha(linksMaterial, ties * (1 - 0.8f * opened));
            PlaceNames(rig, view, half);
            PlaceInside(rig, first);
            if (!worded) return;
            int o = insideOf.Index;
            // seen from above the near side of its rim hangs lower than its foot
            float low = On(view, at[o] + Vector3.up * insideOf.Body.Bottom, half).y - broad[o].x * Mathf.Max(0, Mathf.Sin(rig.Pose.Pitch * Mathf.Deg2Rad));
            float top = On(view, at[o] + Vector3.up * insideOf.Body.Top, half).y;
            filled = new Rect(half.x + spot[o].x - broad[o].x, half.y + low, 2 * broad[o].x, Mathf.Max(1, top - low));
        }

        /// <summary>Whether a lens asks about a company: Power about those a state holds, Attention about those that sell what people look at, the others about all.</summary>
        static bool Asked(Company c, Lens lens) =>
            lens == Lens.Power ? FrontierRoot.Between > 0.5f && FrontierRoot.Measure == Measure.Power && (c.state >= 0.05f || c.stateAssumed) : lens != Lens.Attention || Watched.IsMatch(c.industry ?? "");

        static readonly System.Text.RegularExpressions.Regex Watched = new System.Text.RegularExpressions.Regex("advertising|social media|streaming|games", System.Text.RegularExpressions.RegexOptions.IgnoreCase);

        /// <summary>Whether a place is in the frame, or no farther outside than so many times its half.</summary>
        static bool Framed(in Matrix4x4 view, Vector3 p, float reach)
        {
            float w = (view.m30 * p.x + view.m31 * p.y + view.m32 * p.z + view.m33) * reach;
            return w > 0 && Mathf.Abs(view.m00 * p.x + view.m01 * p.y + view.m02 * p.z + view.m03) < w
                && Mathf.Abs(view.m10 * p.x + view.m11 * p.y + view.m12 * p.z + view.m13) < w;
        }

        /// <summary>Whether a body would stand over one of those already drawn, by a share of the sum of their half widths.</summary>
        bool Covered(int i, float share)
        {
            for (int k = 0; k < drawn; k++)
            {
                if (Over(i, taken[k], share)) return true;
            }

            return false;
        }

        /// <summary>Whether a body stands before the picked one, or before one that is tied to it.</summary>
        bool Before(int i, Vector3 eye, float share)
        {
            for (int k = 0; k < lits; k++)
            {
                if (Over(i, lit[k], share) && (at[i] - eye).sqrMagnitude < (at[lit[k]] - eye).sqrMagnitude) return true;
            }

            return false;
        }

        bool Over(int i, int o, float share)
        {
            float x = Mathf.Abs(spot[i].x - spot[o].x) / (share * (broad[i].x + broad[o].x));
            if (x >= 1) return false;
            float y = Mathf.Abs(spot[i].y - spot[o].y) / (share * (broad[i].y + broad[o].y));
            return x * x + y * y < 1;
        }

        /// <summary>How much larger a ball shows at the side of the frame than in its middle, across and up; its place from the middle in shares of the picture's distance.</summary>
        static Vector2 Stretch(Vector2 off)
        {
            off = Vector2.ClampMagnitude(off, 2);
            float x = 1 + off.x * off.x, y = 1 + off.y * off.y;
            return Mathf.Sqrt(x + y - 1) * new Vector2(Mathf.Sqrt(x), Mathf.Sqrt(y));
        }

        /// <summary>Where a place is on the screen, in pixels from its middle; far off when it is behind the eye.</summary>
        static Vector2 On(in Matrix4x4 view, Vector3 p, Vector2 half)
        {
            float w = view.m30 * p.x + view.m31 * p.y + view.m32 * p.z + view.m33;
            if (w < 1e-4f) return new Vector2(1e6f, 1e6f);
            return new Vector2((view.m00 * p.x + view.m01 * p.y + view.m02 * p.z + view.m03) / w * half.x, (view.m10 * p.x + view.m11 * p.y + view.m12 * p.z + view.m13) / w * half.y);
        }

        /// <summary>
        /// The few that get a name and a thread to their seat: the largest in the frame. Three to five, so that they leave room for
        /// what the lens tells; none in a year whose companies nobody knows, and none where the whole world is asked about money.
        /// </summary>
        void Choose(in Matrix4x4 view, float d, Lens lens, float dt)
        {
            if ((sinceChosen += dt) < 0.2f) return;
            Belong(FrontierRoot.Between < 0.5f);
            int room = FrontierRoot.Year > 2031 ? 0 : lens == Lens.Money ? d > 5 ? 0 : d > 3.6f ? 3 : 5 : lens == Lens.People ? 5 : lens == Lens.Future || FrontierRoot.Between < 0.5f ? 0 : 3, n = 0;
            foreach (Company c in byRank)
            {
                int i = c.Index;
                bool fits = room > 0 && life[i].x > 0.6f && px[i] > 5 && Framed(view, at[i], 0.97f), among = fits && n < room;
                // over a land, one whose name finds no room leaves its turn to the next
                if (among && (d > 3.6f || !crowded[i])) n++;
                // one that is no longer among them keeps its name a second longer, so names do not flicker
                unnamed[i] = among ? 0 : unnamed[i] + sinceChosen;
                chosen[i] = among || chosen[i] && fits && unnamed[i] < 1.2f;
            }

            sinceChosen = 0;
        }

        bool landed;

        /// <summary>From afar a body hangs over another land than its own on the screen: there its name says where it belongs, "TSMC, Taiwan". America's have the land below them.</summary>
        void Belong(bool say)
        {
            LabelSystem labels = GraphRoot.Instance != null ? GraphRoot.Instance.Labels : null;
            if (landed == say || labels == null || picked != null) return;
            landed = say;
            foreach (Company c in companies)
            {
                if (c.zone == "USA" || worded && c == insideOf) continue;
                string text = say ? c.Short + ", " + land.Zones[c.Zone].name : c.Short;
                labels.SetText(names[c.Index], text);
                nameEm[c.Index] = Em(text);
            }
        }

        /// <summary>The two bodies that stand largest on the screen open; one that leaves closes before its place is given away.</summary>
        void Open(Company first, Company second, float dt)
        {
            opened = 0;
            for (int i = 0; i < slots.Length; i++)
            {
                Opened s = slots[i];
                bool stay = s.Company != null && (s.Company == first || s.Company == second);
                float want = stay ? Mathf.InverseLerp(OpenFromPx, OpenPx, px[s.Company.Index]) : 0;
                s.Open = Mathf.MoveTowards(s.Open, want, dt * 1.6f);
                if (!stay && s.Open <= 0)
                {
                    Company next = first != null && !Has(first) ? first : second != null && !Has(second) ? second : null;
                    if (next != s.Company) Give(s, next);
                }

                bool on = s.Company != null && s.Open > 0;
                s.LineOn.enabled = s.ShellOn.enabled = s.LightsOn.enabled = on;
                if (!on) continue;
                life[s.Company.Index].z = s.Open;
                opened = Mathf.Max(opened, s.Open);
                Vector3 b = at[s.Company.Index];
                s.Lights.SetFloat(FootId, Mathf.Max(0, land.GroundAt(new Vector2(b.x, b.z))));
            }
        }

        bool Has(Company c)
        {
            foreach (Opened s in slots)
            {
                if (s.Company == c) return true;
            }

            return false;
        }

        void Give(Opened s, Company c)
        {
            s.Company = c;
            if (c == null) return;
            s.Shell.SetFloat(BodyId, c.Index);
            s.Line.SetFloat(BodyId, c.Index);
            s.Lights.SetFloat(BodyId, c.Index);
            int most = handheld ? MostStaff / 3 : MostStaff;
            int staff = Mathf.Clamp(Mathf.CeilToInt((float)(c.employees / FrontierCompanyBody.NearStaff) * (handheld ? 0.34f : 1)), 3, most);
            s.Mesh.SetSubMesh(0, new SubMeshDescriptor(0, staffFrom + 3 * staff) { bounds = FrontierCompanyBody.Build.Everywhere }, MeshUpdateFlags.DontRecalculateBounds);
        }

        // ---------------------------------------------------------------- names

        void Names()
        {
            names = new LabelSpec[companies.Count];
            foreach (Company c in companies)
            {
                nameEm[c.Index] = Em(c.Short);
                names[c.Index] = FrontierLabels.Add(this, new LabelSpec
                {
                    Text = c.Short, Priority = Weight(c), Rank = (float)c.value, SizePx = c.Rank < 5 ? 14 : 13, Align = TextAlignmentOptions.Center,
                    Color = GraphStyle.Text, Plate = Behind, Fallbacks = new Vector2[3]
                }, c.tile, c.bu, c.bv, c.Steps, 0, 0, float.PositiveInfinity, () => Named(c));
            }

            FrontierLabels.Publish(this);
        }

        /// <summary>What stands behind words, so that they read over lights.</summary>
        static readonly Color Behind = new Color(0.004f, 0.006f, 0.012f, 0.86f);

        /// <summary>The words of the body one looks into go before every other name: they are what the view is about.</summary>
        const float Subject = 90;

        static float Weight(Company c) => 3.4f - c.Rank * 0.01f;

        float Importance(Company c) => worded && c == insideOf ? Subject + 5 : c == picked ? 5 : Weight(c);

        bool Named(Company c) => Wanted(c) && !crowded[c.Index];

        bool Wanted(Company c)
        {
            int i = c.Index;
            if (life[i].x < 0.6f || !(FrontierRoot.Here || GraphRoot.Instance.TourActive && FrontierRoot.Distance < 15)) return false; // from the clock they are lights, no names
            // on a screen held upright the card right under an opened body names it, and its name would lie on its gold
            if (c == picked && worded && c == insideOf && ScreenLayout.IsPortrait) return false;
            if (c == picked || c == hovered || (HqShowcase && HqLeaders.Contains(c.id))) return true;
            if (picked != null) return tied[i];
            return opened > 0.3f ? life[i].z > 0 : chosen[i];
        }

        static readonly Vector2[] places = new Vector2[4];
        static readonly float[] costs = new float[4], covers = new float[4];

        /// <summary>How deep (in pixels, and a few more) a name may lie on another body before it waits for more room; one that is tied to the picked one matters more.</summary>
        const float MostCovered = 9, MostTied = 14;

        /// <summary>
        /// A name stands just over the crown, however large the body is on the screen, or under it, or beside it (from afar beside
        /// it first): wherever it covers no other body and no other name. Where there is no such place it waits until the camera
        /// comes closer, for on another's body it would name the wrong one. The name of an opened body stays in the frame when
        /// its crown leaves it.
        /// </summary>
        void PlaceNames(CameraRig rig, in Matrix4x4 view, Vector2 half)
        {
            // names are larger on a phone held upright; the label system counts their offsets in its own pixels
            float back = Mathf.Sin(rig.Pose.Pitch * Mathf.Deg2Rad), ui = LabelSystem.UiScale / ScreenLayout.UiScale;
            bool moved = false;
            named = 0;
            for (int r = -1; r < byRank.Count; r++)
            {
                Company c = r < 0 ? picked : byRank[r];
                if (c == null || r >= 0 && c == picked) continue;
                int i = c.Index;
                if (!Wanted(c))
                {
                    crowded[i] = false;
                    continue;
                }

                LabelSpec s = names[i];
                bool open = c == insideOf && worded;
                float most = roled[i] ? MostTied : MostCovered;
                Vector2 b = broad[i];
                // half its width and height; and half the width the label system reckons with
                float wide = 0.5f * nameEm[i] * s.SizePx * ui, tall = (open ? 26 : roled[i] ? 16 : 8) * ui;
                Vector3 size = new Vector3(wide, tall, Mathf.Max(wide, 0.5f * s.Width * ui));
                float crown = On(view, at[i] + Vector3.up * c.Body.Top, half).y - spot[i].y, rim = On(view, at[i] + Vector3.up * c.Body.Bottom, half).y - spot[i].y;
                // over an opened body it leaves room for the chief, the board's ring and the body's drift; seen from above a body ends
                // not at its crown but at the far edge of its bell, and below at the near one
                float bell = back * b.x, over = Mathf.Max(crown + b.y * ((open ? 0.12f : 0) + 0.24f * back), 0.92f * Mathf.Sqrt(crown * crown + bell * bell)) + tall + 3 * ui;
                if (open) over = Mathf.Min(over, half.y - spot[i].y - tall - 8 * ui);
                places[0] = new Vector2(0, over);
                places[1] = new Vector2(0, (open ? crown - 0.30f * back * b.y : Mathf.Min(rim - 0.72f * back * b.y, -0.92f * bell)) - tall - 4 * ui);
                places[2] = new Vector2(b.x * 1.04f + wide + 7 * ui, 0);
                places[3] = new Vector2(-places[2].x, 0);
                for (int k = 0; k < 4; k++)
                {
                    covers[k] = open ? 0 : Covering(i, spot[i] + places[k], size, half, ui);
                    // from afar beside, closer over; and where it stood before, unless another is much better
                    costs[k] = covers[k] + (open ? k : (b.x < 24 ? k < 2 ? 5 + k : 2 * k - 4 : 2 * k) - (place[i] == k ? 5 : 0));
                }

                // the best place, then the others from good to bad: the first may be taken by another part's name or a panel
                for (int n = 0; n < 4; n++)
                {
                    int best = 0;
                    for (int k = 1; k < 4; k++)
                    {
                        if (costs[k] < costs[best]) best = k;
                    }

                    costs[best] = float.PositiveInfinity;
                    Vector2 to = places[best] / ui;
                    if (n > 0)
                    {
                        if (covers[best] > most) to = s.PixelOffset;
                        moved |= (s.Fallbacks[n - 1] - to).sqrMagnitude > 1;
                        s.Fallbacks[n - 1] = to;
                        continue;
                    }

                    crowded[i] = c != picked && c != hovered && covers[best] > most + (crowded[i] ? -3 : 3);
                    if (crowded[i]) break;
                    place[i] = best;
                    namedAt[named] = spot[i] + places[best];
                    namedHalf[named++] = size;
                    moved |= (s.PixelOffset - to).sqrMagnitude > 1;
                    s.PixelOffset = to;
                }
            }

            if (moved) GraphRoot.Instance.Labels.MarkDirty();
        }

        /// <summary>
        /// What a name of this half size would cover at a place of the screen: how deep it would lie on another body (on a dim one
        /// it matters less); another name, the frame's edge or the view's title more than any body.
        /// </summary>
        float Covering(int own, Vector2 at, Vector3 size, Vector2 half, float ui)
        {
            const float Never = 60;
            float wide = size.x, tall = size.y;
            // the title and the search field stand in the frame's upper edge: the label system would hold only a name's middle line clear of them
            float left = at.x - wide + half.x, above = half.y - at.y - tall;
            if (left < 0 || left + 2 * wide > 2 * half.x || above < 0 || above + 2 * tall > 2 * half.y) return Never;
            if (above < 118 && left < 650 || above < 62 && Mathf.Abs(at.x) < wide + 214) return Never;
            for (int t = 0; t < named; t++)
            {
                Vector3 other = namedHalf[t];
                float x = Mathf.Abs(at.x - namedAt[t].x), y = Mathf.Abs(at.y - namedAt[t].y);
                if (x < wide + other.x + 6 * ui && y < tall + other.y + 2 * ui || x < size.z + other.z + 9 * ui && y < 24 * ui) return Never;
            }

            float sum = 0;
            for (int t = 0; t < drawn; t++)
            {
                int o = taken[t];
                Vector2 b = broad[o];
                float x = Mathf.Max(0, Mathf.Abs(at.x - spot[o].x) - wide), y = Mathf.Max(0, Mathf.Abs(at.y - spot[o].y) - tall);
                if (x >= b.x || y >= b.y || o == own || life[o].x < 0.3f || px[o] < 5) continue;
                y *= b.x / b.y;
                float deep = b.x - Mathf.Sqrt(x * x + y * y);
                // to touch it is nothing, to lie on it is much
                if (deep > 0) sum += (picked != null && !tied[o] && o != picked.Index ? 0.15f : 1) * (deep < 4 ? 0.5f * deep : 3 + deep);
            }

            return sum;
        }

        // ---------------------------------------------------------------- words in an opened body

        const int InStaff = 0, InWant = 1, InFear = 2, InState = 3, InOwn = 4;

        bool worded;
        Rect filled;   // the room on the screen of the body looked into

        /// <summary>Whether one looks into an opened body: its own words stand beside it, and those of the land wait.</summary>
        internal static bool Within => instance != null && instance.worded;

        /// <summary>The id of the company one looks into, null if none.</summary>
        internal static string Into => Within ? instance.insideOf.id : null;

        /// <summary>Half the room of a short name.</summary>
        static readonly Vector2 NameRoom = new Vector2(40, 12);

        /// <summary>Whether a name in the middle of that place of the screen (in pixels) would be written on that body.</summary>
        internal static bool Hides(Vector2 pixel) => Within && ((pixel / ScreenLayout.UiScale - instance.filled.center) / (0.5f * instance.filled.size + NameRoom)).sqrMagnitude < 1;

        void WriteInside(Company c)
        {
            insideOf = c;
            LabelSystem labels = GraphRoot.Instance != null ? GraphRoot.Instance.Labels : null;
            if (labels == null) return;
            if (c == null)
            {
                inside = null;
                labels.Clear(insideLabels);
                return;
            }

            LabelSpec Word(string text, Color color, float priority) => new LabelSpec
            {
                Text = text, Color = color, SizePx = 13, Priority = Subject + priority, Fixed = true, OnTop = true, Hidden = true, Plate = Behind, Fallbacks = new Vector2[2]
            };
            inside = new[]
            {
                c.employees > 0 ? Word(FrontierLaw.Short(c.employees) + " people work in it", GraphStyle.Text, 4.6f) : null,
                Word("buyers want " + Need(c.want) + ", ≈" + Percent(c.desire), GraphStyle.Text, 4.8f),
                Word("buyers fear " + Need(c.fear) + ", ≈" + Percent(1 - c.desire), GraphStyle.Text, 4.7f),
                c.state > 0 ? Word(c.stateAssumed ? "steel: " + c.stateBy + " controls it" : "steel: " + c.stateBy + "'s " + Percent(c.state) + c.stateOf, Color.Lerp(FrontierLaw.State, Color.white, 0.35f), 4.5f) : null,
                !c.income.HasValue ? Word("what it keeps\nis not published", GraphStyle.Text, 4.65f) : Word(c.Spike > 0 ? "gold: it keeps " + (c.Beside > 0 ? "≈" : "") + FrontierLaw.Money(c.Spike * 1e9, 2) + " a year\nbeyond the ordinary" : c.Beside > 0 ? "little of its profit\ncomes from its work" : c.income.Value >= 0 ? "it keeps nothing\nbeyond the ordinary"
                    : "it loses " + FrontierLaw.Money(-c.income.Value * 1e9, 2) + " a year:\nits owners feed it", c.Spike > 0 ? FrontierLaw.Gilt : GraphStyle.Text, 4.65f)
            };
            List<LabelSpec> all = new List<LabelSpec>();
            foreach (LabelSpec s in inside)
            {
                if (s != null) all.Add(s);
            }

            labels.Replace(insideLabels, all);
        }

        /// <summary>The words over an opened body: its name, who runs it, and who can replace them.</summary>
        static string Crown(Company c)
        {
            return $"<size=118%>{c.Short}</size>\n<color=#CDD3DF>{c.ceo}, {Role(c)}</color>\n<size=92%><color=#A3ABBC>{Ring(c)}</color></size>";
        }

        static string Ring(Company c) => string.IsNullOrEmpty(c.ring) ? "chosen by its board" : c.ring;

        // the research adds a word or two after the role ("president; Liao Lin is chair", "chief executive since 23 November 2026")
        static string Role(Company c)
        {
            string role = c.ceoRole ?? "";
            foreach (string stop in new[] { ";", ",", " (", " since" })
            {
                int i = role.IndexOf(stop, StringComparison.Ordinal);
                if (i > 0) role = role.Substring(0, i);
            }

            return role.Length > 0 ? role : "chief executive";
        }

        static string Percent(float share) => Mathf.RoundToInt(100 * share) + "%";
        static string Need(string key) => (key ?? "").Replace('_', ' ');

        /// <summary>The words of the body one looks into, each beside what it names.</summary>
        void PlaceInside(CameraRig rig, Company c)
        {
            Company now = c != null && px[c.Index] > 0.9f * OpenPx && life[c.Index].z > 0.7f && (picked == null || picked == c) ? c : null;
            if (now != null && now != insideOf)
            {
                if (worded) Crowned(false);
                WriteInside(now);
            }

            if (inside == null) return;
            bool on = now != null && now == insideOf;
            if (on != worded) Crowned(on);
            Vector3 right = FrontierRoot.Transform.InverseTransformDirection(rig.Cam.transform.right);
            right.y = 0;
            right.Normalize();
            FrontierCompanyBody b = insideOf.Body;
            Vector3 p = at[insideOf.Index];
            // from above all heights fall together: then the words stand in rows beside the bell
            float above = Mathf.InverseLerp(0.6f, 0.9f, Mathf.Sin(rig.Pose.Pitch * Mathf.Deg2Rad)), rows = 16 * above;
            float s = b.Scale, turn = (float)(FlowClock.Wrapped * FlowClock.SeamlessRate(0.0062f) + b.Size.y * 7.3f);
            Put(InStaff, on, p + right * (1.02f * s), new Vector2(16, rows), 1);
            Put(InOwn, on, p - right * (1.02f * s), new Vector2(-16, rows), -1);
            // beside its band round the rim
            Put(InState, on, p - right * (0.98f * s) + Vector3.up * Mathf.Lerp(b.Bottom, b.Top, 0.08f), new Vector2(-16, 1.9f * rows), -1);
            // the arms of a wish and those of a fear hang on opposite sides; the body turns, so once in a while they change places
            float a = (turn + 0.5f * insideOf.desire) * 2 * Mathf.PI, lie = Vector3.Dot(new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)), right);
            if (Mathf.Abs(lie) > 0.12f || wantSide == 0) wantSide = lie >= 0 ? 1 : -1;
            Vector3 low = p + Vector3.up * ((b.Bottom - 0.42f * b.Arms.y * s) * (1 - above));
            Put(InWant, on, low + right * (1.06f * s * wantSide), new Vector2(14 * wantSide, -rows), wantSide);
            Put(InFear, on, low - right * (1.06f * s * wantSide), new Vector2(-14 * wantSide, -rows), -wantSide);
        }

        float wantSide;

        /// <summary>Writes over the opened body who runs it, or takes that away again; what it is to a picked one stays.</summary>
        void Crowned(bool on)
        {
            Company c = insideOf;
            int i = c.Index;
            worded = on;
            if (on || !roled[i])
            {
                GraphRoot.Instance.Labels.SetText(names[i], on ? Crown(c) : c.Short);
                nameEm[i] = on ? Mathf.Max(1.18f * Em(c.Short), Em(c.ceo + ", " + Role(c)), 0.92f * Em(Ring(c))) : Em(c.Short);
            }

            names[i].Priority = Importance(c);
            FrontierLabels.Publish(this);   // what is most important is read when the labels are handed over
        }

        void Put(int which, bool on, Vector3 frontier, Vector2 offset, float side)
        {
            LabelSpec s = inside[which];
            if (s == null) return;
            LabelSystem labels = GraphRoot.Instance.Labels;
            if (s.Hidden == on)
            {
                s.Hidden = !on;
                labels.MarkDirty();
            }

            if (!on) return;
            s.Data = FrontierRoot.ToWorld(frontier);
            s.PixelOffset = offset;
            // where a panel covers its place, over the body's rim
            s.Fallbacks[0] = offset - new Vector2(86 * side, 0);
            s.Fallbacks[1] = offset - new Vector2(172 * side, 0);
            s.Align = side >= 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
            labels.MarkDirty();
        }

        // ---------------------------------------------------------------- pointing and picking

        void Points()
        {
            foreach (Company c in companies)
            {
                Company own = c;
                bool When() => life[own.Index].x > 0.5f && level > 0.1f;
                // the names of people in the air keep clear of the bodies that are drawn
                FrontierSky.Bodies[c.Pick] = () => life[own.Index].x * level;
                // the reach of the pointer follows the body's size on the screen, in bands of distance
                float from = 0;
                for (float d = 0.12f; d < 24; d *= 1.7f)
                {
                    float r = Mathf.Clamp(c.Body.Scale * 1304 / (d * 0.8f), 11, 330);
                    FrontierPicks.Add(this, c.Pick, r, from, d, When);
                    from = d;
                }
            }
        }

        void OnPicked(Pick pick)
        {
            Company c = pick?.Kind == Kind ? pick.Data as Company : null;
            if (c == picked) return;
            Rename(null);
            Company last = picked;
            picked = c;
            if (last != null) names[last.Index].Priority = Importance(last);
            ties = 0;
            Array.Clear(tied, 0, tied.Length);
            Array.Clear(crowded, 0, crowded.Length);
            Array.Fill(place, -1);
            lits = 0;
            if (c == null)
            {
                FrontierLabels.Publish(this);
                return;
            }

            FrontierFlows flows = new FrontierFlows();
            lit[lits++] = c.Index;
            foreach (CompanyLink l in links)
            {
                if (l.From != c && l.To != c) continue;
                int other = (l.From == c ? l.To : l.From).Index;
                if (!tied[other]) lit[lits++] = other;
                tied[other] = true;
                Vector3 a = at[l.From.Index], b = at[l.To.Index];
                float far = new Vector2(a.x - b.x, a.z - b.z).magnitude, arc = Mathf.Clamp(0.42f * far, 0.15f, 3f), bow = 0.05f * far * (l.owns ? -1 : 1);
                Vector2 way = new Vector2(b.x - a.x, b.z - a.z) / Mathf.Max(far, 1e-4f);
                FlowEnd from = Rim(l.From, way), to = Rim(l.To, -way);
                // to own is a plain thread; money runs along the other in grey grains
                flows.Thread(from, to, FrontierLaw.State, l.owns ? 2f : 1.3f, l.owns ? 0.7f : 0.30f, FlowRise.Straight, arc, bow, 40);
                if (!l.owns) flows.Packets(from, to, FrontierLaw.Rest, Mathf.RoundToInt(6 + 4 * far), 3.5f + 1.1f * far, 2.8f, 1.5f, FlowRise.Straight, arc, bow);
            }

            Mesh old = linksMesh.sharedMesh;
            linksMesh.sharedMesh = flows.ToMesh("CompanyLinks");
            if (old != null) Destroy(old);
            Rename(c);
            names[c.Index].Priority = Importance(c);
            FrontierLabels.Publish(this);
        }

        /// <summary>Where a thread meets a body: at its skin, on the side it comes from.</summary>
        FlowEnd Rim(Company c, Vector2 way)
        {
            float r = 0.92f * c.Body.Scale / land.Grow(c.tile);
            return FlowEnd.At(c.tile, c.bu + way.x * r, c.bv + way.y * r, c.Steps);
        }

        /// <summary>About how wide a text is, in its own height.</summary>
        static float Em(string text)
        {
            float w = 0;
            foreach (char c in text ?? "") w += c == ' ' ? 0.28f : char.IsUpper(c) ? 0.64f : 0.5f;
            return w;
        }

        /// <summary>Under each tied name, what it is to the picked one; null takes the words away.</summary>
        void Rename(Company c)
        {
            LabelSystem labels = GraphRoot.Instance != null ? GraphRoot.Instance.Labels : null;
            if (labels == null) return;
            foreach (Company other in companies)
            {
                if (!tied[other.Index]) continue;
                string role = null;
                CompanyLink own = null;
                foreach (CompanyLink l in links)
                {
                    if (c == null || !(l.From == c && l.To == other) && !(l.To == c && l.From == other)) continue;
                    if (l.owns) own = l;
                    else role = l.From == c ? "sells to it" : "buys from it";
                }

                // who owns says more than who pays; the card has both
                if (own != null)
                {
                    string part = own.part > 0 ? $"{own.part:0}%" : "a part";
                    role = own.From == c ? $"{c.Short} owns {part}" : $"owns {part} of it";
                }

                roled[other.Index] = role != null;
                nameEm[other.Index] = Mathf.Max(Em(other.Short), 0.85f * Em(role));
                labels.SetText(names[other.Index], role == null ? other.Short : $"{other.Short}\n<size=85%><color=#A6ABB8>{role}</color></size>");
            }
        }

        // ---------------------------------------------------------------- the card

        /// <summary>Its coming years were forecast from its last four quarters: then its card of today says which year its figures are of.</summary>
        static bool Forecast(Company c) => Laws.LawDesk.Today?.FirmOf(c.id)?.salesNow != null;

        static string SoldIn(Company c) => Forecast(c) ? "Sold in its last full year" : "Sold in a year";

        Card Write(Pick pick)
        {
            if (!(pick.Data is Company c)) return null;
            Card card = new Card
            {
                Title = c.name,
                Subtitle = $"{c.industry}, {c.city}" + (c.founded > 0 ? $", since {c.founded}" : ""),
                Accent = FrontierTiers.Color(c.Tier),
                Source = AsOf + " Reported: value, sales, profit, staff. Judged: what it works on, why buyers pay, its temper."
                    + (c.valueKind == "market cap" ? "" : c.valueKind == "estimate" ? " Its value is an estimate." : " Its value is from its last sale of shares.")
                    + (c.stateAssumed ? " How much the state owns is assumed." : "") + (FrontierTiers.Now.Beside(c.id) is { says: { Length: > 0 } } rest ? " " + rest.says : "")
            };
            for (int t = 2, said = 0; t >= 0; t--)
            {
                if (c.Works[t] >= 0.1f) card.Row((said++ == 0 ? "Works on " : "") + (t == 2 ? "knowledge" : t == 1 ? "living things" : "matter"), "≈" + Percent(c.Works[t]), c.Works[t], FrontierTiers.Color((Tier)t));
            }

            double change = c.value2025 > 0 ? c.value / c.value2025 - 1 : 0;
            card.Row(c.value2025 > 0 ? $"Worth, {(change >= 0 ? "up" : "down")} {Percent((float)Math.Abs(change))} since 2025" : "Worth", FrontierLaw.Money(c.value * 1e9, 3));
            string sold = c.revenue > 0 ? FrontierLaw.Money(c.revenue * 1e9, 3) : null;
            if (c.income.HasValue)
            {
                bool kept = c.income.Value >= 0, owns = c.Beside > 0;
                string about = owns ? "≈" : "";   // how much of its profit is work is judged
                if (owns && c.Earned <= 0) card.Row(SoldIn(c), sold);
                // beside what was forecast, which is before or after tax by the firm, this says that it is what was left after it
                else card.Row((kept ? "Left" : "Lost") + (Forecast(c) ? " after tax" : "") + (sold == null ? " in a year" : (kept ? " of " : ", with ") + sold + " sold" + (Forecast(c) ? " in its last full year" : "")), about + FrontierLaw.Money(Math.Abs(c.Earned) * 1e9, 3));
                if (c.Spike > 0) card.Row("Beyond an ordinary 10%", about + FrontierLaw.Money(c.Spike * 1e9, 3), Mathf.Clamp01((float)(c.Spike / c.revenue)), FrontierLaw.Capital);
                else if (kept && !owns) card.Row("Beyond an ordinary 10%", "nothing");
                if (owns) card.Row("Gains beside its work", "≈" + FrontierLaw.Money(c.Beside * 1e9, 3));
            }
            else
            {
                if (sold != null) card.Row(SoldIn(c), sold);
                card.Row("Profit", "not published");
            }

            card.Row("Bought from desire", "≈" + Percent(c.desire), c.desire);
            if (c.employees > 0) card.Row("Employees", FrontierLaw.Short(c.employees, 3));
            card.Text = Said(c, card);
            card.Button("Go inside", () => GoInside(c));
            return card;
        }

        /// <summary>
        /// So many words a card holds; of a longer one the panel keeps only the first sentence (FrontierCardPanel). The first line of its
        /// source takes some of them, and so many rows, fewer on a screen held upright.
        /// </summary>
        const int CardWords = 60, CardRows = 8, TallCardRows = 5;

        /// <summary>The first line of its source, all that is seen of it until it is unfolded.</summary>
        const string AsOf = "As of December 2026; \u2248 judged by AI.";

        /// <summary>
        /// What is said of a company, as much as its card has room for and the most telling first: what it sells and who runs it, its moat,
        /// who can replace the chief (if there is no room, that is told with the source, and over the opened body), and last its temper.
        /// </summary>
        static string Said(Company c, Card card)
        {
            int left = CardWords - Count(AsOf) - Count(card.Title) - Count(card.Subtitle);
            for (int i = 0; i < Mathf.Min(card.Rows.Count, ScreenLayout.IsPortrait ? TallCardRows : CardRows); i++) left -= Count(card.Rows[i].Label) + Count(card.Rows[i].Value);
            bool Fits(string more)
            {
                int n = Count(more);
                if (n > left) return false;
                left -= n;
                return true;
            }

            string said = (string.IsNullOrEmpty(c.sells) ? "" : c.sells + ". ") + c.ceo + (c.Body.Self.w > 1.5f ? " run it" : " runs it");
            left -= Count(said);
            string moat = ChainMoatWords.Sentence(ChainMoatWords.Of(c.id, c.name));
            moat = moat.Length > 0 && Fits(moat) ? "\n" + moat : "";
            string votes = c.chief.Length > 0 ? c.chief : c.stateAssumed ? $"{char.ToUpperInvariant(c.stateBy[0]) + c.stateBy.Substring(1)} controls it and can replace the chief." : null;
            int stop = votes?.IndexOf(". ", StringComparison.Ordinal) ?? -1;
            string first = stop > 0 ? votes.Substring(0, stop + 1) : votes;
            bool whole = votes == null || Fits(votes);
            said += votes == null ? Fits("chosen by its board") ? ", chosen by its board." : "." : whole ? ". " + votes : Fits(first) ? ". " + first : ".";
            if (!whole) card.Source = card.Source.Insert(AsOf.Length, " " + votes);
            // whoever has much to tell leaves its temper out: a card is read in one glance
            string temper = c.Temper.Words;
            return said + (whole && temper.Length > 0 && said.Length + moat.Length <= 150 && Fits(temper + " It judged") ? $" It {temper} (judged)." : "") + moat;
        }

        /// <summary>The words of a text as the panel counts them: a number is none.</summary>
        static int Count(string text)
        {
            int n = 0;
            foreach (string word in (text ?? "").Split(' ', '\n'))
            {
                int i = 0;
                while (i < word.Length && !char.IsLetterOrDigit(word[i])) i++;
                if (i < word.Length && char.IsLetter(word[i])) n++;
            }

            return n;
        }
    }
}
