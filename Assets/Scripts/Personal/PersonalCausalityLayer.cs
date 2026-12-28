using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.Economy;
using Why.Economy.Draw;
using Why.Economy.Model;
using Why.Humans.Social;

namespace Why.Personal
{
    /// <summary>
    /// Renders the Personal Life-Story Causality Graph in <c>Assets/Scenes/Personal.unity</c>:
    /// <list type="bullet">
    /// <item><b>Deep-Time Causal Spine</b> (left): Matter (red), Biosphere (green), and Human Civilization (blue)
    /// converging from the Big Bang into the individual's birth year.</item>
    /// <item><b>5-Tier Economic Topology Floor</b>: Government bedrock, Raw, Manufacturing, Services, and Tech/AI Frontier,
    /// with US income quintile rungs (Bottom 20% .. Top 1%).</item>
    /// <item><b>Life Timeline &amp; Calendar Pulse</b>: Economic altitude spline (gold), Happiness/Autonomy spline (emerald/cyan),
    /// Jev-classified milestone nodes, causal arcs, and Google Calendar (<c>.ics</c>) activity bars.</item>
    /// <item><b>2026–2027 Predictive Branching Cones &amp; Economic Rivers</b>: Marching <c>Why/Packets</c> lanes on
    /// <see cref="FlowClock"/> carrying value from Jev-ranked candidate rivers into three branching 2027+ scenarios.</item>
    /// <item><b>Global Fame Cloud Above</b>: The 1,074-person Instagram social cloud (<c>Data/social/people.json</c>)
    /// stratified by log follower count, with the individual's star, real 1st/2nd-degree bridges, and Jev's
    /// Fame-vs-Happiness curve floating beside it.</item>
    /// </list>
    /// What the file does not tell is drawn in steel at a middle place, or not at all: nothing is judged here.
    /// </summary>
    [GraphScenes(GraphScene.Personal)]
    public sealed class PersonalCausalityLayer : GraphLayer
    {
        public override int Order => 40;
        public override IEnumerable<string> RequiredTexts => new[] { SocialPeople.Path, ActorPredictor.PriorsPath };

        public static PersonalCausalityLayer Instance { get; private set; }
        public static PersonalProfile ActiveProfile { get; private set; }
        public static event Action<PersonalProfile> ProfileChanged;

        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        // World coordinates: X = time (-46 Big Bang spine -> -30 Birth -> +24 Present 2026 -> +56 Future 2027-2029)
        const float SpineStartX = -48f, BirthX = -26f, PresentX = 24f, FutureX = 54f;
        const float FloorY = 0f, EconomicTopY = 24f;
        const float FameBaseY = 34f, FameTopY = 62f;

        static readonly Color Gold = new Color(1f, .76f, .24f);
        static readonly Color Cyan = new Color(.28f, .86f, 1f);
        static readonly Color Emerald = new Color(.22f, .92f, .52f);
        static readonly Color Rose = new Color(1f, .28f, .52f);
        static readonly Color Ice = new Color(.48f, .82f, 1f);
        static readonly Color Steel = new Color(.55f, .64f, .76f);
        static readonly Color White = new Color(.95f, .97f, 1f);

        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly List<TextMeshPro> worldLabels = new List<TextMeshPro>();
        readonly WorldLabelPlates plates = new WorldLabelPlates("Personal plate", .88f);

        // heights from 0 to 1 of the life line: at birth, at each chapter, today
        float born, today;
        float[] high;

        SocialPeople socialPeople;
        ActorPredictor.Priors actorPriors;
        GameObject content;
        bool shown;
        float seen;
        readonly List<(Material Material, float Full)> fading = new List<(Material, float)>();
        readonly List<float> labelAlpha = new List<float>();

        public override void Prepare(GraphContext ctx)
        {
            socialPeople = SocialPeople.Parse(ctx.Text(SocialPeople.Path));
            string priorsText = ctx.Text(ActorPredictor.PriorsPath);
            if (!string.IsNullOrEmpty(priorsText)) actorPriors = ActorPredictor.ParsePriors(priorsText);
            ActiveProfile = LifeDesk.Past; // read by LifeStage, a tier earlier
        }

        public override void Upload(GraphContext ctx)
        {
            Instance = this;
            Rebuild();
        }

        /// <summary>This drawing is there only in its own views; the pictures round the one head (<see cref="LifeDesk"/>) have the scene for themselves.</summary>
        public override void OnFocus(ViewPreset preset)
        {
            shown = PersonalPresets.PictureOf(preset) == LifePicture.Before;
            if (shown && content != null) content.SetActive(true);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            // it comes and goes while the camera is on its way, not from one frame to the next
            float to = Mathf.MoveTowards(seen, shown ? 1 : 0, GraphTime.Delta / (shown ? 1.8f : 0.8f));
            if (to != seen)
            {
                seen = to;
                Fade();
            }

            if (content == null || !content.activeSelf || rig == null || rig.Cam == null) return;
            Quaternion rot = rig.Cam.transform.rotation;
            for (int i = 0; i < worldLabels.Count; i++)
            {
                TextMeshPro t = worldLabels[i];
                if (t != null) t.transform.rotation = rot;
            }
        }

        /// <summary>As much of the drawing as <see cref="seen"/> says; none of it, and nothing drawn, while the other pictures are open.</summary>
        void Fade()
        {
            if (content == null) return;
            content.SetActive(seen > 0 || shown);
            float e = seen * seen;
            foreach ((Material material, float full) in fading) GraphMaterials.SetAlpha(material, full * e);
            for (int i = 0; i < worldLabels.Count && i < labelAlpha.Count; i++)
            {
                if (worldLabels[i] != null) worldLabels[i].alpha = labelAlpha[i] * e;
            }
        }

