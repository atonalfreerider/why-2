using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;
using Why.Humans.Social;

namespace Why.Economy.Layers
{
    /// <summary>
    /// The United States' popular people above the economy (Data/social/people.json): a cloud of white cut stones over the
    /// wave, apart from and higher than the gold of capital, sized by their followers and placed by the social graph's own
    /// force-directed layout, and under it the loop of attention and money as four broad roads of cut plates.
    /// <para>Where a popular person is also a capital holder (Jev judged which listed company they found, run or
    /// control), their stone stands with that company (its owners' circle, or its road at the crest when it has no tower),
    /// in a gold ring. Officeholders of the shown year stand at the government's crest edge
    /// (<see cref="HillFoundationLayer.Seats"/>), in a steel ring. A white ring says how many of the other most-followed
    /// follow a person. People appear once they are adults alive in the shown year; their size is their 2025 following
    /// summed across Instagram, TikTok, YouTube and X, and Instagram's follows place them, so before Instagram
    /// (<see cref="PlatformYear"/>) the cloud is hidden, and in its own view faint and named as the 2025 snapshot.</para>
    /// <para>Names: in the attention view the eight most followed by the others, any other person when pointed at; outside
    /// it, the most followed from nearer, where their letters are large enough to read.</para>
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillSocialLayer : GraphLayer
    {
        public override int Order => 59;
        public override IEnumerable<string> RequiredTexts => new[] { SocialPeople.Path, CorporatePrograms.Path };
        /// <summary>The parsed social graph (null without the file); read by the government's seats.</summary>
        public static SocialPeople People { get; private set; }
        /// <summary>Where each drawn person stands this year (land-local), and how: 0 cloud, 1 company, 2 office.</summary>
        public static readonly Dictionary<int, (Vector3 at, int place)> Placed = new Dictionary<int, (Vector3, int)>();
        public static int HoverPerson { get; private set; } = -1;
        enum Part { Stars, Anchors, Elite, Loop, Count }
        /// <summary>Each part's emphasis key, by <see cref="Part"/>: its brightness in every view and state is the emphasis
        /// table's (EmphasisTable).</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("social", "stars", "anchors", "elite", "loop");
        const float CloudRadius = 42, Squash = .55f;
        /// <summary>The year Instagram, whose follows place the stars, began (their sizes are 2025 follower counts summed
        /// across platforms): before it they measure nobody's attention of the time.</summary>
        const int PlatformYear = HillPresets.AttentionFirstYear;
        /// <summary>Label kinds (the person field of <see cref="labels"/> for labels that are not a person): the cloud's
        /// name, shown outside the attention view and, before Instagram, in it; the attention view's own.</summary>
        const int NameLabel = -3, SocialLabel = -2;
        /// <summary>How far the cloud's name stands toward the past from the cloud's center (land units): over the cloud's
        /// past half, which the starting view shows right of the HUD's title panel.</summary>
        const float TitleBack = 24;
        /// <summary>How many of those whom the other most-followed follow are named and ringed: few, so that the loop's
        /// words round the cloud keep their room.</summary>
        const int Named = 4;
        /// <summary>How much of the way from the attention view's eye to its place a name is drawn: the same place on that
        /// view's screen, but in front of the stones and roads that stand before it.</summary>
        const float Near = .55f;
        /// <summary>The smallest em (px at 1080 lines) at which a person's name shows outside the social view: the road's
        /// fan's, by the same measure (HillWaveLayer.RoadMinPx and EmPx). The level of detail goes by the cloud's distance,
        /// and the office seats far in front of it showed their names 4-5 px tall in the people view.</summary>
        const float NameMinPx = HillWaveLayer.RoadMinPx;
        /// <summary>The smallest em (px at 1080 lines) of the attention view's names.</summary>
        const float TextPx = 15;
        readonly List<(CutPiece piece, Part part)> pieces = new List<(CutPiece, Part)>();
        readonly List<(TextMeshPro text, int person, float fame, float size)> labels = new List<(TextMeshPro, int, float, float)>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        /// <summary>The attention view's words: where each stands, its own size and its plate's, in the order they are set.</summary>
        readonly List<(TextMeshPro text, Vector3 at, float size, Vector2 plate, Vector2 beside)> said = new List<(TextMeshPro, Vector3, float, Vector2, Vector2)>();
        readonly List<Rect> placed = new List<Rect>();
        /// <summary>How many of <see cref="said"/> are people's names (they are said before the roads' words).</summary>
        int people;
        /// <summary>A word of the attention view that says more when pointed at: a named person's (at the stone) or a road's
        /// of the loop (at the word or along the road).</summary>
        sealed class Told
        {
            public TextMeshPro Text;
            public Transform Plate;
            public int Said, Person = -1;
            public string Brief, Full;
            public Vector3[] Road;
            /// <summary>Where the short word showed on the screen (px), so that the word held open does not flicker.</summary>
            public Rect Spot;
        }
        readonly List<Told> told = new List<Told>(8);
        Told open;
        /// <summary>The camera the words were last set for.</summary>
        (Vector3 pos, Quaternion rot, float aspect) set;
        readonly Strand strand = new Strand { Plate = 5, Gap = .9f, Speed = .3f, Light = .55f, Rim = .45f };
        LandSnapshot snapshot; HillLandscape land; GameObject content; LandFrame frame;
        Vector3 center;
        int seats = -1, lod = -1;
        /// <summary>The cloud's name (kept legible from any distance) and its place over the cloud.</summary>
        TextMeshPro title; Vector3 titleAt;
        readonly WorldLabelPlates plates = new WorldLabelPlates("Popular plate", 1f, 3295, 3296);
        Vector2 lastPickPointer = new Vector2(float.NaN, float.NaN);
        Vector3 lastPickCamPos;
        Quaternion lastPickCamRot;
        int lastPickLod = -1;

        string programsJson;
        public override void Prepare(GraphContext ctx) { People = SocialPeople.Parse(ctx.Text(SocialPeople.Path)); programsJson = ctx.Text(CorporatePrograms.Path); }
        public override void Upload(GraphContext ctx)
        {
            frame = EconomyStage.Land(); frame.Place(transform);
            // outside its own view the cloud's detail follows its distance, and before Instagram the cloud is a ghost
            // (EmphasisTable.SocialDetail, SocialEarly)
            foreach (string key in new[] { "social.stars", "social.elite" })
                EconomyEmphasis.Multiplier(key, "level of detail", () => EmphasisTable.SocialDetail(key, EconomyEmphasis.View, lod));
            foreach (string key in new[] { "social.stars", "social.anchors", "social.elite", "social.loop" })
                EconomyEmphasis.Multiplier(key, "before Instagram", () => EmphasisTable.SocialEarly(land != null && land.Year < PlatformYear));
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (People == null || HillLandscapeLayer.Current == null || LandService.Current == null) return;
            // Rebuild for a new year, and once the firms and seats it anchors to have been rebuilt.
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current || seats != HillFoundationLayer.SeatsVersion)
            {
                if (!HillRebuilds.Take()) return;
                Build();
            }
            if (content == null) return;
            string view = LandView.PresetId;
            // Off its topic the cloud is not drawn: in the person and focused views, in the money's own views (who keeps it,
            // the rivers, the bedrock, the roots), in the companies' lives (whose key names no white mark, and whose frame
            // cuts the cloud at its top, its name above it), in the games (society, betrayal) and in the present taken apart
            // (whose own cloud comes with its figures, and which the wave's cloud stood behind at full strength); before Instagram only its
            // own view shows it, as a ghost. The layers view and the present as a contest have no room for its heading, which
            // lay across the header's lines and the contest's own words.
            bool early = land.Year < PlatformYear, social = view == "social";
            bool hidden = view == "mind" || view == "section" || PersonFocus.IsView(view) || view == "mobility" || view == "you" || view == "money" || view == "regimes" || view == "strategy" || view == "landscape" || view == HillAdvantageLayer.View
                || view == "capture" || view == "rivers" || view == "foundation" || view == "roots" || view == "companies" || view == "society" || view == "betrayal" || view == "present" || view == "history" || view == "politics" || early && !social
                // in the class view and the layers the stones are drawn at nothing: names alone would stand on empty slopes
                || view == "people" || view == "landscape"
                || view == HillSweepLayer.View && HillSweepLayer.On;
            content.SetActive(!hidden); if (hidden) { HoverPerson = -1; return; }
            float d = Vector3.Distance(rig.Cam.transform.position, frame.World(center));
            lod = d < 45 ? 2 : d < 140 ? 1 : 0;
            foreach (var e in pieces) e.piece.Follow(Keys[(int)e.part]);
            foreach (var l in labels)
            {
                bool show = l.person == NameLabel ? !social || early : l.person == SocialLabel ? social
                    : !social && (lod >= 2 || lod >= 1 && (l.fame > .62f || Placed.TryGetValue(l.person, out var p) && p.place > 0));
                // outside its own view a person's name too small to read is not shown (NameMinPx)
                if (show && l.person >= 0) show = HillWaveLayer.EmPx(rig, l.text.transform) >= NameMinPx;
                // one under the tour's upright card would show through it
                if (show && social && ScreenLayout.IsPortrait && GraphRoot.Instance.TourActive)
                    foreach (var word in said)
                    {
                        if (word.text != l.text) continue;
                        Transform t = l.text.transform;
                        Vector2 size = Vector2.Scale(word.plate, t.lossyScale) * rig.PixelsPerUnit(t.position);
                        show = !ctx.Labels.UnderHud(new Rect((Vector2)rig.Cam.WorldToScreenPoint(t.position) - size * .5f, size));
                    }
                l.text.gameObject.SetActive(show); if (!show) continue;
                l.text.transform.rotation = rig.Cam.transform.rotation;
            }
            if (social) Arrange(rig); else set = default;
            // the name reads from any distance (about 12 px capitals)
            if (title)
            {
                title.transform.localPosition = titleAt;
                title.transform.localScale = Vector3.one * Mathf.Max(.42f, Vector3.Distance(rig.Cam.transform.position, title.transform.position) * .0055f);
                // upright, over the few stones of the years before Instagram stand their names: the note stands in the free sky
                if (social && ScreenLayout.IsPortrait) HillActivityLayer.Stand(title.transform, rig, .5f, .74f, .74f, 136);
            }
            Pick(rig);
        }

