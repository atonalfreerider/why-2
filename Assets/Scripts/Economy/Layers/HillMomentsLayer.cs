using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;
using Roles = Why.Economy.EconomyStyle.Roles;

namespace Why.Economy.Layers
{
    /// <summary>
    /// The government's key moments as the topology the economy has to adapt to (the user's seventh direction, verbatim in
    /// Docs/research/advantage/brief-v5.md; Docs/hills-design/POLITICS.md, "Moments as topology"). In the landscape view
    /// ("Layers of the economy", where each industry is a ridge through time as wide as its share of value added) a key
    /// moment stands on the land at its date (<see cref="HillLandscape.Z"/>) as a solid upright plate across the ridge of an
    /// industry it touched with a score of <see cref="MinScore"/> or more: in the colour of its kind
    /// (<see cref="HillPoliticsLayer.KindColor"/>), its top <see cref="HeightPerPoint"/> times the score over the ridge.
    /// At most <see cref="Most"/> stand: those of the last <see cref="RecentYears"/> years first, then the strongest
    /// before, and on one ridge none within <see cref="Apart"/> of another, so that no plate hides behind its neighbour.
    /// <para>The scores are Jev's (TypeSafe's model): how directly the moment changed the rules, costs, demand or competition
    /// the industry faced in the United States in the five years after it, 0-4 (<see cref="Politics.Touch"/>;
    /// Tools/politics/touches.py, Docs/research/politics/touches.json). They are judgments, not measurements: a plate is dim
    /// where Jev's answer was uncertain (confidence under <see cref="Uncertain"/>, the history view's walls' rule). The government's own
    /// two industries (federal; state and local) lie in the bedrock with no ridge, so they carry no plate (the politics panel
    /// lists them), nor do the moments before the land's first year (1947: Bretton Woods). The past is darker
    /// (<see cref="FadeYears"/>, <see cref="PastLight"/>).</para>
    /// <para>One moment is named at first sight, the strongest of the latest; the others when the pointer comes to their
    /// plate. More names would not fit beside the eight industries and the five layers.</para>
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillMomentsLayer : GraphLayer
    {
        /// <summary>The view the plates stand in: "Layers of the economy", whose ridges they stand on.</summary>
        public const string View = "landscape";

        /// <summary>The smoke check after every capture of the view, and the sequence <c>-smokeextra moments</c>.</summary>
        public const string CheckName = "moments", Sequence = "moments";

        /// <summary>Ticks after the land's layer (55), whose land it reads in the same frame, and the politics layer (67), whose
        /// Prepare parses politics.json (this layer's Prepare does nothing, so their shared tier of workers does not matter).</summary>
        public override int Order => 68;

        /// <summary>
        /// The least score a touch gets a plate at: Jev's level 2, "a clear but secondary effect: the moment itself changed the
        /// rules, costs, demand or competition" of the industry "more than it changed most industries'". Below it (1: only at
        /// one remove, through a minor input or another industry's business; 0: not at all, or only through the economy as a
        /// whole) the moment did not change the industry's own ground. The politics panel lists the same touches.
        /// </summary>
        public const float MinScore = 2;

        /// <summary>The moments of this many years before the year shown come first.</summary>
        const float RecentYears = 3;

        /// <summary>Plates at most; units of land a point of score stands over the ridge; a plate's thickness along time, and
        /// how far apart two on one ridge stand at least.</summary>
        const int Most = 24;
        const float HeightPerPoint = 1.8f, Thick = 1.1f, Apart = 4;

        /// <summary>A plate covers the ridge where it stands higher than this share of its own top.</summary>
        const float Shoulder = .3f;

        /// <summary>The past darkens: a plate this many years before the year shown keeps <see cref="PastLight"/> of its colour.</summary>
        const float FadeYears = 20, PastLight = .45f;

        /// <summary>Never past the crest: a moment of the year shown stands on the crest's own hills.</summary>
        const float CrestClear = 1;

        /// <summary>
        /// The years before the year shown whose moments, with the year shown's own, are drawn in together toward the crest
        /// (<see cref="MomentZ"/>): the crest stands at the year's start, so the year's moments (and the last weeks of the year
        /// before) would all stand past it, and clamped there they would stand in one row; drawn in, they keep their order.
        /// </summary>
        const float CrestLead = 3;

        /// <summary>Jev's confidence under which a judgment is uncertain (the history view's walls, the judge's report).</summary>
        const float Uncertain = .15f;

        /// <summary>Where a ridge is searched for: this many samples across the reach of its slices around the plate's year, each edge
        /// then found to a thousandth of a sample by halving; the least relief (world units) that counts as standing.</summary>
        const int ScanSteps = 64, EdgeSteps = 10;

        const float Relief = .001f;

        /// <summary>How near the pointer comes to a plate's top before it is named (px at 1080 lines).</summary>
        const float NearPx = 40;

        /// <summary>The place of the pointed plate's name among the labels of one priority: before the hills' names.</summary>
        const float PointedRank = 3000;

        /// <summary>The years <c>-smokeextra moments</c> captures, the wait for a year's land, and the settling after a focus (the
        /// smoke test's own, 2.6 s).</summary>
        static readonly int[] SmokeYears = { 1985, 2025 };

        const float LandWaitSeconds = 30, SettleSeconds = 2.6f;

        /// <summary>The emphasis keys (EmphasisTable's moments rows: the landscape view only): the plates and their names.</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("moments", "plates", "names");

        static readonly bool SmokeRun = Array.IndexOf(Environment.GetCommandLineArgs(), "-smoketest") >= 0;
        static readonly CultureInfo Ci = CultureInfo.InvariantCulture;

        struct Candidate
        {
            public Politics.Moment Moment;
            public Politics.Touch Touch;
            public int Industry;
            public bool Recent;
        }

        /// <summary>A plate that stands: the ends of its top edge and the name it takes.</summary>
        struct Plate
        {
            public Vector3 Left, Right;
            public int Industry;
            public HillLabel Name;
        }

        GameObject content;
        CutPiece piece;
        HillLandscape builtLand;
        Politics builtModel;
        readonly Cut cut = new Cut { Quiet = .2f };
        readonly List<Candidate> candidates = new List<Candidate>();
        readonly List<Plate> plates = new List<Plate>();
        readonly List<HillLabel> labels = new List<HillLabel>(2);
        readonly List<(LabelSpec spec, Rect letters, float em)> shownLabels = new List<(LabelSpec, Rect, float)>();
        /// <summary>The plate named at first sight, the one the pointer has come to, and whether names are on screen.</summary>
        int first = -1, near = -1;
        bool named;

        /// <summary>What the last build drew and left out: the touches of <see cref="MinScore"/> or more it could draw (on the
        /// land, up to the year, with a ridge), those on the government's own industries, those before the land's first year,
        /// and touches on an industry the land does not have.</summary>
        int government, early, unknown;

        // ------------------------------------------------------------------ life cycle

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            EconomyStage.Land().Place(transform);
            if (!SmokeRun) return;
            SmokeChecks.Register(CheckName, CheckView);
            SmokeChecks.RegisterSequence(Sequence, Smoke());
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            HillLandscape land = HillLandscapeLayer.Current;
            Politics model = Politics.Get();
            bool here = LandView.PresetId == View;
            // built only where it is drawn: a year changed in another view waits until the landscape is shown again. Until its
            // turn to rebuild (HillRebuilds), as every hills layer, it keeps what it drew: the replay's years do not blink
            if (here && (content == null || land != builtLand || model != builtModel) && land != null && model != null &&
                LandService.Model?.Data != null && HillRebuilds.Take())
                Build(land, model);
            piece?.Follow(Keys[0]);
            bool show = here && content != null;
            int at = show ? Near(rig.Cam) : -1;
            if (show == named && at == near) return;
            named = show;
            near = at;
            labels.Clear();
            if (show && first >= 0) labels.Add(plates[first].Name);
            if (show && near >= 0 && near != first) labels.Add(plates[near].Name);
            // the pointed plate is named before every hill, so that it never goes without its name; the hills' names stay
            // where they are unless it needs their place
            for (int i = 0; i < plates.Count; i++) plates[i].Name.Rank = i == near ? PointedRank : 0;
            if (labels.Count > 0) HillLabels.Set(this, labels);
            else HillLabels.Clear(this);
        }