        /// <summary>Swaps the active personal profile at runtime (e.g. from the Narrate / Load UI) and rebuilds the 3D scene.</summary>
        public void SetProfile(PersonalProfile profile)
        {
            if (profile == null) return;
            // the pictures round the head are not built anew: the frame says that they still show the first
            LifeDesk.Other = LifeDesk.Past != null && !profile.Same(LifeDesk.Past);
            ActiveProfile = profile;
            Rebuild();
            ProfileChanged?.Invoke(profile);
        }

        void Rebuild()
        {
            Clear();
            PersonalProfile p = ActiveProfile;
            if (p == null) return;

            content = new GameObject("PersonalCausalityWorld");
            content.transform.SetParent(transform, false);

            var lines = new LineMeshBuilder(2048);
            var additiveLines = new LineMeshBuilder(1024);
            var surfaces = new SurfaceMeshBuilder();
            var packets = new PacketMeshBuilder(512);

            Heights(p);
            BuildDeepTimeSpine(lines, packets, p);
            BuildEconomicTopology(lines, surfaces, p);
            BuildLifeTimelineAndCalendar(lines, additiveLines, packets, p);
            BuildEconomicRiversAndFuture(lines, additiveLines, packets, p);
            BuildFameCloud(lines, additiveLines, packets, p);

            AddLines("PersonalLines", lines, false, 3180, .18f);
            AddLines("PersonalGlow", additiveLines, true, 3200, .25f);
            AddSurfaces("PersonalSurfaces", surfaces, 3100);
            AddPackets("PersonalPackets", packets, 3220);

            fading.Clear();
            labelAlpha.Clear();
            foreach (Renderer r in content.GetComponentsInChildren<Renderer>(true))
            {
                Material m = r.sharedMaterial;
                if (m != null && m.HasProperty("_Alpha") && !fading.Exists(f => f.Material == m)) fading.Add((m, m.GetFloat("_Alpha")));
            }

            foreach (TextMeshPro t in worldLabels) labelAlpha.Add(t.alpha);
            Fade();
            // of an own file neither a name nor a count
            Debug.Log("[Why] PersonalCausalityLayer built: " + (p.IsSample
                ? $"the made-up person (chapters={p.Timeline.Count}, rivers={p.Rivers.Count}, bridges={p.Fame.CloudBridges.Count})" : "an own file"));
        }

        /// <summary>The place in time of a chapter's point on the line.</summary>
        static float Middle(PersonalProfile.LifeChapter c) => c.Year + (c.Last() - c.Year) * .45f;

        /// <summary>
        /// How high the line of the life stands: as told. A chapter without a level stands on the line between its told neighbours (today
        /// is one, where the income's rank is told); with none told at all the line is level, at half height.
        /// </summary>
        void Heights(PersonalProfile p)
        {
            int n = p.Timeline.Count;
            float? now = p.Financial.IncomePercentile;
            high = new float[n];
            for (int i = 0; i < n; i++)
            {
                PersonalProfile.LifeChapter c = p.Timeline[i];
                if (c.EconomicLevel.HasValue)
                {
                    high[i] = c.EconomicLevel.Value;
                    continue;
                }

                int a = i - 1, b = i + 1;
                while (a >= 0 && !p.Timeline[a].EconomicLevel.HasValue) a--;
                while (b < n && !p.Timeline[b].EconomicLevel.HasValue) b++;
                float? before = a >= 0 ? p.Timeline[a].EconomicLevel : null;
                float? after = b < n ? p.Timeline[b].EconomicLevel : now;
                if (before.HasValue && after.HasValue)
                {
                    float until = b < n ? Middle(p.Timeline[b]) : Math.Max(2026, p.Financial.Year ?? 2026);
                    high[i] = Mathf.Lerp(before.Value, after.Value, Mathf.InverseLerp(Middle(p.Timeline[a]), until, Middle(c)));
                }
                else high[i] = before ?? after ?? .5f;
            }

            // nobody tells how a life began: the line starts level with what follows
            born = n == 0 ? now ?? .5f : high[0];
            today = now ?? (n > 0 ? high[n - 1] : .5f);
        }

        // ------------------------------------------------------------------ 1. Deep-Time 3-Tier Causal Spine