        /// <summary>A label at its own size, or as large as keeps its letters <see cref="TextPx"/> at 1080 lines.</summary>
        static void Legible(CameraRig rig, Transform t, float size)
        {
            t.localScale = Vector3.one * size;
            float em = HillWaveLayer.EmPx(rig, t);
            if (em > 1e-3f && em < TextPx) t.localScale = Vector3.one * (size * TextPx / em);
        }

        void Build()
        {
            Clear(); Placed.Clear();
            snapshot = LandService.Current; land = HillLandscapeLayer.Current; seats = HillFoundationLayer.SeatsVersion;
            if (land == null) return;
            content = new GameObject("Popular people"); content.transform.SetParent(transform, false);
            int year = land.Year; bool early = year < PlatformYear;
            // Above the wave, over the road side of the crest and higher than the gold pool of wealth.
            center = new Vector3(HillLandscape.FootX + land.CrestWidth * .30f, land.CloudY + 20, land.CrestZ - 10);
            var lives = CompanyLives.Get();
            Dictionary<string, int> lifeIndex = null;
            if (lives != null && lives.Lives != null)
            {
                lifeIndex = new Dictionary<string, int>(lives.Lives.Length, StringComparer.Ordinal);
                for (int i = 0; i < lives.Lives.Length; i++) lifeIndex[lives.Lives[i].Id] = i;
            }
            // Stones seen from anywhere; the rings face the attention view's eye.
            var pose = ViewPresets.Get("social").Pose();
            Quaternion look = Quaternion.Inverse(frame.Rotation) * Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            Vector3 across = look * Vector3.right, up = look * Vector3.up;
            var stars = new Cut { Fill = .35f }; var anchors = new Cut { Fill = .35f }; var rings = new Cut { Fill = .6f };
            Color white = SocialPeople.White.linear, gold = EconomyStyle.Capital.linear, steel = EconomyStyle.Government.linear;
            var us = People.ByRegion[Math.Max(0, People.RegionIndex("us"))];
            var shown = new List<SocialPeople.Person>();
            foreach (var p in us) if (p.Alive(year) && year - p.born.Value >= 18) shown.Add(p);
            shown.Sort((a, b) => b.fol.CompareTo(a.fol));
            var seatOf = new Dictionary<int, Vector3>();
            foreach (var s in HillFoundationLayer.Seats) if (s.Person >= 0) seatOf[s.Person] = s.At + Vector3.up * 2.2f;
            var size = new Dictionary<int, float>();
            float top = center.y;   // the highest stone in the cloud: its name stands just above it, inside the starting frames
            foreach (var p in shown)
            {
                float career = Mathf.Clamp01((year - p.born.Value - 18) / 8f), fame = p.Fame * (.35f + .65f * career);
                float r = .15f + 2.2f * fame * fame;
                // the less followed, the dimmer: the cloud reads as a few great stones among many small ones
                Color tone = (SocialPeople.White * Mathf.Lerp(.5f, 1, fame * fame)).linear;
                // Capital first: a person who controls a listed company stands with it, one in office at their seat.
                Vector3 at; int place;
                if (Anchor(p, lives, lifeIndex, out at))
                {
                    place = 1;
                    anchors.Stone(at, r, tone);
                    Halo(anchors, at, r * 1.45f + .25f, .5f, across, up, gold);
                }
                else if (seatOf.TryGetValue(p.Index, out at))
                {
                    place = 2;
                    anchors.Stone(at, r, tone);
                    Halo(anchors, at, r * 1.45f + .25f, .5f, across, up, steel);
                }
                else
                {
                    place = 0;
                    at = center + Vector3.Scale(Spread(p.Layout), new Vector3(CloudRadius, CloudRadius * Squash, CloudRadius));
                    stars.Stone(at, r, tone);
                    top = Mathf.Max(top, at.y);
                }
                Placed[p.Index] = (at, place); size[p.Index] = r;
                Name(p, at, fame, place > 0, lives, lifeIndex);
            }
            // Influence among the influential: a ring as wide as the number of the most-followed who follow them.
            var ranked = new List<SocialPeople.Person>();
            foreach (var p in shown) if (p.elite >= 8) ranked.Add(p);
            ranked.Sort((a, b) => b.elite.CompareTo(a.elite));
            // The eight most followed by the others are named in the social view, on plates over the cloud's stones.
            string graph = Graph();
            for (int k = 0; k < ranked.Count && k < Named; k++)
            {
                var p = ranked[k]; var stands = Placed[p.Index];
                float r = Mathf.Max(.4f + Mathf.Sqrt(p.elite) * .32f, size[p.Index] * 1.45f + 1);
                Halo(rings, stands.at, r, .45f, across, up, white);
                string named = p.name + " · " + p.elite, full = p.name + "\nfollowed by " + p.elite + " of the " + graph + "most-followed accounts";
                var word = TextLabel(named, stands.at, .68f, new Color(.9f, .94f, 1f), SocialLabel, 1);
                // over its ring, not on its stone
                word.transform.localPosition += up * (r + .9f + PlateSize(word).y * .34f);
                Hold(word, look, pose, named, full).Person = p.Index;
            }
            Piece(stars, Part.Stars); Piece(anchors, Part.Anchors); Piece(rings, Part.Elite);
            people = said.Count;
            Loop(-(look * Vector3.forward));
            // The cloud's name: what the stones are and what sizes them, so they are never read as the 1%. The follower
            // counts are summed across Instagram, TikTok, YouTube and X (people.json's note), not Instagram's alone. In the
            // attention view the view's own title says this; there it stands only as the note of the years before Instagram.
            string heading = "<b>ATTENTION</b> · the most-followed Americans\n<size=75%>followers across platforms, " + (early
                ? "a 2025 snapshot: drawn faint,\nas Instagram, whose follows place them, began in " + PlatformYear : "2025") + "</size>";
            // above the highest stone and the names of the most-followed over it (up to 5 units), not at the cloud's bound,
            // which the starting view's frame cuts off; over the cloud's past half (TitleBack), clear of the HUD's panels
            titleAt = new Vector3(center.x, top + 7.5f, center.z - TitleBack);
            title = TextLabel(heading, titleAt, .42f, new Color(.92f, .97f, 1f), NameLabel, 1);
            // of no height, so it centers on that place
            title.rectTransform.sizeDelta = new Vector2(30, 0);
            // drawn after the hills and the stones
            Raised(title);
        }