        /// <summary>The plate whose top edge the pointer is nearest to, within <see cref="NearPx"/>.</summary>
        int Near(Camera camera)
        {
            if (!PointerInput.Available) return -1;
            var frame = EconomyStage.Land();
            Vector2 pointer = PointerInput.Position;
            float best = NearPx * camera.pixelHeight / 1080f;
            int found = -1;
            for (int i = 0; i < plates.Count; i++)
            {
                Vector3 a = camera.WorldToScreenPoint(frame.World(plates[i].Left)), b = camera.WorldToScreenPoint(frame.World(plates[i].Right));
                if (a.z <= 0 || b.z <= 0) continue;
                Vector2 along = (Vector2)b - (Vector2)a;
                float t = along.sqrMagnitude > 0 ? Mathf.Clamp01(Vector2.Dot(pointer - (Vector2)a, along) / along.sqrMagnitude) : 0;
                float d = Vector2.Distance(pointer, (Vector2)a + along * t);
                if (d >= best) continue;
                best = d;
                found = i;
            }

            return found;
        }

        void OnDestroy()
        {
            Clear();
            HillLabels.Clear(this);
        }

        // ------------------------------------------------------------------ the build

        void Build(HillLandscape land, Politics model)
        {
            Clear();
            builtLand = land;
            builtModel = model;
            content = new GameObject("Key moments");
            content.transform.SetParent(transform, false);
            var data = LandService.Model.Data;
            government = early = unknown = 0;
            foreach (Politics.Moment m in model.Moments)
            {
                // up to the year shown: its own moments too, which stand on the crest's hills
                if (float.IsNaN(m.Date) || m.Date >= land.Year + 1) continue;
                foreach (Politics.Touch t in m.Touches)
                {
                    // NaN-safe: a score that is not a number gets no plate
                    if (!(t.Score >= MinScore)) continue;
                    var industry = data.IndustryById(t.Industry);
                    if (industry == null || industry.Index < 0 || industry.Index >= land.Hills.Length) unknown++;
                    else if (land.Hills[industry.Index].Tier == 0) government++;
                    else if (m.Date < land.FirstYear) early++;
                    else candidates.Add(new Candidate { Moment = m, Touch = t, Industry = industry.Index, Recent = land.Year - m.Date <= RecentYears });
                }
            }

            candidates.Sort((a, b) =>
            {
                int order = b.Recent.CompareTo(a.Recent);
                if (order == 0) order = b.Touch.Score.CompareTo(a.Touch.Score);
                return order != 0 ? order : b.Moment.Date.CompareTo(a.Moment.Date);
            });
            float now = land.Year + .5f, tallest = 0;
            var stood = new List<(int industry, float z)>(Most);
            var moments = new HashSet<Politics.Moment>();
            foreach (Candidate c in candidates)
            {
                if (plates.Count >= Most) break;
                float z = MomentZ(land, c.Moment.Date);
                if (stood.Exists(s => s.industry == c.Industry && Mathf.Abs(s.z - z) < Apart)) continue;
                if (!Span(land, c.Industry, z, out float x0, out float x1)) continue;
                float age = now - c.Moment.Date;
                Color colour = HillPoliticsLayer.KindColor(c.Moment.Kind) *
                               Mathf.Lerp(1, PastLight, Mathf.SmoothStep(0, 1, age / FadeYears));
                bool sure = !(c.Touch.Confidence < Uncertain);
                if (!sure) colour *= .55f;
                colour.a = 1;
                Plate plate = Stand(land, c.Industry, x0, x1, z, c.Touch.Score * HeightPerPoint, colour, sure ? 1 : .2f);
                plate.Industry = c.Industry;
                plate.Name = Name(c.Moment, (plate.Left + plate.Right) * .5f);
                if (c.Recent && c.Touch.Score > tallest)
                {
                    tallest = c.Touch.Score;
                    first = plates.Count;
                }

                plates.Add(plate);
                stood.Add((c.Industry, z));
                moments.Add(c.Moment);
            }

            piece = new CutPiece(content.transform, "Key moments", null, Cut.Ground());
            cut.Into(piece.Mesh, 2000);
            Debug.Log($"[Why] Moments {land.Year.ToString(Ci)}: {Summary()}, of {moments.Count} moments");
            // the names are set again for the new plates
            named = false;
            near = -1;
        }