        void BuildDeepTimeSpine(LineMeshBuilder lines, PacketMeshBuilder packets, PersonalProfile p)
        {
            Vector3 birthPos = new Vector3(BirthX, EconY(born), 0f);
            Color[] tierCols = { GraphStyle.Matter, GraphStyle.Life, GraphStyle.Humans };
            float[] startY = { -4.5f, 1.5f, 7.5f };
            float[] startZ = { -6f, 0f, 6f };
            string[] names = { "MATTER · Big Bang → Earth (13.8 bn years ago)", "BIOSPHERE · Trophic Evolution (4.2 bn years ago)", "CIVILIZATION · Tribes & Markets (300 k years ago)" };

            for (int t = 0; t < 3; t++)
            {
                var pts = new LinePoint[28];
                var pktPts = new Vector3[28];
                Vector3 a = new Vector3(SpineStartX, startY[t], startZ[t]);
                for (int i = 0; i < 28; i++)
                {
                    float u = i / 27f;
                    float ease = u * u * (3 - 2 * u);
                    Vector3 pos = Vector3.Lerp(a, birthPos, ease);
                    pos.y += Mathf.Sin(u * Mathf.PI) * (1.2f - t * .3f);
                    Color c = tierCols[t].WithAlpha(0.35f + 0.55f * u);
                    pts[i] = new LinePoint(pos, c, 2.2f + 1.4f * u, 0.04f, 1.15f);
                    pktPts[i] = pos;
                }
                lines.AddFlowPath(pts, 0, .25f, t * .33f);
                packets.AddLane(pktPts, PacketKind.People, tierCols[t].WithAlpha(.85f), 0.7f, 14f, 4.5f, 0, 1.2f, 0, t * .3f);
                Label(names[t], a + new Vector3(2f, 1.4f, 0f), .24f, Color.Lerp(tierCols[t], Color.white, .35f));
            }
            string year = p.Identity.BirthYear.HasValue ? "BORN " + p.Identity.BirthYear.Value.ToString(Ci) : "BORN: not told";
            string name = p.Identity.DisplayName.Length > 0 ? "\n" + p.Identity.DisplayName : "";
            // where the first chapter lies close to the start, the words of the birth go under the point and leave it its room
            int now = Math.Max(PersonalProfile.ThisYear, p.Financial.Year ?? 0), start = Start(p, now);
            bool close = p.Timeline.Count > 0 && Middle(p.Timeline[0]) - start < (now - start) / 8f;
            Label($"<b>{year}</b>{name}", birthPos + new Vector3(0, close ? -3.2f : 3.2f, -2f), .28f, White, true);
        }

        // ------------------------------------------------------------------ 2. 5-Tier Economic Topology & Quintile Rungs

        void BuildEconomicTopology(LineMeshBuilder lines, SurfaceMeshBuilder surfaces, PersonalProfile p)
        {
            // Five economic tiers as translucent terraced strips from BirthX to FutureX
            string[] tiers = { "GOVERNMENT BEDROCK", "RAW MATERIALS", "MANUFACTURING", "SERVICES", "TECH & AI FRONTIER" };
            Color[] colors =
            {
                EconomyStyle.Government,
                Color.Lerp(EconomyStyle.Matter, EconomyStyle.Life, .45f),
                new Color(.42f, .52f, .64f),
                EconomyStyle.Wages,
                Gold
            };

            for (int t = 0; t < tiers.Length; t++)
            {
                float y = FloorY + t * (EconomicTopY / 4.4f);
                float zBack = -14f + t * 2.2f;
                float zFront = 14f - t * 1.4f;
                Color fill = colors[t].WithAlpha(t == 0 ? .11f : .07f);
                surfaces.AddBand(
                    new[] { new Vector3(BirthX, y, zBack), new Vector3(PresentX, y, zBack), new Vector3(FutureX, y, zBack * .8f) },
                    new[] { new Vector3(BirthX, y, zFront), new Vector3(PresentX, y, zFront), new Vector3(FutureX, y, zFront * .8f) },
                    new[] { (Color32)fill, (Color32)fill, (Color32)fill.WithAlpha(fill.a * .4f) }, 0, .9f);

                lines.AddSegment(new Vector3(BirthX, y, zBack), new Vector3(FutureX, y, zBack * .8f), colors[t].WithAlpha(.28f), 1.1f, 0, 0);
                Label(tiers[t], new Vector3(BirthX - 1f, y + .6f, zBack), .20f, Color.Lerp(colors[t], White, .3f));
            }

            // Quintile elevation ruler at the Present Crest (2026)
            string[] quintiles = { "Bottom 20%", "Lower-Mid", "Middle 20%", "Upper-Mid", "Top 20%", "Top 1%" };
            float[] qVals = { .10f, .30f, .50f, .70f, .88f, .99f };
            // the ruler only where something is told that it could measure
            bool told = p.Financial.IncomePercentile.HasValue || p.Timeline.Exists(c => c.EconomicLevel.HasValue);
            for (int q = 0; told && q < quintiles.Length; q++)
            {
                float y = EconY(qVals[q]);
                lines.AddSegment(new Vector3(PresentX, y, -12f), new Vector3(PresentX, y, 12f), White.WithAlpha(.16f), 1f, 0, 0);
                Label(quintiles[q], new Vector3(PresentX - 1.5f, y + .3f, -13.5f), .18f, Steel);
            }

            // Present Crest glowing vertical plane marker (Nov 2026)
            lines.AddSegment(new Vector3(PresentX, FloorY - 2f, -14f), new Vector3(PresentX, EconomicTopY + 4f, -14f), Gold.WithAlpha(.7f), 2.4f, 0, 0, 1.3f);
            lines.AddSegment(new Vector3(PresentX, FloorY - 2f, 14f), new Vector3(PresentX, EconomicTopY + 4f, 14f), Gold.WithAlpha(.7f), 2.4f, 0, 0, 1.3f);
            lines.AddSegment(new Vector3(PresentX, EconomicTopY + 4f, -14f), new Vector3(PresentX, EconomicTopY + 4f, 14f), Gold.WithAlpha(.5f), 1.8f, 0, 0, 1.2f);
            Label("<b>PRESENT FRONTIER · NOV 2026</b>\nUS GDP $33.01T · Fed 3.75–4.00% · AI Boom", new Vector3(PresentX, EconomicTopY + 6.5f, 0f), .27f, Gold, true);
        }

        // ------------------------------------------------------------------ 3. Life Timeline, Happiness & Calendar Pulse