        /// <summary>A ring of cut plates round a place, in the plane of <paramref name="across"/> and <paramref name="up"/>.</summary>
        static void Halo(Cut cut, Vector3 at, float r, float thick, Vector3 across, Vector3 up, Color tone)
        {
            const int Plates = 14;
            Vector3 On(int i, float part) { float a = (i + part) * Mathf.PI * 2 / Plates; return across * Mathf.Cos(a) + up * Mathf.Sin(a); }
            for (int i = 0; i < Plates; i++)
            {
                Vector3 a = On(i, .08f), b = On(i, .92f);
                cut.Quad(at + a * r, at + a * (r + thick), at + b * (r + thick), at + b * r, tone, .7f);
            }
        }

        /// <summary>How many accounts the social graph holds, as people.json's note says ("the 1,139 most-followed"), with a
        /// trailing space; empty when the note does not say.</summary>
        static string Graph()
        {
            var m = System.Text.RegularExpressions.Regex.Match(People?.note ?? "", @"the ([\d,]+) most-followed");
            return m.Success ? m.Groups[1].Value + " " : "";
        }

        /// <summary>
        /// The attention loop (social view): companies pay the platforms to reach people (US digital advertising), the
        /// platforms and brands pay the creators who hold attention (US creator-economy ad spend), the people give their
        /// time and take in the wants, and spend at the companies (household spending; the share of the owners' surplus in it
        /// that Jev judged sold by persuasion). Four roads between where each stands, as broad as the log of their dollars
        /// (corporate-programs.json economy totals; the capture ledger; the view's key names the sources), their flat side
        /// turned toward <paramref name="face"/>.
        /// </summary>
        void Loop(Vector3 face)
        {
            CorporatePrograms.Provide(LandService.Model.Data, programsJson); var programs = CorporatePrograms.Get();
            var towers = snapshot.Land.Towers; var internet = LandService.Model.Data.IndustryById("internet");
            Vector3 firms = Vector3.zero, platforms = Vector3.zero; int nf = 0, np = 0;
            for (int t = 0; t < towers.Length; t++)
            {
                Vector3 halo = HillActivityLayer.CompanyHalo(t);
                if (internet != null && towers[t].Industry == internet.Index) { platforms += halo; np++; } else { firms += halo; nf++; }
            }
            if (nf == 0 || np == 0 || programs == null) return;
            firms /= nf; platforms /= np;
            Vector3 people = Vector3.zero; int n = 0;
            for (int i = 0; i < land.People.Length; i++) if (!land.Cloud[i]) { people += land.People[i]; n++; }
            people = n > 0 ? people / n : land.CloudCenter;
            double spending = 0; foreach (var p in snapshot.Players.Players) spending += Math.Max(0, p.Spending);
            var ledger = HillCaptureLayer.Shown; double paid = 0, persuaded = 0;
            if (ledger != null) for (int p = 0; p < ledger.Paid.Length; p++) { paid += ledger.Paid[p]; persuaded += ledger.PaidPersuaded[p]; }
            double ads = programs.Total("digitalAdRevenue.total"), social = programs.Total("digitalAdRevenue.socialMedia"),
                creators = programs.Total("influencerMarketing.usCreatorEconomyAdSpend_IAB"), minutes = programs.Total("socialMediaTime.usAdultSocialNetworkUsers_eMarketer");
            var b = new Cut { Fill = .45f }; Color rose = EconomyStyle.Desire, gold = EconomyStyle.Capital;
            float W(double billions) => .7f + Mathf.Log10(1 + (float)Math.Max(0, billions)) * .8f;
            // into and out of the cloud from below, so the roads' points are not buried among the stones
            Vector3 under = center + Vector3.down * (CloudRadius * Squash * .7f), round = (firms + platforms + under + people) / 4;
            var pose = ViewPresets.Get("social").Pose();
            Quaternion view = Quaternion.Inverse(frame.Rotation) * Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            Vector3 right = view * Vector3.right, rise = view * Vector3.up;
            // a road says its name beside it, on the outer side of the loop, and its sum when pointed at
            void Arc(Vector3 a, Vector3 z, Color c, float width, float lift, string name, string rest)
            {
                strand.Clear(); strand.Face = face + Vector3.up * .3f;
                var road = new Vector3[33];
                for (int k = 0; k <= 32; k++) { float t = k / 32f; road[k] = Vector3.Lerp(a, z, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * lift; strand.Add(road[k], width, c.linear); }
                // its last plate comes to a point: which way the loop runs
                strand.Lay(b, point: true);
                Vector3 mid = road[16], way = z - a;
                Vector2 normal = new Vector2(-Vector3.Dot(way, rise), Vector3.Dot(way, right)).normalized;
                if (Vector2.Dot(normal, new Vector2(Vector3.Dot(mid - round, right), Vector3.Dot(mid - round, rise))) < 0) normal = -normal;
                string brief = "<b>" + name + "</b>";
                var word = TextLabel(brief, mid, .72f, Color.Lerp(c, Color.white, .45f), SocialLabel, 1);
                // (clear of the road's own plates here; clear by its own size in Arrange, which knows how large it is drawn)
                word.transform.localPosition += (right * normal.x + rise * normal.y) * (width * .5f + .4f);
                Hold(word, view, pose, brief, brief + rest, normal).Road = road;
            }
            Arc(firms, platforms, gold, W(ads), 10, "ADVERTISING", " · $" + ads.ToString("0", LandFacts.Ci) + "B of US digital ads\n$" + social.ToString("0", LandFacts.Ci) + "B on social media");
            Arc(platforms, under, gold, W(creators), 8, "TO THE CREATORS", " · ≈ $" + creators.ToString("0", LandFacts.Ci) + "B a year");
            Arc(under, people, rose, W(spending * .01), 6, "ATTENTION", " · about " + (minutes / 60).ToString("0.0", LandFacts.Ci) + " hours a day on social media");
            Arc(people, firms, rose, W(spending * .05), 4, "SPENDING", " · " + LandFacts.Money(spending) + " a year" +
                (paid > 0 ? "\n" + LandFacts.Percent(persuaded / paid) + " of the owners' surplus in it sold by persuasion (Jev)" : ""));
            Piece(b, Part.Loop);
        }

        /// <summary>The company a capital holder stands with: their first listed company with a tower (its inner circle of
        /// owners), else its road at the crest.</summary>
        bool Anchor(SocialPeople.Person p, CompanyLives lives, Dictionary<string, int> lifeIndex, out Vector3 at)
        {
            at = default;
            if (lives == null || lifeIndex == null || p.firms.Length == 0) return false;
            foreach (string id in p.firms)
            {
                if (!lifeIndex.TryGetValue(id, out int life) || lives.Lives[life].Founded > land.Year) continue;
                if (HillActivityLayer.OwnerCircle(lives.Lives[life], out Vector3 c, out float r))
                {
                    float a = (p.Index * 2.399963f) % (Mathf.PI * 2);
                    at = c + new Vector3(Mathf.Cos(a) * r, .55f, Mathf.Sin(a) * r);
                }
                else if (HillWaveLayer.CompanyAtCrest(life, out Vector3 crest)) at = crest + Vector3.up * 1.2f;
                else continue;
                return true;
            }
            return false;
        }

        void Name(SocialPeople.Person p, Vector3 at, float fame, bool placed, CompanyLives lives, Dictionary<string, int> lifeIndex)
        {
            string extra = "";
            if (placed && p.firms.Length > 0)
            {
                var names = new List<string>(p.firms.Length);
                foreach (string id in p.firms)
                {
                    names.Add(lives != null && lifeIndex != null && lifeIndex.TryGetValue(id, out int idx) ? lives.Lives[idx].Name : id);
                }
                extra = "\n" + string.Join(" · ", names);
            }
            var label = Raised(TextLabel(p.name + extra, at + Vector3.up * (2 + 2 * fame), .3f + .25f * fame, placed ? new Color(1, .93f, .8f) : new Color(.88f, .95f, 1f), p.Index, fame));
            Plate(label);
        }

        /// <summary>
        /// Sets the attention view's words for the camera that looks now (only when it has moved or the screen has turned):
        /// each as large as it reads, held inside the frame's sides, then lowered (upright the names raised) until its plate clears every one set
        /// before it, so that no name lies on another on a wide screen or an upright one.
        /// </summary>
        void Arrange(CameraRig rig)
        {
            Camera cam = rig.Cam; Transform eye = cam.transform;
            if ((eye.position - set.pos).sqrMagnitude < 1e-6f && Quaternion.Angle(eye.rotation, set.rot) < 1e-3f && cam.aspect == set.aspect) return;
            set = (eye.position, eye.rotation, cam.aspect);
            float edge = Mathf.Tan(cam.fieldOfView * .5f * Mathf.Deg2Rad) * cam.aspect * .99f;
            placed.Clear();
            // the gold pool's name stands among these words and is another layer's
            if (HillLandscapeLayer.CapitalShown(out Vector3 pool, out Vector2 plate))
            {
                Vector3 v = pool - eye.position; float depth = Mathf.Max(1, Vector3.Dot(v, eye.forward));
                Vector2 box = plate / depth, middle = new Vector2(Vector3.Dot(v, eye.right), Vector3.Dot(v, eye.up)) / depth;
                placed.Add(new Rect(middle - box * .5f, box));
            }
            int k = 0;
            foreach (var word in said)
            {
                // upright the sky over the cloud is empty: the people's names (the first set) climb into it, the roads' go down
                float way = ScreenLayout.IsPortrait && k++ < people ? 1 : -1;
                Transform t = word.text.transform;
                // from the eye that looks now: from the view's own, a tour that raises the picture left the words high above it
                t.localPosition = Vector3.Lerp(frame.Local(eye.position), word.at, Near);
                Legible(rig, t, word.size);
                Vector3 v = t.position - eye.position; float depth = Vector3.Dot(v, eye.forward);
                if (depth < 1) continue;
                // the word's place and its plate's size as tangents of the view (across and up over the depth)
                Vector2 box = Vector2.Scale(word.plate, t.lossyScale) / depth;
                float x = Vector3.Dot(v, eye.right) / depth, start = Vector3.Dot(v, eye.up) / depth;
                // a road's word stands wholly on one side of its road, however large the screen draws it
                float clear = (Mathf.Abs(word.beside.x) * box.x + Mathf.Abs(word.beside.y) * box.y) * .5f;
                float shift = word.beside.x * clear;
                x += shift; start += word.beside.y * clear;
                // a word whose place is in the picture stays whole in it
                float inside = Mathf.Abs(x) < edge ? Mathf.Clamp(x, -edge + box.x * .5f, edge - box.x * .5f) : x;
                var own = new Rect(inside - box.x * .5f, start - box.y * .5f, box.x, box.y);
                for (bool moved = true; moved;)
                {
                    moved = false;
                    foreach (var q in placed)
                        // a slack, so a word lowered to just under another is not lowered to the same place forever
                        if (own.xMin < q.xMax && q.xMin < own.xMax && own.yMin < q.yMax - 1e-5f && q.yMin < own.yMax - 1e-5f) { own.y = way < 0 ? q.yMin - own.height : q.yMax; moved = true; }
                }
                placed.Add(own);
                t.position += eye.right * ((inside - x + shift) * depth) + eye.up * ((own.center.y - start + word.beside.y * clear) * depth);
            }
        }

        void Pick(CameraRig rig)
        {
            Camera cam = rig.Cam;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            // from afar the stones are too small to tell apart, but not in their own view
            if (mouse == null || lod < 1 && LandView.PresetId != "social") { HoverPerson = -1; lastPickLod = lod; return; }
            Vector2 pointer = mouse.position.ReadValue();
            Transform camT = cam.transform;
            if (lod != lastPickLod || (pointer - lastPickPointer).sqrMagnitude > .25f ||
                (camT.position - lastPickCamPos).sqrMagnitude > 1e-6f || Quaternion.Angle(camT.rotation, lastPickCamRot) > 1e-3f)
            {
                lastPickPointer = pointer; lastPickCamPos = camT.position; lastPickCamRot = camT.rotation; lastPickLod = lod;
                HoverPerson = -1;
                float best = 14 * Screen.height / 1080f;
                foreach (var kv in Placed)
                {
                    Vector3 s = cam.WorldToScreenPoint(frame.World(kv.Value.at));
                    float d = Vector2.Distance(pointer, s);
                    if (s.z > 0 && d < best) { best = d; HoverPerson = kv.Key; }
                }
            }
            bool social = LandView.PresetId == "social";
            if (social) Open(cam, pointer);
            // the hovered person's name shows however small or far, over the other names (Tick turns only the names it shows);
            // one named already in the attention view says more where it stands instead
            if (HoverPerson >= 0 && !(social && open != null && open.Person == HoverPerson))
                foreach (var l in labels) if (l.person == HoverPerson) { l.text.gameObject.SetActive(true); l.text.transform.rotation = camT.rotation; Legible(rig, l.text.transform, l.size); }
        }

        /// <summary>Opens the word pointed at (a named person's stone, a road of the loop or its word) and closes the one
        /// open before; the words are set anew round it.</summary>
        void Open(Camera cam, Vector2 pointer)
        {
            float near = 12 * Screen.height / 1080f;
            Told found = null;
            foreach (var t in told)
                if (t.Person >= 0 && t.Person == HoverPerson) found = t;
            if (found == null)
                foreach (var t in told)
                {
                    Vector3 middle = cam.WorldToScreenPoint(t.Text.transform.position);
                    if (t != open)
                    {
                        Vector3 size = Vector3.Scale(t.Plate.localScale, t.Text.transform.lossyScale);
                        Vector3 corner = cam.WorldToScreenPoint(t.Text.transform.position + (cam.transform.right * size.x + cam.transform.up * size.y) * .5f);
                        Vector2 half = new Vector2(Mathf.Abs(corner.x - middle.x), Mathf.Abs(corner.y - middle.y));
                        t.Spot = new Rect((Vector2)middle - half, half * 2);
                    }
                    bool on = middle.z > 0 && t.Spot.Contains(pointer);
                    for (int k = 1; !on && t.Road != null && k < t.Road.Length; k++)
                    {
                        Vector3 a = cam.WorldToScreenPoint(frame.World(t.Road[k - 1])), z = cam.WorldToScreenPoint(frame.World(t.Road[k]));
                        if (a.z <= 0 || z.z <= 0) continue;
                        Vector2 along = (Vector2)z - (Vector2)a;
                        float part = Mathf.Clamp01(Vector2.Dot(pointer - (Vector2)a, along) / Mathf.Max(1, along.sqrMagnitude));
                        on = Vector2.Distance(pointer, (Vector2)a + along * part) < near;
                    }
                    if (on) found = t;
                }
            if (found == open) return;
            if (open != null) Write(open, open.Brief);
            open = found;
            if (open != null) Write(open, open.Full);
        }

        void Write(Told t, string text)
        {
            t.Text.text = text;
            t.Plate.localScale = PlateSize(t.Text);
            var word = said[t.Said];
            word.plate = PlateSize(t.Text);
            said[t.Said] = word;
            set = default;
        }

        /// <summary>The force-directed layout crowds its hubs at the center; a radial power spreads the core so stars stay apart.</summary>
        static Vector3 Spread(Vector3 v)
        {
            float r = v.magnitude; return r < 1e-5f ? v : v * (Mathf.Pow(r, .55f) / r);
        }

        void Piece(Cut cut, Part part)
        {
            var piece = new CutPiece(content.transform, "Popular " + part);
            cut.Into(piece.Mesh, 2000);
            owned.Add(piece.Mesh); pieces.Add((piece, part));
        }

        TextMeshPro TextLabel(string text, Vector3 at, float size, Color color, int person, float fame)
        {
            var go = new GameObject("Popular label"); go.transform.SetParent(content.transform, false); go.transform.localPosition = at;
            var t = go.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = 24; t.alignment = TextAlignmentOptions.Center;
            t.color = color; t.textWrappingMode = TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(30, 6);
            go.transform.localScale = Vector3.one * size; go.SetActive(false); labels.Add((t, person, fame, size));
            return t;
        }

        TextMeshPro Raised(TextMeshPro t) => plates.Raise(t);

        Transform Plate(TextMeshPro t) => plates.AttachPlate(t, AddMesh);

        static Vector3 PlateSize(TextMeshPro t) => WorldLabelPlates.PlateSize(t);

        /// <summary>A word of the attention view on a plate over everything, <see cref="Near"/> of the way from that view's eye
        /// to its place (on its screen it stays where and as large as it was), to be set by <see cref="Arrange"/>.</summary>
        Told Hold(TextMeshPro t, Quaternion view, CameraPose pose, string brief, string full, Vector2 beside = default)
        {
            Raised(t);
            var word = new Told { Text = t, Plate = Plate(t), Said = said.Count, Brief = brief, Full = full };
            told.Add(word);
            said.Add((t, t.transform.localPosition, t.transform.localScale.x * Near, PlateSize(t), beside));
            return word;
        }

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            plates.Clear();
            owned.Clear(); pieces.Clear(); labels.Clear(); said.Clear(); told.Clear(); open = null; set = default; content = null; title = null; lastPickLod = -1;
        }

        void OnDestroy() { Clear(); Placed.Clear(); People = null; HoverPerson = -1; }
    }
}