        /// <summary>
        /// Where a moment stands along time: at its date (<see cref="HillLandscape.Z"/>), except the moments from
        /// <see cref="CrestLead"/> years before the year shown to its end, which are drawn in, in their order, between where
        /// that span starts and <see cref="CrestClear"/> behind the crest.
        /// </summary>
        static float MomentZ(HillLandscape land, float date)
        {
            float z = HillLandscape.Z(date), edge = land.CrestZ - CrestClear, from = HillLandscape.Z(land.Year - CrestLead),
                to = HillLandscape.Z(land.Year + 1);
            if (z <= from || !(edge > from) || !(to > from)) return Mathf.Min(z, edge);
            return from + (edge - from) * Mathf.Clamp01((z - from) / (to - from));
        }

        /// <summary>
        /// Where an industry's ridge stands across the land at <paramref name="z"/>: from where its own relief first rises above
        /// the strata to where it last does (<see cref="HillLandscape.Bump"/>), from the same slices the surface is drawn from.
        /// Searched within the reach of the industry's slices around z's year and at the crest (its band's centre plus or minus
        /// its ridge's half width). False where it has no ridge.
        /// </summary>
        static bool Span(HillLandscape land, int industry, float z, out float x0, out float x1)
        {
            x0 = x1 = 0;
            // the year the surface reads at z (a moment drawn in toward the crest stands a little before its date)
            int year = Mathf.FloorToInt((float)HillLandscape.YearAt(z));
            float lo = float.MaxValue, hi = float.MinValue;
            // the crest's slice only where the surface holds it (its last few years): an old moment's search stays on the ridge's
            // reach of its own years, decades of the hillside's widening away from the crest's
            bool crest = z >= land.CrestZ - HillLandscape.CrestDepth;
            for (int k = 0; k < (crest ? 3 : 2); k++)
            {
                int y = k == 0 ? year : k == 1 ? year + 1 : land.Year;
                Vector2 band = land.IndustryBand(y, industry), ridge = land.IndustryRidge(y, industry);
                lo = Mathf.Min(lo, band.x - ridge.x);
                hi = Mathf.Max(hi, band.x + ridge.x);
            }

            // a unit clear of the reach on both sides: the scan starts and ends where no relief stands
            lo -= 1;
            hi += 1;
            if (!(hi > lo)) return false;
            float step = (hi - lo) / ScanSteps;
            int first = -1, last = -1;
            float top = 0;
            for (int s = 0; s <= ScanSteps; s++) top = Mathf.Max(top, land.Bump(industry, lo + s * step, z));
            if (!(top > Relief)) return false;
            float least = top * Shoulder;
            for (int s = 0; s <= ScanSteps; s++)
            {
                if (land.Bump(industry, lo + s * step, z) <= least) continue;
                if (first < 0) first = s;
                last = s;
            }

            if (first < 0) return false;
            x0 = Edge(land, industry, z, least, lo + first * step, lo + Mathf.Max(0, first - 1) * step);
            x1 = Edge(land, industry, z, least, lo + last * step, lo + Mathf.Min(ScanSteps, last + 1) * step);
            return x1 > x0;
        }