        /// <summary>
        /// The year the drawing begins: the birth where it is told, else some years before the first chapter; no word says when that is.
        /// </summary>
        static int Start(PersonalProfile p, int now)
        {
            if (p.Identity.BirthYear.HasValue) return p.Identity.BirthYear.Value;
            if (p.Timeline.Count == 0) return now - 30;
            int first = p.Timeline[0].Year;
            return first - Math.Max(5, (now - first) / 6);
        }

        void BuildLifeTimelineAndCalendar(LineMeshBuilder lines, LineMeshBuilder glow, PacketMeshBuilder packets, PersonalProfile p)
        {
            int now = Math.Max(PersonalProfile.ThisYear, p.Financial.Year ?? 0);
            int birth = Start(p, now);
            float YearX(double yr) => Mathf.Lerp(BirthX, PresentX, Mathf.Clamp01((float)((yr - birth) / Math.Max(1.0, now - birth))));

            // Calendar activity bars along floor (Z = +10)
            int maxEv = 1;
            foreach (var c in p.Calendar) if (c.EventCount > maxEv) maxEv = c.EventCount.Value;
            int first = 0, last = 0;
            foreach (var c in p.Calendar)
            {
                if (!c.EventCount.HasValue) continue;
                if (first == 0) first = c.Year;
                last = c.Year;
                float x = YearX(c.Year);
                float h = 1.0f + 5.5f * (c.EventCount.Value / (float)maxEv);
                Color col = Color.Lerp(Steel, Cyan, c.TravelIntensity ?? 0).WithAlpha(.55f);
                lines.AddSegment(new Vector3(x, FloorY, 9.5f), new Vector3(x, FloorY + h, 9.5f), col, 3.2f, 0.08f, 0);
            }
            if (first != 0) Label($"GOOGLE CALENDAR PULSE ({first}–{last})", new Vector3(0f, FloorY + .6f, 12.2f), .20f, Cyan);

            // Life chapters economic spline (gold) + happiness/autonomy spline (emerald)
            var econPts = new List<LinePoint>();
            var happyPts = new List<LinePoint>();
            var pktPts = new List<Vector3>();

            bool levels = p.Financial.IncomePercentile.HasValue || p.Timeline.Exists(c => c.EconomicLevel.HasValue);
            // the line of happiness goes only through chapters that have it, and with fewer than two there is none
            bool happy = p.Timeline.FindAll(c => c.Happiness.HasValue).Count >= 2;
            Color lineCol = levels ? Gold : Steel;

            Vector3 startP = new Vector3(BirthX, EconY(born), 0f);
            econPts.Add(new LinePoint(startP, Steel.WithAlpha(.75f), 3.4f, .06f, 1.2f));
            pktPts.Add(startP);

            var nodePositions = new List<Vector3>();
            for (int i = 0; i < p.Timeline.Count; i++)
            {
                var ch = p.Timeline[i];
                float x = YearX(Middle(ch));
                Vector3 pos = new Vector3(x, EconY(high[i]), 0f);
                nodePositions.Add(pos);

                bool level = ch.EconomicLevel.HasValue, role = ch.JevCausalRole.Length > 0;
                Color roleCol = !level ? Steel : role ? RoleColor(ch.JevCausalRole) : Gold;
                Color onLine = !level ? Steel : role ? Color.Lerp(Gold, roleCol, .35f) : Gold;
                float agency = ch.Agency ?? .5f;
                econPts.Add(new LinePoint(pos, onLine, 3.8f + 1.2f * agency, .07f, 1.35f));
                pktPts.Add(pos);

                // Milestone ring + vertical drop + concise label (staggered height to stay crisp)
                DrawRing(glow, pos, .85f + .35f * agency, roleCol, 2.4f, 1.5f);
                lines.AddSegment(new Vector3(x, FloorY, 0f), pos, roleCol.WithAlpha(.28f), 1.1f, 0, 0);
                if (happy && ch.Happiness is float feeling)
                {
                    Vector3 hpos = new Vector3(x, EconY(feeling), 4.5f);
                    happyPts.Add(new LinePoint(hpos, Color.Lerp(Rose, Emerald, feeling).WithAlpha(.85f), 2.5f, .05f, 1.1f));
                    lines.AddSegment(pos, hpos, Emerald.WithAlpha(.22f), 1f, 0, 0);
                }

                float lift = 2.4f + (i % 3) * 2.1f;
                string shortTitle = ch.Title.Length > 34 ? ch.Title.Substring(0, 32) + "…" : ch.Title;
                string said = role ? ch.JevCausalRole.Replace('_', ' ') : "";
                if (level && ch.Happiness.HasValue) said += (said.Length > 0 ? " · " : "") + $"happy \u2248{Mathf.RoundToInt(ch.Happiness.Value * 100)}%";
                string text = $"<b>{ch.Year}</b>";
                if (shortTitle.Length > 0) text += " · " + shortTitle;
                if (said.Length > 0) text += $"\n<size=80%>{said}</size>";
                Label(text, pos + new Vector3(0f, lift, (i % 2 == 0 ? -1.4f : 1.4f)), .20f, Color.Lerp(roleCol, White, .45f), true);

                // Causal arc from previous chapter
                if (i > 0)
                {
                    DrawArc(lines, nodePositions[i - 1], pos, roleCol.WithAlpha(.35f), 1.3f, 2.2f);
                }
            }

            // Connect to current 2026 frontier node
            bool ranked = p.Financial.IncomePercentile.HasValue;
            Vector3 nowPos = new Vector3(PresentX, EconY(today), 0f);
            econPts.Add(new LinePoint(nowPos, ranked ? White : Steel, 4.4f, .08f, 1.6f));
            pktPts.Add(nowPos);

            glow.AddFlowPath(econPts, 0, .35f);
            if (happy)
            {
                if (p.Intelligence.HappinessScore is float score)
                    happyPts.Add(new LinePoint(new Vector3(PresentX, EconY(score / 100f), 4.5f), Emerald, 2.8f, .05f, 1.2f));
                lines.AddFlowPath(happyPts, 0, .25f, .5f);
            }
            packets.AddLane(pktPts, PacketKind.Capital, lineCol, 1.6f, 16f, 5.5f, 0, 1.2f);

            // Present actor glowing beacon + Fear vs Desire force vectors
            DrawRing(glow, nowPos, 1.6f, ranked ? White : Steel, 3.2f, 1.8f);
            DrawRing(glow, nowPos + Vector3.up * .1f, 2.2f, ranked ? Gold : Steel, 2.0f, 1.4f);
            var money = new List<string>();
            if (p.Financial.IncomePercentile is float rank) money.Add($"Income {Mathf.RoundToInt(rank * 100)}%ile");
            else if (p.Financial.AnnualIncome is double income) money.Add($"Income {PersonLife.Money(income)} a year");
            if (p.Financial.NetWorth is double worth) money.Add("NW " + PersonLife.Money(worth));
            string you = string.Join(" · ", money);
            if (p.Financial.MonthlyTargetBurn is double burn) you += (you.Length > 0 ? "\n" : "") + $"Target ${burn:N0}/mo";
            if (you.Length == 0)
            {
                List<string> other = PersonalPanel.OtherMoney(p.Financial);
                you = other.Count == 0 ? "Money: not told"
                    : "Income, worth and cost: not told\n" + string.Join(" · ", other.GetRange(0, Math.Min(3, other.Count)));
            }

            Label($"<b>YOU · 2026</b>\n{you}", nowPos + new Vector3(-2.5f, ranked ? 4.2f : 9f, -3.5f), .24f, White, true);

            // Fear (ice push back/down) vs Desire (rose pull forward/up) arrows at the present crest, where told
            if (p.Motives.FearShare is float fear)
            {
                Vector3 fearEnd = nowPos + new Vector3(-6.5f * fear - 1.5f, -3.5f * fear, -4f);
                DrawArc(glow, nowPos, fearEnd, Ice, 2.6f, 1.2f);
                Label($"FEAR (≈{Mathf.RoundToInt(fear * 100)}%)" + Named(p.Motives.DominantFears), fearEnd + Vector3.down * 1.4f, .19f, Ice, true);
            }
            if (p.Motives.DesireShare is float wish)
            {
                Vector3 desireEnd = nowPos + new Vector3(7.5f * wish + 1.5f, 4.5f * wish, 4f);
                DrawArc(glow, nowPos, desireEnd, Rose, 2.6f, 1.4f);
                Label($"DESIRE (≈{Mathf.RoundToInt(wish * 100)}%)" + Named(p.Motives.DominantDesires), desireEnd + Vector3.up * 1.4f, .19f, Rose, true);
            }
        }

        /// <summary>The first fear or wish the file names, under its arrow; no word where it names none.</summary>
        static string Named(List<string> all) => all.Count == 0 ? "" : "\n" + PersonalProfile.Words(all[0], 44);

        // ------------------------------------------------------------------ 4. Economic Rivers & 2026-2027 Predictive Cones

        void BuildEconomicRiversAndFuture(LineMeshBuilder lines, LineMeshBuilder glow, PacketMeshBuilder packets, PersonalProfile p)
        {
            Vector3 nowPos = new Vector3(PresentX, EconY(today), 0f);

            // Candidate economic rivers fanning out into 2026-2027 (top 6 of the file). Without a verdict and a score one is steel, of
            // middle width, and ends at half height
            int rCount = Math.Min(6, p.Rivers.Count);
            for (int i = 0; i < rCount; i++)
            {
                var rv = p.Rivers[i];
                float zOff = (i - (rCount - 1) * .5f) * 4.4f;
                float score = rv.JevCompositeScore ?? 2f;
                float yOff = EconY(Mathf.Clamp01(score / 4f));
                Vector3 riverEnd = new Vector3(PresentX + 14f, yOff, zOff);

                Color rc = rv.JevVerdict == "prioritize_now" ? Gold
                    : rv.JevVerdict == "build_as_option" ? Cyan
                    : rv.JevVerdict == "cap_downside_exit" ? Rose
                    : Steel;

                var arcPts = BuildArcPoints(nowPos, riverEnd, 20, 2.4f + .5f * i);
                var linePts = new LinePoint[arcPts.Length];
                float w = 1.6f + score * 1.2f;
                for (int k = 0; k < arcPts.Length; k++) linePts[k] = new LinePoint(arcPts[k], rc.WithAlpha(.82f), w, .04f, 1.25f);
                lines.AddFlowPath(linePts, 0, .4f, i * .17f);

                float rate = Mathf.Clamp(0.6f + (rv.JevCashViability ?? 2f) * 0.7f, 0.5f, 3.2f);
                packets.AddLane(arcPts, PacketKind.Money, rc, rate, 12f, 4.8f + score, 0, 1.2f, 0, i * .21f);
                DrawRing(glow, riverEnd, .65f + .2f * score, rc, 2.2f, 1.4f);

                string shortName = rv.Name.Length > 34 ? rv.Name.Substring(0, 32) + "…" : rv.Name;
                var said = new List<string>();
                if (rv.JevVerdict.Length > 0) said.Add(rv.JevVerdict.Replace('_', ' ').ToUpperInvariant());
                if (rv.JevCompositeScore.HasValue) said.Add($"Jev {rv.JevCompositeScore.Value:0.0}/4");
                else if (rv.JevVerdict.Length > 0) said.Add("Jev");
                double? low = rv.MonthlyPotentialLow / 1000.0, most = rv.MonthlyPotentialHigh / 1000.0;
                if (low.HasValue && most.HasValue) said.Add($"${low:0.#}K–${most:0.#}K/mo");
                else if (low.HasValue) said.Add($"from ${low:0.#}K/mo");
                else if (most.HasValue) said.Add($"up to ${most:0.#}K/mo");
                int rank = p.WayRank(rv);
                string title = rank > 0 ? $"<b>#{rank} {shortName}</b>" : $"<b>{shortName}</b>";
                if (said.Count > 0) title += $"\n<size=80%>{string.Join(" · ", said)}</size>";
                Label(title, riverEnd + new Vector3(1.5f, 1.5f, 0f), .19f, Color.Lerp(rc, White, .35f), true);
            }

            // Three branching 2026 -> 2027+ predictive scenarios. Without an end level one ends as high as today
            int sCount = p.Intelligence.Scenarios.Count;
            for (int i = 0; i < sCount; i++)
            {
                var sc = p.Intelligence.Scenarios[i];
                float zOff = (i - (sCount - 1) * .5f) * 9.5f;
                Vector3 endPos = new Vector3(FutureX, EconY(sc.EndEconomicLevel ?? today), zOff);
                Color col = sc.ColorRole.Length == 0 ? Steel
                    : sc.ColorRole == "gold" ? Gold : (sc.ColorRole == "cyan" || sc.ColorRole == "blue") ? Cyan : Rose;

                float chance = sc.Probability ?? .33f;
                var arcPts = BuildArcPoints(nowPos, endPos, 26, 3.0f);
                var linePts = new LinePoint[arcPts.Length];
                for (int k = 0; k < arcPts.Length; k++) linePts[k] = new LinePoint(arcPts[k], col.WithAlpha(.9f), 2.8f + 3f * chance, .06f, 1.5f);
                glow.AddFlowPath(linePts, 0, .35f, i * .3f);
                packets.AddLane(arcPts, PacketKind.Capital, col, 1.1f + chance * 1.6f, 14f, 6f, 0, 1.3f, 0, i * .33f);
                DrawRing(glow, endPos, 1.3f, col, 2.8f, 1.7f);

                var said = new List<string>();
                if (sc.Probability is float odds) said.Add($"p \u2248{Mathf.RoundToInt(odds * 100)}%");
                if (sc.EndEconomicLevel is float econ) said.Add($"Econ \u2248{Mathf.RoundToInt(econ * 100)}%");
                if (sc.EndHappiness is float joy) said.Add($"Happy \u2248{Mathf.RoundToInt(joy * 100)}%");
                string title = $"<b>2027+: {(sc.Name.Length > 0 ? sc.Name : "a future")}</b>";
                if (said.Count > 0) title += $"\n<size=82%>{string.Join(" · ", said)}</size>";
                Label(title, endPos + new Vector3(1.2f, 2.6f, 0f), .22f, Color.Lerp(col, White, .4f), true);
            }
        }