        /// <summary>The edge of a ridge between a point where it stands and one where it does not, found by halving.</summary>
        static float Edge(HillLandscape land, int industry, float z, float least, float inside, float outside)
        {
            for (int k = 0; k < EdgeSteps; k++)
            {
                float mid = (inside + outside) * .5f;
                if (land.Bump(industry, mid, z) > least) inside = mid;
                else outside = mid;
            }

            return inside;
        }

        /// <summary>
        /// One plate across a ridge at <paramref name="z"/>, from <paramref name="x0"/> to <paramref name="x1"/>: its foot in the
        /// ground, its top level at <paramref name="height"/> over the highest ground under it, with a face toward the crest, a
        /// lighter top and two sides, lit along its outline by <paramref name="rim"/>.
        /// </summary>
        Plate Stand(HillLandscape land, int industry, float x0, float x1, float z, float height, Color colour, float rim)
        {
            const int Steps = 6;
            float peak = float.MinValue;
            for (int k = 0; k <= Steps; k++) peak = Mathf.Max(peak, land.Ground(Mathf.Lerp(x0, x1, k / (float)Steps), z));
            float top = peak + height, front = z + .5f * Thick, back = z - .5f * Thick, fill = cut.Fill;
            Vector3 Foot(int k, float at)
            {
                float x = Mathf.Lerp(x0, x1, k / (float)Steps);
                return new Vector3(x, land.Ground(x, z) - .3f, at);
            }

            for (int k = 0; k < Steps; k++)
            {
                Vector3 a = Foot(k, front), b = Foot(k + 1, front), c = new Vector3(b.x, top, front), d = new Vector3(a.x, top, front);
                cut.Fill = .42f;
                cut.Tri(a, b, c, colour, new Vector3(k == Steps - 1 ? rim : 0, 0, 0));
                cut.Tri(a, c, d, colour, new Vector3(rim, k == 0 ? rim : 0, 0));
                cut.Fill = .75f;
                cut.Quad(d, c, new Vector3(c.x, top, back), new Vector3(d.x, top, back), colour, 0);
            }

            cut.Fill = .12f;
            foreach (int k in new[] { 0, Steps })
            {
                Vector3 a = Foot(k, front), b = Foot(k, back);
                cut.Quad(a, b, new Vector3(b.x, top, back), new Vector3(a.x, top, front), colour, rim);
            }

            cut.Fill = fill;
            return new Plate { Left = new Vector3(x0, top, front), Right = new Vector3(x1, top, front) };
        }

        /// <summary>A moment's name over a plate: its year in bold, then its title (the year the title begins with is not said
        /// twice), in its kind's ink on the dark plate.</summary>
        static HillLabel Name(Politics.Moment m, Vector3 top)
        {
            string year = Mathf.FloorToInt(m.Date).ToString(Ci), title = m.Title ?? "";
            if (title.StartsWith(year + " ", StringComparison.Ordinal)) title = title.Substring(year.Length + 1);
            return new HillLabel
            {
                Text = "<b>" + year + "</b> · " + title, At = top, Role = LabelRole.Name, Part = "moments.names",
                Color = Roles.Encoded(Color.Lerp(HillPoliticsLayer.KindColor(m.Kind), Roles.InkText, .45f)), Plate = Roles.Encoded(Roles.InkBacking),
                // a plate at the screen's side steps in, so that no name begins at the very edge
                PixelOffset = new Vector2(0, 16), Fallbacks = new[] { new Vector2(0, 38), new Vector2(0, 60), new Vector2(60, 16), new Vector2(-60, 16), new Vector2(120, 38), new Vector2(-120, 38) },
                Edge = 20, OnTop = true,
            };
        }

        /// <summary>What the last build drew, for the log and the smoke check.</summary>
        string Summary() =>
            $"{plates.Count} plates of {candidates.Count} touches of {MinScore.ToString("0", Ci)} or more on a ridge up to {builtLand?.Year.ToString(Ci) ?? "-"}; " +
            $"left out: {government} touches on the government's own industries (no ridge), {early} before the land's first year, {unknown} on industries the land does not have";

        /// <summary>Destroys what the last build made.</summary>
        void Clear()
        {
            if (piece != null) Destroy(piece.Mesh);
            piece = null;
            cut.Clear();
            candidates.Clear();
            plates.Clear();
            first = near = -1;
            if (content) Destroy(content);
            content = null;
            builtLand = null;
            builtModel = null;
        }