        // ------------------------------------------------------------------ 5. Floating Global Fame Cloud & Relative Position

        void BuildFameCloud(LineMeshBuilder lines, LineMeshBuilder glow, PacketMeshBuilder packets, PersonalProfile p)
        {
            Vector3 cloudCenter = new Vector3(PresentX + 4f, (FameBaseY + FameTopY) * .5f, 0f);
            float FameY(double followers)
            {
                // Logarithmic altitude: 10^3 -> FameBaseY, 10^9 -> FameTopY
                float logF = (float)Math.Log10(Math.Max(100.0, followers));
                return Mathf.Lerp(FameBaseY, FameTopY, Mathf.Clamp01((logF - 3f) / 6f));
            }

            // Draw the real global Instagram fame cloud (1,074 public figures from Data/social/people.json)
            var cloudPositions = new Dictionary<int, Vector3>();
            if (socialPeople != null && socialPeople.people != null)
            {
                var rnd = new System.Random(2026);
                for (int i = 0; i < socialPeople.people.Length; i++)
                {
                    var sp = socialPeople.people[i];
                    Vector3 layout = sp.Layout;
                    float y = FameY(sp.fol);
                    Vector3 pos = new Vector3(cloudCenter.x + layout.x * 26f, y, cloudCenter.z + layout.z * 20f);
                    cloudPositions[sp.Index] = pos;

                    float r = .16f + .45f * sp.Fame;
                    Color c = sp.firms != null && sp.firms.Length > 0 ? Gold.WithAlpha(.75f) : White.WithAlpha(.45f + .35f * sp.Fame);
                    lines.AddSegment(pos - Vector3.right * r, pos + Vector3.right * r, c, 1.5f, 0, 0);
                    lines.AddSegment(pos - Vector3.up * r, pos + Vector3.up * r, c, 1.5f, 0, 0);
                }

                // Label 4 iconic reference anchors in the cloud so relative scale reads immediately
                var sorted = new List<SocialPeople.Person>(socialPeople.people);
                sorted.Sort((a, b) => b.fol.CompareTo(a.fol));
                for (int k = 0; k < Math.Min(4, sorted.Count); k++)
                {
                    var top = sorted[k];
                    if (cloudPositions.TryGetValue(top.Index, out Vector3 tp))
                        Label($"{top.name} ({ActorPredictor.FormatFollowers(top.fol)})", tp + Vector3.up * 1.4f, .18f, White.WithAlpha(.85f));
                }
            }

            // your place, where the followers are told; without them there is no star and nothing that leaves it
            if (p.Fame.Followers is double followers) BuildYou(lines, glow, packets, p, followers, FameY, cloudPositions, cloudCenter);
            else Label("<b>YOU IN THE FAME CLOUD</b>\nFollowers: not told", new Vector3(PresentX - 8f, FameBaseY + 2.8f, -3f), .24f, Steel, true);

            // Jev's 3D Fame vs. Happiness & Autonomy Curve floating beside the cloud (X = PresentX + 34)
            if (actorPriors != null && actorPriors.FameTiers.Count > 0)
            {
                float curveX = PresentX + 32f;
                var happyCurve = new List<LinePoint>();
                var autoCurve = new List<LinePoint>();
                for (int i = 0; i < actorPriors.FameTiers.Count; i++)
                {
                    var ft = actorPriors.FameTiers[i];
                    float y = Mathf.Lerp(FameBaseY, FameTopY, i / (float)Math.Max(1, actorPriors.FameTiers.Count - 1));
                    float hx = curveX + (ft.Happiness.Score / 4f) * 10f;
                    float ax = curveX + (ft.Autonomy.Score / 4f) * 10f;
                    happyCurve.Add(new LinePoint(new Vector3(hx, y, 6f), Emerald, 3.0f, 0, 1.3f));
                    autoCurve.Add(new LinePoint(new Vector3(ax, y, 6.4f), Cyan, 2.2f, 0, 1.1f));
                    if (ft.Id == p.Fame.FameTierId)
                        DrawRing(glow, new Vector3(hx, y, 6f), 1.2f, Gold, 2.6f, 1.7f);
                    Label($"{ft.Name}\n<size=80%>happy {ft.Happiness.Score:0.0}/4 · auto {ft.Autonomy.Score:0.0}/4</size>",
                        new Vector3(curveX + 12f, y, 6f), .17f, ft.Id == p.Fame.FameTierId ? Gold : Steel);
                }
                glow.AddPolyline(happyCurve, 0);
                lines.AddPolyline(autoCurve, 0);
                Label("<b>FAME AND HAPPINESS ≈</b>\n<size=80%>Judged by an AI model. Green: happiness · Cyan: autonomy (peaks at Domain Specialist)</size>",
                    new Vector3(curveX + 6f, FameTopY + 3.5f, 6f), .21f, Emerald, true);
            }

            Label("<b>GLOBAL INSTAGRAM FAME CLOUD</b>\n<size=80%>1,074 most-followed accounts · vertical axis = log10(followers)</size>",
                new Vector3(cloudCenter.x, FameTopY + 4.5f, -4f), .26f, White, true);
        }