        // ------------------------------------------------------------------ smoke

        /// <summary>
        /// After every capture of the landscape view: logs what the plates drew and fails a view that draws none where the land
        /// has touches to stand on it, or one whose plates were not built for the land on screen (outside the replay, whose
        /// frames may come before every layer has caught up).
        /// </summary>
        IEnumerable<string> CheckView(ViewPreset view)
        {
            var problems = new List<string>();
            if (view == null || view.Id != View) return problems;
            HillLandscape land = HillLandscapeLayer.Current;
            // built for the year on screen: a land replaced at the same year (a snapshot's next version) is drawn again at the
            // next free rebuild frame (HillRebuilds), which a capture in between must not fail on
            bool fresh = land != null && content != null && builtLand != null && builtLand.Year == land.Year && builtModel == Politics.Get();
            Debug.Log($"[Why] moments {View} {(land != null ? land.Year.ToString(Ci) : "-")}: " + (fresh ? Summary() : "not built for the land on screen") +
                      $"; {labels.Count} names set, {Placed()} placed");
            if (Politics.Get() == null) problems.Add("no politics data (politics.json): no plates");
            else if (land == null) problems.Add("no land on screen: no plates");
            else if (!fresh)
            {
                if (!EconomyReplay.Active) problems.Add($"the plates were not built for the land on screen ({land.Year.ToString(Ci)})");
            }
            else if (candidates.Count > 0 && plates.Count == 0)
            {
                problems.Add($"the landscape at {land.Year.ToString(Ci)} draws no plates for its {candidates.Count} touches of {MinScore.ToString("0", Ci)} or more");
            }

            return problems;
        }

        /// <summary>How many of the names the label system placed in its last layout.</summary>
        int Placed()
        {
            LabelSystem system = GraphRoot.Instance != null ? GraphRoot.Instance.Labels : null;
            if (system == null || labels.Count == 0) return 0;
            shownLabels.Clear();
            system.Shown(shownLabels);
            int n = 0;
            foreach (var (spec, _, _) in shownLabels)
            {
                foreach (HillLabel l in labels)
                {
                    if (l.Spec != spec) continue;
                    n++;
                    break;
                }
            }

            return n;
        }

        /// <summary>
        /// <c>-smokeextra moments</c>: the landscape view at 1985 and at 2025 (economy-moments-1985, economy-moments-2025), each
        /// once its year's land is on screen and the view has flown to that year's crest and settled, captured with every check
        /// (this layer's logs its plates and names); then the year it found.
        /// </summary>
        IEnumerator Smoke()
        {
            GraphRoot root = GraphRoot.Instance;
            if (root == null) yield break;
            int before = EconomyState.Year;
            foreach (int year in SmokeYears)
            {
                EconomyState.SetYear(year);
                yield return WaitForLand(year);
                // the catalog's poses follow the land on screen at the land's view layer's next tick (LandViewLayer.FollowCatalog);
                // focused after it, the camera flies to this year's crest, not the last one's (Focus flies before OnFocus)
                yield return null;
                yield return null;
                root.Focus(View, 0f);
                yield return new WaitForSecondsRealtime(SettleSeconds);
                yield return SmokeChecks.Capture("economy-moments-" + year.ToString(Ci), root.CurrentPreset);
            }

            EconomyState.SetYear(before);
            yield return WaitForLand(before);
        }

        /// <summary>Waits until a year's land is on screen in every land layer (<see cref="LandService.ShownYear"/>); an error
        /// past <see cref="LandWaitSeconds"/>.</summary>
        static IEnumerator WaitForLand(int year)
        {
            for (float w = 0; w < LandWaitSeconds; w += Time.unscaledDeltaTime)
            {
                HillLandscape land = HillLandscapeLayer.Current;
                if (land != null && land.Year == year && LandService.ShownYear == year) yield break;
                yield return null;
            }

            Debug.LogError($"[Why] moments: the land of {year.ToString(Ci)} was not on screen {LandWaitSeconds.ToString("0", Ci)} s after it was asked for");
        }
    }
}