        /// <summary>Your star at your followers' height, tied to where you stand in money, and the arcs to those in the cloud you reach.</summary>
        void BuildYou(LineMeshBuilder lines, LineMeshBuilder glow, PacketMeshBuilder packets, PersonalProfile p, double followers,
            Func<double, float> fameY, Dictionary<int, Vector3> cloudPositions, Vector3 cloudCenter)
        {
            // YOUR star positioned at exact logarithmic follower altitude!
            Vector3 yourFamePos = new Vector3(PresentX, fameY(followers), 0f);
            Vector3 nowPos = new Vector3(PresentX, EconY(today), 0f);

            // Vertical tether linking your economic position to your fame altitude
            var tether = new[] { nowPos, yourFamePos };
            lines.AddSegment(nowPos, yourFamePos, Cyan.WithAlpha(.55f), 2.0f, 0, 0, 1.2f);
            packets.AddLane(tether, PacketKind.People, Cyan, 1.0f, 10f, 4.5f, 0, 1.2f, 0, .2f);

            DrawRing(glow, yourFamePos, 1.8f, Cyan, 3.2f, 1.8f);
            DrawRing(glow, yourFamePos, 2.5f, White.WithAlpha(.7f), 1.8f, 1.3f);
            string handleTag = string.IsNullOrEmpty(p.Fame.Handle) ? p.Identity.DisplayName : "@" + p.Fame.Handle;
            string text = "<b>YOU IN THE FAME CLOUD</b>";
            if (handleTag.Length > 0) text += " · " + handleTag;
            text += $"\n{ActorPredictor.FormatFollowers(followers)} followers";
            if (p.Fame.Mutuals.HasValue) text += $" · {p.Fame.Mutuals.Value} mutuals";
            if (p.Fame.CloudOverlapCount.HasValue) text += $" · {p.Fame.CloudOverlapCount.Value} cloud overlaps";
            if (p.Fame.FameTierId.Length > 0) text += $"\n<size=82%>Tier: {p.Fame.FameTierId.Replace('_', ' ')}</size>";
            Label(text, yourFamePos + new Vector3(-8f, 2.8f, -3f), .24f, Cyan, true);

            // Shimmering bridge arcs to your actual 1st- and 2nd-degree global fame cloud overlaps
            int shownBridges = Math.Min(8, p.Fame.CloudBridges.Count);
            for (int i = 0; i < shownBridges; i++)
            {
                var br = p.Fame.CloudBridges[i];
                Vector3 target;
                if (br.CloudIndex >= 0 && cloudPositions.TryGetValue(br.CloudIndex, out Vector3 exact)) target = exact;
                else if (br.CloudFollowers is double theirs)
                {
                    float ang = i * 2.1f;
                    target = new Vector3(cloudCenter.x + Mathf.Cos(ang) * 18f, fameY(theirs), Mathf.Sin(ang) * 14f);
                }
                else continue;
                Color bc = br.Degree == 1 ? Gold : White.WithAlpha(.5f);
                var pts = BuildArcPoints(yourFamePos, target, 18, 2.2f);
                var lpts = new LinePoint[pts.Length];
                for (int k = 0; k < pts.Length; k++) lpts[k] = new LinePoint(pts[k], bc, br.Degree == 1 ? 2.4f : 1.3f, 0, 1.2f);
                glow.AddFlowPath(lpts, 0, .35f, i * .15f);
                if (i < 5)
                {
                    var said = new List<string>();
                    if (br.Degree.HasValue) said.Add($"deg {br.Degree.Value}");
                    if (br.CloudFollowers.HasValue) said.Add(ActorPredictor.FormatFollowers(br.CloudFollowers.Value));
                    Label(said.Count > 0 ? $"{br.Name} ({string.Join(" · ", said)})" : br.Name,
                        target + Vector3.up * 1.1f, .18f, br.Degree == 1 ? Gold : White, true);
                }
            }
        }

        // ------------------------------------------------------------------ Helpers

        static float EconY(float norm) => FloorY + Mathf.Clamp01(norm) * EconomicTopY;

        static Color RoleColor(string role)
        {
            switch (role)
            {
                case "breakthrough": return Gold;
                case "foundation": return EconomyStyle.Wages;
                case "network_asset": return Cyan;
                case "trap_or_drag": return Rose;
                default: return Emerald;
            }
        }

        static Vector3[] BuildArcPoints(Vector3 a, Vector3 b, int steps, float lift)
        {
            var pts = new Vector3[steps];
            for (int i = 0; i < steps; i++)
            {
                float t = i / (float)(steps - 1);
                pts[i] = Vector3.Lerp(a, b, t) + Vector3.up * (Mathf.Sin(t * Mathf.PI) * lift);
            }
            return pts;
        }

        static void DrawArc(LineMeshBuilder b, Vector3 from, Vector3 to, Color c, float width, float lift)
        {
            var pts = BuildArcPoints(from, to, 18, lift);
            b.AddPolyline(pts, c, width, 0, 0, 1.1f);
        }

        static void DrawRing(LineMeshBuilder b, Vector3 center, float radius, Color c, float width, float intensity)
        {
            const int N = 29;
            var pts = new Vector3[N];
            for (int i = 0; i < N; i++)
            {
                float a = i * Mathf.PI * 2f / (N - 1);
                pts[i] = center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, 0f);
            }
            b.AddPolyline(pts, c, width, 0, 0, intensity);
        }

        void AddLines(string name, LineMeshBuilder b, bool additive, int queue, float pulse)
        {
            if (b.VertexCount == 0) return;
            Mesh m = b.ToMesh(name); owned.Add(m);
            Material mat = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, queue, additive, 0, pulse)); owned.Add(mat);
            if (pulse > 0) { mat.SetFloat("_FlowFreq", 1.2f); mat.SetFloat("_FlowSpeed", .45f); }
            var r = AddMesh(name, m, mat); r.transform.SetParent(content.transform, false);
        }

        void AddSurfaces(string name, SurfaceMeshBuilder b, int queue)
        {
            if (b.VertexCount == 0) return;
            Mesh m = b.ToMesh(name); owned.Add(m);
            Material mat = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, queue)); owned.Add(mat);
            mat.SetFloat("_EdgeSoft", 0);
            var r = AddMesh(name, m, mat); r.transform.SetParent(content.transform, false);
        }

        void AddPackets(string name, PacketMeshBuilder b, int queue)
        {
            if (b.VertexCount == 0) return;
            Mesh m = b.ToMesh(name); owned.Add(m);
            Material mat = GraphMaterials.Raw(GraphMaterials.Packets(Color.white, 1, queue)); owned.Add(mat);
            var r = AddMesh(name, m, mat); r.transform.SetParent(content.transform, false);
        }

        TextMeshPro Label(string text, Vector3 at, float scale, Color color, bool plated = false)
        {
            var go = new GameObject("PersonalLabel");
            go.transform.SetParent(content.transform, false);
            go.transform.localPosition = at;
            var t = go.AddComponent<TextMeshPro>();
            t.text = text;
            t.fontSize = 24;
            t.alignment = TextAlignmentOptions.Center;
            t.color = color;
            t.textWrappingMode = TextWrappingModes.NoWrap;
            t.rectTransform.sizeDelta = new Vector2(56, 10);
            go.transform.localScale = Vector3.one * scale;
            if (plated)
            {
                plates.Raise(t);
                plates.AttachPlate(t, AddMesh);
            }
            worldLabels.Add(t);
            return t;
        }

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            plates.Clear();
            owned.Clear();
            worldLabels.Clear();
            content = null;
        }

        void OnDestroy()
        {
            Clear();
            if (Instance == this) Instance = null;
        }
    }
}
