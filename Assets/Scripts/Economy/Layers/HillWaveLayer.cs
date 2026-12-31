using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;

namespace Why.Economy.Layers
{
    /// <summary>
    /// The economy as a wave moving forward through time (<see cref="HillLandscape"/>): the expanded cross-section of the
    /// end of the causality graph. Behind the crest lies the wake: one rib per year (that year's cross-section), the
    /// industries' ridges running along time and the steps between the strata. At the crest (the shown year) the cut
    /// face shows the strata standing on one another (government bedrock, raw materials, manufacturing and
    /// infrastructure, services, tech) and the front breaks forward into the future.
    /// <para>Companies live on the wave as people live on the road (<see cref="CompanyLives"/>): each life is a road of cut
    /// plates that begins on its industry's ridge, rises and grows broader with its market value, and ends: a failure in a
    /// broken plate, a purchase bending into the buyer's road, survivors at the crest (the stored firms at their towers).
    /// Drawn are the most valuable of the year shown and every one that ended, with their buyers. A road's colour is how Jev
    /// judged the company sells: gold where it meets needs, rose toward manufactured want, ice toward sold fear. Values are
    /// approximate.</para>
    /// <para>Thin blue threads carry the population's lifelines from the road out to the cohorts they form at the crest:
    /// the cross-section of the people, expanded into the economy.</para>
    /// <para>An arrow lies along time at the crest's far end in the views of the whole wave, pointing into the future
    /// whichever way the camera looks; a crest that stands back in time (view "y1972") is outlined by today's for
    /// scale.</para>
    /// <para>Data lines blend at intensity 1 at most, so their hues stay true where they cross and nothing blooms; the
    /// line under the pointer is the one highlight (<see cref="GraphStyle.HighlightGlow"/>).</para>
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillWaveLayer : GraphLayer
    {
        public override int Order => 54;
        public override IEnumerable<string> RequiredTexts => new[] { CompanyLives.LivesPath, CompanyLives.JudgmentsPath };
        /// <summary>The company line under the pointer and the one clicked (-1: none); indices into CompanyLives.Lives.</summary>
        public static int HoverCompany { get; private set; } = -1;
        static HillWaveLayer active;
        /// <summary>Where a company's lifeline stands at the crest (or ends), land-local: index into CompanyLives.Lives.</summary>
        public static bool CompanyAtCrest(int life, out Vector3 at)
        {
            at = default;
            if (active == null || !active.paths.TryGetValue(life, out var path) || path.Count == 0) return false;
            at = path[path.Count - 1].Data; return true;
        }
        /// <summary>Where a company's lifeline passes a (fractional) year, land-local: its point at that year's z; past the
        /// line's end (a survivor arrives at its tower a little behind the crest) the end carried forward to the year's z,
        /// never past the crest. False before the line begins or when it is not drawn.</summary>
        public static bool CompanyAtYear(int life, double year, out Vector3 at)
        {
            at = default;
            if (active == null || active.land == null || !active.paths.TryGetValue(life, out var path) || path.Count == 0) return false;
            float z = HillLandscape.Z(year);
            if (z < path[0].Data.z) return false;
            for (int k = 1; k < path.Count; k++)
            {
                Vector3 a = path[k - 1].Data, b = path[k].Data;
                if (z > b.z) continue;
                at = b.z - a.z > 1e-5f ? Vector3.Lerp(a, b, (z - a.z) / (b.z - a.z)) : b;
                return true;
            }
            Vector3 end = path[path.Count - 1].Data;
            at = new Vector3(end.x, end.y, Mathf.Min(z, active.land.CrestZ - .4f));
            return true;
        }
        public static int SelectedCompany { get; private set; } = -1;
        /// <summary>The company names shown now, each its land-local middle (where Tick last placed it) and half size in world
        /// units: the replay's tags keep clear of them (<see cref="HillReplayLayer"/>).</summary>
        public static void ShownNames(List<(Vector3 at, Vector2 half)> into)
        {
            if (active == null) return;
            foreach (var n in active.companyNames)
                if (n.Text && n.Text.gameObject.activeInHierarchy && n.Half != Vector2.zero) into.Add((n.Text.transform.localPosition, n.Half * n.Text.transform.localScale.x));
        }
        enum Part { Ribs, Ridges, Face, Crest, Spray, Lives, Focus, Fan, Future, Saving, Arrow, Ghost, Plate, Count }
        /// <summary>Each part's emphasis key, by <see cref="Part"/>: its alpha in every view and state is the emphasis table's
        /// (EmphasisTable), and its meshes carry the key's highlight ids.</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("wave", "ribs", "ridges", "face", "crest", "spray", "lives", "focus", "fan", "future", "saving", "arrow", "ghost", "plate");
        /// <summary>The solid ground (<see cref="HillGround"/>): the table's value is how bright it stands in a view, 0 for a view without it.</summary>
        static readonly int Land = EconomyEmphasis.Keys("wave", "land")[0];
        CutPiece ground;
        /// <summary>The highlight id a part's meshes are built with.</summary>
        static float Id(Part part) => EconomyEmphasis.Id(Keys[(int)part]);
        static readonly Color Steel = new Color(.46f, .58f, .72f), Ice = new Color(.62f, .84f, 1), White = new Color(1, .96f, .9f),
            People = new Color(.36f, .62f, 1);
        /// <summary>Label groups beside the companies' (an index into CompanyLives.Lives): the wave's structure (named in its
        /// own views, everywhere when "always"), the road's fan where it meets the wave (not in 1972's view, where the road
        /// runs on past the crest), the rivers' saving and debt, an earlier crest beside today's, the families' fan, the arrow
        /// of time.</summary>
        /// <summary>Where the raised names and the hover card are drawn: after the companies' roads (3290), so that no road
        /// runs over a name.</summary>
        const int NameQueue = 3296, CardQueue = 3298;
        const int Structure = -1, Road = -2, Rivers = -3, Earlier = -4, Families = -5, TimeArrow = -6;
        /// <summary>How far a flow's pulse brightens a data line (1 = the shader's fourfold): a sheen that shows the
        /// direction and stays under the bloom, which starts above 1.</summary>
        const float Pulse = .2f;
        readonly List<(Renderer renderer, Part part)> renderers = new List<(Renderer, Part)>();
        readonly List<(TextMeshPro text, int company, bool always)> labels = new List<(TextMeshPro, int, bool)>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        readonly List<(int company, Vector3 at)> samples = new List<(int, Vector3)>();
        /// <summary>How many of the companies alive in the year shown have a road: the most valuable (the key says so).</summary>
        const int Survivors = 30;
        /// <summary>The companies' roads, and the one that is pointed at or chosen, lit over them.</summary>
        CutPiece roads, chosenRoad, savingRoad, debtRoad;
        readonly Strand strand = new Strand { Plate = 7, Gap = .9f, Speed = .12f, Light = .35f, Rim = .45f, Face = new Vector3(-.35f, 1, .2f) };
        /// <summary>The companies' view's key, with how many of how many are drawn; made anew with every wave.</summary>
        internal static HillPresets.ViewKey CompaniesKey { get; private set; }
        readonly Dictionary<int, List<LinePoint>> paths = new Dictionary<int, List<LinePoint>>();
        /// <summary>The lifelines that end at a stored firm's tower (the firms the strategy view tells).</summary>
        readonly HashSet<int> towered = new HashSet<int>();
        string livesJson, judgmentsJson;
        LandSnapshot snapshot; HillLandscape land; CompanyLives lives; GameObject content;
        /// <summary>Today's land (<see cref="Latest"/>), kept from when it was on screen or built once, for the outline of
        /// today's crest over an earlier one.</summary>
        HillLandscape today;
        /// <summary>The crest is drawn beside today's (<see cref="BesideToday"/>): today's outline, the tiers' shares then and
        /// now, and the names read over both crests. Set by a rebuild's first half for both halves.</summary>
        bool besideToday;
        /// <summary>The labels read over the wave's lines (the names beside today's crest, the crest's own, the tiers', the bedrock's
        /// and the companies' in the views of the wave and the encounters', the wake's, the fan's, the time arrow's): a copy of the
        /// font's material drawn after the hills (text keeps the font's queue, before every line and surface, elsewhere). The hover
        /// card has a copy of its own, drawn after these.</summary>
        Material raisedText;
        TextMeshPro focusLabel;
        /// <summary>The hover card's plate, drawn after the raised names and before the card's text, sized to the card's text
        /// whenever it changes (<see cref="DrawFocus"/>).</summary>
        Transform cardPlate;
        /// <summary>The hover card's box (its text and plate, measured again when its text changes), where it stands over its
        /// line's end before it steps clear of the crest's name, and whether it stood stepped up last frame (<see cref="LiftCard"/>).</summary>
        Placed card; Vector3 cardAt; bool cardLifted;
        /// <summary>The time arrow's name on its plate, and whether the hover card covered it when last placed: the name hides while
        /// the card is over it rather than read cut in half at the card plate's edge (<see cref="Tick"/>).</summary>
        Placed arrowName; bool cardOverArrow;
        /// <summary>The gap (the card's ems) a hover card stepped up clear of the crest's name leaves over the name's plate: half an
        /// em, 7 to 11 px, about the 8 px the label system keeps between its labels, so the name reads as a label of its own
        /// rather than as the card's last line.</summary>
        const float CardGap = .5f;
        /// <summary>The crest's name: raised on its plate in the views of the wave and the encounters' (<see cref="Plated"/>), at
        /// the font's queue elsewhere, under the view's own lines and cards (<see cref="Raise"/>); not shown in the regimes view,
        /// whose summits are named there, on the ladder, where the life's path ends through it, in the rivers view, where it stands
        /// in the trunks' stack of names, nor in the capture, attention and supply chains' views, whose wage lines, loop, golden
        /// halos and crowns run through it.</summary>
        TextMeshPro crestName;
        /// <summary>A label Tick moves clear of others on screen, or one they keep clear of: where it stands before it moves,
        /// its half size (local units, measured once it is shown), the margin around it that hides what is behind (its
        /// plate's), and where it was last moved (lines for the bedrock's, a place for a company's, <see cref="Shift"/>).</summary>
        sealed class Placed { public TextMeshPro Text; public Vector3 At; public Vector2 Half, Margin; public int Lift; }
        /// <summary>The companies' names in the order they were built (<see cref="StackNames"/>) and the labels drawn over them
        /// that they keep clear of (the crest's and the wake's on their plates), the bedrock's name and the raw materials' it steps
        /// clear of (<see cref="ClearBedrock"/>), and the boxes placed so far in a frame.</summary>
        readonly List<Placed> companyNames = new List<Placed>();
        Placed crestPlate, wakeName, bedrockName, rawName;
        /// <summary>The words of what is saved and owed, at the foot of the rivers (<see cref="Future"/>).</summary>
        Placed savingWord;
        /// <summary>Knows where the key's head is, over which they stand upright.</summary>
        UI.HudBlocks foot;
        /// <summary>The tiers' names on the crest's face, raw materials to tech: raised with the bedrock's over the crest line in
        /// the views of the wave, services' and tech's not in the companies view, where they stand among the crowns
        /// (<see cref="Raise"/>).</summary>
        readonly List<TextMeshPro> tierNames = new List<TextMeshPro>();
        /// <summary>The same names, then the bedrock's, each with its built place; and 1972's words under a name or over the
        /// outline, each with its size, the name it stands under (none for the outline's note) and the two heights of their
        /// letters (<see cref="SetWords"/>).</summary>
        readonly List<Placed> tierPlaces = new List<Placed>();
        readonly List<(Placed word, float size, Placed name, float tall, float nameTall)> compared =
            new List<(Placed, float, Placed, float, float)>();
        readonly List<Rect> placed = new List<Rect>();
        /// <summary>The decades' years along the wake's edge: shown whole or not at all (<see cref="Tick"/>).</summary>
        readonly List<Placed> decades = new List<Placed>();
        /// <summary>Places a company's name may take on each side of its line's end (<see cref="Shift"/>), and the room (px) a
        /// moved label needs to step back toward its place (a name, the hover card, a decade's year the frame's edge hid), so
        /// a camera moving slowly past (an orbit, the replay following the crest) does not set it flickering.</summary>
        const int NameLift = 7; const float Spare = 3;
        /// <summary>How far over its line's end a company's name stands (world units, about a line).</summary>
        const float NameRise = 1.6f;
        /// <summary>A plate's margin around its label's text (local units): the label system's, .35 em sideways and .12 em
        /// above and below, TextMeshPro setting 2.4 local units per em at its font size 24.</summary>
        static readonly Vector2 PlateMargin = new Vector2(.35f, .12f) * 2.4f;
        /// <summary>How much of what is behind a plate it hides: the label system's .75 over the wave's lines; .92, as the time
        /// axis's beacon's, where a bloomed mark runs behind the text (the road's beam, the highlighted line under the hover
        /// card), whose quarter would still show bright.</summary>
        const float PlateAlpha = .75f, BrightPlateAlpha = .92f;
        /// <summary>The smallest em (px at 1080 lines) at which the road's fan is named: the wake's name reads at about 10 px
        /// from the overview, and the views that name the fan see it at 7 to 9 px, where the 'Now' beacon and the road's time
        /// post stand on it. The attention cloud's names outside its view keep to it too (HillSocialLayer.NameMinPx), and so do
        /// the largest moves' names on the hills without a selection (HillMobilityLayer.NameMinPx).</summary>
        internal const float RoadMinPx = 11;
        /// <summary>The view the names were last placed for and where the eye stood (Tick); no view after a rebuild.</summary>
        string stackedView; Vector3 stackedEye;
        /// <summary>How far a headset's eye may move before the names are placed again, as a share of the pose's distance
        /// (about a centimetre at arm's length, CameraRig.XrViewDistance): the head moves every frame, and they would hop as
        /// it sways. Turning it moves them all alike.</summary>
        const float XrSway = .01f;
        int focused = -2, programRevision = -1; Vector2 pressed; LandFrame frame;
        /// <summary>1 while a rebuild has drawn its first half and waits for a frame for its second (see <see cref="Begin"/>).</summary>
        int stage;
        /// <summary>The wave drawn for the previous land, on screen until the rebuild's second half swaps the new one in.</summary>
        GameObject retired;
        readonly List<UnityEngine.Object> retiredOwned = new List<UnityEngine.Object>();

        public override void Prepare(GraphContext ctx) { livesJson = ctx.Text(CompanyLives.LivesPath); judgmentsJson = ctx.Text(CompanyLives.JudgmentsPath); }
        public override void Upload(GraphContext ctx)
        {
            active = this; frame = EconomyStage.Land(); frame.Place(transform);
            // a selected household steps the companies' lives back (EmphasisTable.WaveSelection)
            EconomyEmphasis.Multiplier("wave.lives", "a household selected", () => EmphasisTable.WaveSelection(EconomyEmphasis.View, EconomyState.SelectedPlayer >= 0));
            // the families' view holds the families alone; the tour's first stop, which shows the road opening into the
            // economy in the same view, keeps the land, the crest and the fan
            // (a chosen household's family ties run between places on the hills, which are not there)
            foreach (string key in new[] { "wave.land", "wave.crest", "wave.fan", "hills.family" })
                EconomyEmphasis.Multiplier(key, "the families alone", () => EconomyEmphasis.View == "section" && !(GraphRoot.Instance && GraphRoot.Instance.TourActive) ? 0 : 1);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (HillLandscapeLayer.Current == null || LandService.Current == null) return;
            int revision = PlayerMindProgram.Active?.Revision ?? -1;
            // 1972's view draws today's crest beside the one it shows: entered or left on the same year, the wave is rebuilt
            if (snapshot != LandService.Current || land != HillLandscapeLayer.Current || revision != programRevision || BesideToday(HillLandscapeLayer.Current) != besideToday)
            {
                if (!HillRebuilds.Take()) return;
                programRevision = revision; Begin();
            }
            // the second half of a rebuild takes the next free frame (the same one for a land published blocking)
            if (stage == 1)
            {
                if (!HillRebuilds.Take()) return;
                Finish();
            }
            if (content == null) return;
            string view = LandView.PresetId;
            // history and politics are drawn alone (HillHistoryLayer, HillPoliticsLayer): the wave's names and decades would
            // float under their streams and bodies; so is the sweep through time, which is the Wave view unless -classicwave
            bool hidden = view == "mind" || view == HillHistoryLayer.View || view == HillPoliticsLayer.View || view == HillSweepLayer.View && HillSweepLayer.On;
            content.SetActive(!hidden); if (hidden) { HoverCompany = -1; return; }
            foreach (var e in renderers) EconomyEmphasis.Apply(e.renderer, Keys[(int)e.part]);
            ground?.Follow(Land);
            savingRoad?.Follow(Keys[(int)Part.Saving]); debtRoad?.Follow(Keys[(int)Part.Future]);
            FollowRoads();
            var keys = UnityEngine.InputSystem.Keyboard.current;
            if (keys != null && keys.escapeKey.wasPressedThisFrame && !Why.UI.HudKit.TypingInField()) SelectedCompany = -1;
            Pick(rig.Cam);
            int f = HoverCompany >= 0 ? HoverCompany : SelectedCompany;
            // a chosen company is drawn where the companies are: in their view, over the whole wave, and in the spending view
            // where it has a tower. Elsewhere its road and card would lie over that view's own roads
            if (view != "companies" && view != "overview" && !(view == "strategy" && f >= 0 && towered.Contains(f))) f = -1;
            if (f != focused) { focused = f; DrawFocus(); }
            bool companies = view == "companies" || view == "overview";
            // the structure is named in the views of the whole wave and in 1972's, where the crest stands back in time
            bool structure = companies || view == "landscape" || view == "foundation" || view == "y1972";
            // the tour's card, in the screen's pixels: a layer's name under it would show through it
            Rect narration = default;
            var tour = rig.XrOrigin == null ? Director.DirectorMode.Current : null;
            if (tour != null && tour.TryGetCardRect(out narration))
                narration = new Rect(narration.position * UiFactory.CanvasScale, narration.size * UiFactory.CanvasScale);
            foreach (var e in labels)
            {
                // the money chart stands in front of the wave: none of the wave's labels may read as the chart's; the road's fan
                // is named only where its name is large enough to read (RoadMinPx); the sums at the rivers' foot lie under the
                // tour's upright card and would show through it; the time arrow's name stays hidden while the
                // hover card covers it (the card, placed after the labels, hides it on the frame it comes over it)
                bool show = view != "money" && (e.company == Families ? view == "section" && EconomyEmphasis.Get(Keys[(int)Part.Fan]) > .07f : view != "section" && (e.company == Rivers ? view == "rivers" && !(ScreenLayout.IsPortrait && GraphRoot.Instance.TourActive)
                    : e.company == Earlier ? view == "y1972" : e.company == Road ? (companies || view == "foundation") && EmPx(rig, e.text.transform) >= RoadMinPx
                    : e.company == TimeArrow ? EconomyEmphasis.Get(Keys[(int)Part.Arrow]) > 0 && !cardOverArrow && !(view == "y1972" && land.Year >= Latest)
                    : e.company < 0 ? e.always || structure : e.company == f || e.always && (view == "companies" || view == "overview")));
                // the companies' view names its companies and the layers they stand on, 1972's its layers and today's outline:
                // the wave's other names stay with the wave
                if (show && view == "companies" && (e.text == crestName || e.text == wakeName.Text || e.text == bedrockName.Text)) show = false;
                if (show && view == "y1972" && (e.text == crestName || e.text == wakeName.Text)) show = false;
                // the bedrock's view is about the government: its crest and wake are not named there (one name lay on the other),
                // and upright neither are the levels above the block, whose names lay on the blocks' sums
                if (view == "foundation" && (e.text == crestName || wakeName != null && e.text == wakeName.Text ||
                    ScreenLayout.IsPortrait && tierNames.Contains(e.text))) show = false;
                // the regimes view names its own summits there (HillRegimeLayer): the crest's name would stand among their
                // rings and names; on the ladder the life's path and the hills' outlines run through it, and the walker's
                // caption carries the years; in the rivers view it stands between two trunks' names on their plates
                // (HillActivityLayer), as one more line of their stack; in the capture and attention views the wage lines, the
                // attention loop and the owners' golden halos cross its letters, and a plate would blank them. The year chip
                // carries the year there outside the tour, which hides it; in capture the caption of the dollar's split names it
                // too, and the tour shows both views at the default year (LandViewLayer.EnterTour), the year the attention stop's
                // captions give for their data. In the spending view it stood in tiny letters among the firm's roads. In the
                // supply chains' view the crest's line and a crown ran through it, with no
                // plate there (the view is not one of the wave's), and the chip carries the year. Close to one person in an early
                // year the name stood as giant letters in the picture of the head; in the mobility view no land is drawn under it.
                if (e.text == crestName && (view == HillRegimeLayer.View || view == "ladder" || view == "rivers" || view == "capture" || view == "social" || view == "roots" || view == "you" ||
                    view == "atom" || view == "dilemma" || view == "mobility" || view == "strategy")) show = false;
                // the layers view names its layers and industries and nothing besides, the views of the groups their own: the year
                // chip carries the year there
                if ((view == "landscape" && (e.text == crestName || wakeName != null && e.text == wakeName.Text)) ||
                    (view == "people" || view == "society" || view == "betrayal") && e.text == crestName) show = false;
                if (show && narration.width > 0)
                    foreach (var tier in tierPlaces) if (tier.Text == e.text && narration.Overlaps(OnScreen(rig, tier))) show = false;
                e.text.gameObject.SetActive(show);
                if (show) e.text.transform.rotation = rig.Cam.transform.rotation;
            }
            // a decade's year shows whole or not at all: cut by the frame's edge it reads as another number ("19" and "1" at the
            // capture view's right edge), and so does one cut by a plate of the label system's, drawn over the wave ("19" beside
            // Generation Z's plate in the tour's last pose, "20" beside the Now beacon's). As the names below, a flight leaves
            // each year as it stands until it lands (a new wave or view decides at once) and a hidden year needs Spare px of
            // room to show again, so none blinks at an edge as the camera moves past; in a headset, whose eye moves every frame,
            // every year shows. None in the regimes view: it shows one year's economy on another state's foundation and fades the
            // ribs the years name, and they stood small beside its oil hill, crossed by the wave's ridges. None close to one person:
            // as tall as the head there, they stood among the names of what moves it. None in the dilemma, nor in the mobility
            // view, whose streams stand alone without the land the years would name.
            bool years = view != "money" && view != "section" && view != "atom" && view != "dilemma" && view != "mobility" && view != HillRegimeLayer.View, decide = view != stackedView || !rig.Flying;
            Rect screen = rig.Cam.pixelRect;
            placed.Clear();
            // the newest first: where two would lie on each other, the older gives way
            for (int k = decades.Count - 1; k >= 0; k--)
            {
                var d = decades[k];
                // the companies' view counts in twenties; the attention view has no years (its subject stands over the land),
                // nor have the views of one life, whose own words name the years, the contest and the bedrock, seen from so low
                // that the raw materials hide half of them, nor the layers and 1972's upright, where they ran across the names;
                // among the people the valley floor's stones stand before the year next to the crest
                bool wanted = years && view != "social" && view != "ladder" && view != "you" && view != "foundation" && view != HillAdvantageLayer.View &&
                    !((view == "people" || view == "society" || view == "betrayal") && land.Year - d.Lift < 8) &&
                    !(ScreenLayout.IsPortrait && (view == "landscape" || view == "y1972")) && (view != "companies" || d.Lift % 20 == 0);
                if (decide)
                {
                    bool show = wanted && (rig.XrOrigin != null || Whole(rig, d, screen, ctx.Labels) && !Meets(OnScreen(rig, d), placed));
                    d.Text.gameObject.SetActive(show);
                }
                if (!d.Text.gameObject.activeSelf) continue;
                d.Text.transform.rotation = rig.Cam.transform.rotation;
                placed.Add(OnScreen(rig, d));
            }
            // a new wave or view sets the names over or under the lines before they are placed
            if (view != stackedView) Raise(view);
            WordBedrock(view);
            // letters that can be read from wherever the view stands
            if (!rig.Flying || view != stackedView)
            {
                foreach (var n in tierNames) Legible(rig, n, .5f, 16);
                if (bedrockName != null) Legible(rig, bedrockName.Text, .5f, 16);
                // 1972's words stay readable from the farther eye of an upright screen
                foreach (var c in compared) Legible(rig, c.word.Text, c.size, 14);
                if (arrowName != null && view == "y1972") Legible(rig, arrowName.Text, .5f, 14);
                foreach (var d in decades)
                {
                    Legible(rig, d.Text, .3f, 15);
                    // letters grown for a far eye stand on the ground, not with their feet in it
                    Transform t = d.Text.transform;
                    t.localPosition = new Vector3(d.At.x, Mathf.Max(d.At.y, 1.1f * t.localScale.y), d.At.z);
                }
                // upright the sums at the rivers' foot stand in letters of 24 pixels of a screen 1080 wide, inside its side and
                // over the key, to which the small waves of early years come down; wide as they were made
                bool upright = ScreenLayout.IsPortrait;
                if (savingWord != null && view == "rivers")
                {
                    savingWord.Text.transform.localPosition = savingWord.At;
                    Legible(rig, savingWord.Text, .4f, upright ? 24f * rig.Cam.pixelWidth / Mathf.Max(1, rig.Cam.pixelHeight) : 0);
                }
                if (savingWord != null && view == "rivers" && upright)
                {
                    Inside(rig, savingWord, Side(rig));
                    foot ??= new UI.HudBlocks(GraphRoot.Instance);
                    float under = foot.KeyHead + Side(rig) - OnScreen(rig, savingWord).yMin;
                    if (under > 0) Move(rig, savingWord, rig.Cam.transform.up * under);
                }
            }
            // a flight between poses (the tour's, a view's) leaves the names where they stand until it lands, so none hops on
            // the way as overlaps open and close; in a headset they move once the eye has (XrSway). A new wave or view places
            // them at once.
            Vector3 eye = rig.Cam.transform.position; float sway = XrSway * rig.Pose.Distance;
            if (view != stackedView || !rig.Flying && (rig.XrOrigin == null || (eye - stackedEye).sqrMagnitude > sway * sway))
            {
                SetWords(rig, view); StackNames(rig, Plated(view)); ClearBedrock(rig);
                stackedView = view; stackedEye = eye;
            }
            if (focusLabel)
            {
                // a company with no line in this wave (one clicked in another year's) has no card (DrawFocus); the spending view
                // has none: its panel and the name over the tower tell the focused firm, and a card over the tower's halo would
                // cover the firm's arrows and streams, which leave from there (HillStrategyLayer)
                bool shown = f >= 0 && view != "money" && view != "strategy" && focusLabel.text.Length > 0;
                focusLabel.gameObject.SetActive(shown);
                if (shown)
                {
                    focusLabel.transform.localPosition = cardAt; focusLabel.transform.rotation = rig.Cam.transform.rotation;
                    FitCard(rig); OffRoad(rig); LiftCard(rig);
                }
                // the time arrow's name under the card's plate would read cut in half at its edge: it hides on the frame the card
                // comes over it, a new wave's first too (a new wave decides afresh, and the labels above have just shown it),
                // stays hidden while the card covers it and shows again the frame after it has Spare px of room; only in the
                // views that name the arrow
                cardOverArrow = shown && arrowName != null && EconomyEmphasis.Get(Keys[(int)Part.Arrow]) > 0
                    && Grown(OnScreen(rig, card), cardOverArrow ? Spare : 0).Overlaps(OnScreen(rig, arrowName));
                if (cardOverArrow) arrowName.Text.gameObject.SetActive(false);
            }
        }

        /// <summary>Whether a decade's year stands whole inside the frame and clear of the label system's plates and the HUD's
        /// blocks (<see cref="LabelSystem.UnderPlate"/>, where the last frame placed them): a shown year until the frame's edge,
        /// a plate or a block cuts it, a hidden one once it has Spare px of room (<see cref="Tick"/>); none behind the camera.</summary>
        static bool Whole(CameraRig rig, Placed d, Rect screen, LabelSystem plates)
        {
            bool shown = d.Text.gameObject.activeSelf;
            Rect box = OnScreen(rig, d), room = Grown(screen, shown ? 0 : -Spare);
            if (ScreenLayout.IsPortrait) { room.xMin += Side(rig); room.xMax -= Side(rig); }
            return box.width > 0 && box.xMin >= room.xMin && box.xMax <= room.xMax && box.yMin >= room.yMin && box.yMax <= room.yMax
                && (plates == null || !plates.UnderPlate(Grown(box, shown ? 0 : Spare)) && !plates.UnderHud(Grown(box, shown ? 0 : Spare)));
        }

        /// <summary>Stands the card over the middle of its company's road, its foot clear of the plates, or under it where
        /// there is no room over it.</summary>
        void OffRoad(CameraRig rig)
        {
            Transform t = focusLabel.transform; float per = rig.PixelsPerUnit(t.position);
            if (per <= 0) return;
            Rect box = OnScreen(rig, card);
            float gap = 24 * rig.Cam.pixelHeight / 1080f, up = box.height * .5f + gap;
            if (rig.Cam.WorldToScreenPoint(t.position).y + up + box.height * .5f > rig.Cam.pixelHeight * .8f) up = -up;
            t.position += rig.Cam.transform.up * (up / per);
        }

        /// <summary>Steps the hover card, where it stands over the crest's name and would cover it, up clear of the name's plate,
        /// leaving a gap (<see cref="CardGap"/>): every survivor's line ends at the crest, around its name. A card under the name
        /// stays over its line's end. A card stepped up stays up until its centre falls Spare px under the name's or it has Spare
        /// px of room, so an orbit or a zoom that brings the two level does not set it hopping a card's height and back.</summary>
        void LiftCard(CameraRig rig)
        {
            Transform t = focusLabel.transform; float ppu = rig.PixelsPerUnit(t.position);
            bool lift = false;
            if (crestPlate != null && crestName.gameObject.activeSelf && ppu > 0)
            {
                Rect box = OnScreen(rig, card), crest = OnScreen(rig, crestPlate);
                // the name's box and the gap over it (TextMeshPro sets 2.4 units per em at its font size 24)
                float mid = crest.center.y; crest.yMax += CardGap * 2.4f * t.lossyScale.x * ppu;
                lift = Grown(box, cardLifted ? Spare : 0).Overlaps(crest) && box.center.y > mid + (cardLifted ? -Spare : Spare);
                if (lift) t.position += rig.Cam.transform.up * (Mathf.Max(0, crest.yMax - box.yMin) / ppu);
            }
            cardLifted = lift;
            if (ScreenLayout.IsPortrait) Inside(rig, card, Side(rig));
            // the same place on screen, nearer the eye than the companies' names (StackNames): they would show through the card
            t.position = Vector3.Lerp(rig.Cam.transform.position, t.position, .45f);
            t.localScale *= .45f;
        }

        /// <summary>
        /// Sets the crest's name, the tiers' and the bedrock's, and the companies' over or under the lines for a view (once a view,
        /// and for a new wave): raised in the views of the wave and the encounters' (<see cref="Plated"/>), the crest's on its
        /// plate, so a name the stack moves into the crest's lines and crowns (or the encounters' ties) reads over them
        /// (<see cref="StackNames"/> lowers one it finds no free place for), and the tiers' and the bedrock's letters over the
        /// crest line that runs through them ("RAW MATER|ALS") and the bedrock's own rules and arcs, all but services' and tech's
        /// in the companies view: its pose, along the crest's face, sets those two among their firms' gold crowns, where raised,
        /// pale gold on gold, they would print over the crowns' rings. Elsewhere at the font's queue, under the view's own lines
        /// and cards. Beside today's crest the tiers' and the bedrock's names are made raised.
        /// </summary>
        void Raise(string view)
        {
            if (!raisedText) return;
            bool plated = Plated(view);
            if (crestName) Use(crestName, plated);
            // the names on the cut face: the ground is solid, so they are always drawn over it
            foreach (TextMeshPro name in tierNames) Use(name, true);
            if (bedrockName != null) Use(bedrockName.Text, true);
            foreach (var n in companyNames) Use(n.Text, plated);
        }

        /// <summary>Gives a label the raised material or its font's own.</summary>
        void Use(TextMeshPro t, bool raised)
        {
            Material m = raised ? raisedText : t.font.material;
            if (t.fontSharedMaterial != m) t.fontSharedMaterial = m;
        }

        /// <summary>Keeps a label of the wave at its size in the world, or larger where its letters would be smaller than
        /// <paramref name="px"/> (at 1080 lines).</summary>
        static void Legible(CameraRig rig, TextMeshPro t, float size, float px)
        {
            float em = 2.4f * size * LabelScale * rig.PixelsPerUnit(t.transform.position) * 1080f / Mathf.Max(1, rig.Cam.pixelHeight);
            if (em > 1e-3f) t.transform.localScale = Vector3.one * (size * LabelScale * Mathf.Max(1, px / em));
        }

        /// <summary>A label's em on screen (px at 1080 lines): TextMeshPro sets 2.4 world units per em for its font size 24 at
        /// scale 1. The attention cloud's names (HillSocialLayer) and the largest moves' names on the hills (HillMobilityLayer)
        /// are measured by it too.</summary>
        internal static float EmPx(CameraRig rig, Transform t) => 2.4f * t.lossyScale.x * rig.PixelsPerUnit(t.position) * 1080f / Mathf.Max(1, rig.Cam.pixelHeight);

        /// <summary>The hover card's size on screen (px per em at 1080 lines): a card sized in the world is a few pixels tall
        /// from the overview and, from the close views, has letters 40 px tall across the legend.</summary>
        const float CardMinPx = 14, CardMaxPx = 22, CardSize = .3f;

        void FitCard(CameraRig rig)
        {
            // TextMeshPro sets 2.4 world units per em for its font size 24 at scale 1
            float ppu = rig.PixelsPerUnit(focusLabel.transform.position), em = 2.4f * CardSize * LabelScale * ppu * 1080f / Mathf.Max(1, rig.Cam.pixelHeight);
            float k = em > 1e-3f ? Mathf.Clamp(em, CardMinPx, CardMaxPx) / em : 1;
            focusLabel.transform.localScale = Vector3.one * CardSize * LabelScale * k;
        }

        /// <summary>The views that look at the wave itself, 1972's beside today's crest, the households' on their hills, the
        /// bedrock's, whose arcs run up across the wake, and the encounters' (society, betrayal), whose ties run dense through
        /// the crest's name: there the names the lines and crowns cross stand on their plates, the crest's own raised over
        /// them.</summary>
        static bool Plated(string view) => view == "overview" || view == "landscape" || view == "companies" || view == "y1972" || view == "people" || view == "foundation"
            || view == "society" || view == "betrayal";

        // ------------------------------------------------------------------ build

        /// <summary>
        /// A rebuild's first half: the wake and the crest's face, into new content kept hidden while the wave drawn for the
        /// previous land stays on screen; <see cref="Finish"/> adds the lifelines in the next free frame and swaps them. Half
        /// a rebuild a frame keeps a new year's swap from freezing the screen (HillRebuilds).
        /// </summary>
        void Begin()
        {
            if (stage == 1) Clear();   // the land changed again before the second half
            else Retire();
            snapshot = LandService.Current; land = HillLandscapeLayer.Current; besideToday = BesideToday(land);
            CompanyLives.Provide(LandService.Model.Data, livesJson, judgmentsJson); lives = CompanyLives.Get();
            content = new GameObject("Economy wave"); content.transform.SetParent(transform, false); content.SetActive(false);
            Solid(); Wake(); Face(); Arrow();
            stage = 1;
        }

        /// <summary>A rebuild's second half: the company lifelines, the fan, the future and an earlier crest beside today's,
        /// then the swap.</summary>
        void Finish()
        {
            Lives(); Fan(); Future(); ThenAndNow();
            focused = -2;
            // the hover card reads over everything on the wave, the raised names on their plates too: its own plate and text are
            // drawn after theirs, the plate wherever the card shows (Part.Focus) and dark enough for the highlighted line, which
            // runs under the card's middle from its end
            focusLabel = Label("", Vector3.zero, CardSize, White, true);
            if (raisedText) { var text = new Material(raisedText) { renderQueue = CardQueue }; owned.Add(text); focusLabel.fontSharedMaterial = text; }
            cardPlate = Plate(focusLabel, 1, CardQueue - 1, Part.Focus); card = new Placed { Text = focusLabel, Margin = PlateMargin };
            DropRetired();
            content.SetActive(true);
            stage = 0;
            int born = 0, ended = 0;
            if (lives != null) foreach (var l in lives.Lives) { if (l.Founded >= land.FirstYear && l.Founded <= land.Year) born++; if (!l.Alive && l.Ended <= land.Year && l.Ended >= land.FirstYear) ended++; }
            Debug.Log("[Why] Wave " + land.FirstYear + "-" + land.Year + ": " + (land.Year - land.FirstYear + 1) + " ribs over " +
                (land.CrestZ - land.TailZ).ToString("F0", LandFacts.Ci) + " units; crest width " + land.CrestWidth.ToString("F0", LandFacts.Ci) +
                " (" + land.SliceWidth(land.FirstYear).ToString("F0", LandFacts.Ci) + " in " + land.FirstYear + "); companies " + (lives?.Lives.Length ?? 0) +
                " (" + born + " born, " + ended + " ended in the window; " + (lives?.Reassigned ?? 0) + " on Jev's hill; judgments " + (lives?.Model ?? "absent") + ").");
        }

        /// <summary>The ground everything stands on, one cut body: the wake and the cut at the year shown.</summary>
        void Solid()
        {
            var cut = new Cut { Fill = .1f, Quiet = .05f };
            HillGround.Wake(land, cut);
            HillGround.Face(land, cut);
            ground = new CutPiece(content.transform, "Ground", null, Cut.Ground());
            cut.Into(ground.Mesh, 2000);
            owned.Add(ground.Mesh);
        }

        /// <summary>The wake: a rib per year (decades brighter and named), the industries' ridges along time and the
        /// steps between the strata.</summary>
        void Wake()
        {
            var ribs = new LineMeshBuilder(); var ridges = new LineMeshBuilder(); var data = LandService.Model.Data;
            var pts = new List<Vector3>();
            for (int y = land.FirstYear; y <= land.Year; y++)
            {
                float z = HillLandscape.Z(y), end = HillLandscape.FootX + land.SliceWidth(y) + 18;
                pts.Clear();
                for (float x = HillLandscape.FootX - 8; x <= end; x += 1.25f) pts.Add(new Vector3(x, land.Ground(x, z) + .03f, z));
                bool decade = y % 10 == 0, lustrum = y % 5 == 0;
                ribs.AddPolyline(pts, WithAlpha(Steel, decade ? .55f : lustrum ? .26f : .10f), decade ? 1.3f : .8f, 0, Id(Part.Ribs), 1);
                // a decade's year keeps its own year where a name keeps how far it was moved
                if (decade)
                {
                    Vector3 at = new Vector3(HillLandscape.FootX - 9, 1.2f, z);
                    decades.Add(new Placed { Text = Label(y.ToString(LandFacts.Ci), at, .3f, Ice), At = at, Lift = y });
                }
            }
            var line = new List<LinePoint>();
            for (int i = 0; i < land.Hills.Length; i++)
            {
                if (land.Hills[i].Tier == 0) continue;
                Color c = Ridge(data.Industries[i].Level, land.Hills[i].Tier);
                line.Clear();
                for (float y = land.FirstYear; y <= land.Year + .001f; y += .5f)
                {
                    float z = HillLandscape.Z(y), x = land.RidgeAt(y, i).x;
                    line.Add(new LinePoint(new Vector3(x, land.RidgeTopAt(y, i) + .05f, z), c, 1.2f, 0, 1));
                }
                ridges.AddPolyline(line, Id(Part.Ridges));
            }
            // The steps between the strata: where each tier's layer begins, and the hillside's summit edge.
            for (int k = 2; k <= 5; k++)
            {
                line.Clear();
                for (int y = land.FirstYear; y <= land.Year; y++)
                {
                    Vector2 band = land.TierBand(y, Math.Min(k, 4)); float x = k <= 4 ? band.x : band.y, z = HillLandscape.Z(y);
                    line.Add(new LinePoint(new Vector3(x, land.Strata(x, z) + .05f, z), WithAlpha(Steel, .6f), 1, 0, 1));
                }
                ridges.AddPolyline(line, Id(Part.Ridges));
            }
            Lines(ribs, Part.Ribs, false, false);
            Lines(ridges, Part.Ridges, false, false);
        }

        /// <summary>The crest: the cut face of the strata (each tier's layer over the ones beneath it, the bedrock under
        /// all), the bright crest line and the front breaking forward into the future.</summary>
        void Face()
        {
            var fill = new SurfaceMeshBuilder(); var lines = new LineMeshBuilder(); var crest = new LineMeshBuilder(); var spray = new LineMeshBuilder();
            int year = land.Year; float z = land.CrestZ + .05f, x0 = HillLandscape.FootX - 8, x1 = HillLandscape.FootX + land.CrestWidth + 18;
            Color[] tier = { EconomyStyle.Government, EconomyStyle.Matter, EconomyStyle.CapitalDim, Color.Lerp(EconomyStyle.CapitalDim, EconomyStyle.Capital, .5f), EconomyStyle.Capital };
            float[] alpha = { .07f, .07f, .06f, .07f, .09f };
            var low = new List<Vector3>(); var high = new List<Vector3>();
            for (float x = x0; x <= x1; x += 1) { low.Add(new Vector3(x, HillLandscape.Bedrock, z)); high.Add(new Vector3(x, 0, z)); }
            fill.AddBand(low, high, new[] { (Color32)WithAlpha(tier[0], alpha[0]) }, Id(Part.Face), 1);
            lines.AddPolyline(low, WithAlpha(Steel, .5f), 1, 0, Id(Part.Face), 1);
            for (int k = 1; k <= 4; k++)
            {
                low.Clear(); high.Clear(); var top = new List<Vector3>();
                for (float x = x0; x <= x1; x += 1)
                {
                    float a = land.LayerAt(year, k - 1, x), b = land.LayerAt(year, k, x);
                    low.Add(new Vector3(x, a, z)); high.Add(new Vector3(x, b, z)); top.Add(new Vector3(x, b + .02f, z));
                }
                fill.AddBand(low, high, new[] { (Color32)WithAlpha(tier[k], alpha[k]) }, Id(Part.Face), 1.2f);
                lines.AddPolyline(top, WithAlpha(Steel, .55f), 1, 0, Id(Part.Face), 1);
                Vector2 band = land.TierBand(year, k); float mid = (band.x + band.y) * .5f;
                string[] names = { "", "RAW MATERIALS", "MANUFACTURING · INFRASTRUCTURE", "SERVICES", "TECH" };
                if (k == 4)
                {
                    // Tech sits at the top of the stack above Services, split into Social Media beneath Intelligence
                    var midLine = new List<Vector3>();
                    for (float x = x0; x <= x1; x += 1)
                    {
                        float a = land.LayerAt(year, 3, x), b = land.LayerAt(year, 4, x);
                        midLine.Add(new Vector3(x, Mathf.Lerp(a, b, 0.5f), z + .02f));
                    }
                    lines.AddPolyline(midLine, WithAlpha(Steel, .45f), 0.9f, 0, Id(Part.Face), 1);
                    float yLow = land.LayerAt(year, 3, mid), yHigh = land.LayerAt(year, 4, mid);
                    Vector3 atSocial = new Vector3(mid, Mathf.Lerp(yLow, yHigh, 0.25f), z + .3f);
                    Vector3 atIntel = new Vector3(mid, Mathf.Lerp(yLow, yHigh, 0.78f), z + .3f);
                    var socialName = Label("TECH · SOCIAL MEDIA", atSocial, .46f, Color.Lerp(tier[k], White, .45f), plate: true);
                    var intelName = Label("TECH · INTELLIGENCE", atIntel, .5f, Color.Lerp(tier[k], White, .65f), plate: true);
                    labels.Add((socialName, Structure, false)); tierNames.Add(socialName); tierPlaces.Add(new Placed { Text = socialName, At = atSocial, Margin = PlateMargin });
                    labels.Add((intelName, Structure, false)); tierNames.Add(intelName); tierPlaces.Add(new Placed { Text = intelName, At = atIntel, Margin = PlateMargin });
                    Then(k, atIntel, Color.Lerp(tier[k], White, .5f));
                }
                else
                {
                    Vector3 at = new Vector3(mid, (land.LayerAt(year, k - 1, mid) + land.LayerAt(year, k, mid)) * .5f, z + .3f);
                    // on its plate, so the crest line that crosses it does not strike it through
                    var tierName = Label(names[k], at, .5f, Color.Lerp(tier[k], White, .5f), plate: true);
                    labels.Add((tierName, Structure, false)); tierNames.Add(tierName); tierPlaces.Add(new Placed { Text = tierName, At = at, Margin = PlateMargin });
                    if (k == 1) rawName = new Placed { Text = tierName, At = at };
                    Then(k, at, Color.Lerp(tier[k], White, .5f));
                }
            }
            // beside today's crest the shares stand under the names: the bedrock's name steps down and up the hillside, clear
            // of the raw materials' share above it and, in 1972's pose, of the wake's "1970" at the right end of its row;
            // elsewhere Tick steps it clear of the raw materials' name where a pose prints one on the other
            Vector3 bedrock = new Vector3(HillLandscape.FootX + land.CrestWidth * (besideToday ? .25f : .22f), HillLandscape.Bedrock * (besideToday ? .7f : .5f), z + .3f);
            var government = Label(BedrockWords, bedrock, .5f, Ice, plate: besideToday);
            bedrockBuilt = bedrock;
            labels.Add((government, Structure, false));
            bedrockName = new Placed { Text = government, At = bedrock, Margin = besideToday ? PlateMargin : Vector2.zero };
            tierPlaces.Add(bedrockName);
            Then(0, bedrock, Ice);
            // The ridges above the strata at the crest, then the crest line itself, bright: the wave's leading edge.
            var ridgeFill = new List<Vector3>(); var strata = new List<Vector3>(); var edge = new List<LinePoint>();
            for (float x = x0; x <= x1; x += .5f)
            {
                float s = land.LayerAt(year, 4, x), g = land.Ground(x, land.CrestZ);
                strata.Add(new Vector3(x, s, z)); ridgeFill.Add(new Vector3(x, g, z));
                edge.Add(new LinePoint(new Vector3(x, g + .05f, land.CrestZ), WithAlpha(White, .95f), 2.4f, 0, 1));
            }
            fill.AddBand(strata, ridgeFill, new[] { (Color32)WithAlpha(EconomyStyle.Capital, .22f) }, Id(Part.Face), 1.6f);
            crest.AddPolyline(edge, Id(Part.Crest));
            // The front breaks forward: spray arcs fall from the crest into the future.
            for (float x = x0 + 4; x <= x1 - 4; x += 3.5f)
            {
                float g = land.Ground(x, land.CrestZ); if (g < .5f) continue;
                var arc = new List<LinePoint>();
                for (int s = 0; s <= 14; s++)
                {
                    float t = s / 14f;
                    Vector3 p = new Vector3(x, g + 1.4f * Mathf.Sin(t * Mathf.PI * .6f) - g * .75f * t * t, land.CrestZ + 10 * t);
                    arc.Add(new LinePoint(p, WithAlpha(Color.Lerp(White, EconomyStyle.Capital, .3f), .55f * (1 - t)), 1.2f, 0, 1));
                }
                spray.AddFlowPath(arc, Id(Part.Spray), .6f, x * .1f);
            }
            // the crest's name stands where the crowns, the companies' lines and the arcs run behind it (beside today's crest, its
            // own crest and today's outline; in the encounters', their ties): it reads on a plate in the views of the wave and the
            // encounters' (Plated, Tick)
            crestName = Label("<b>" + year + "</b> · the crest: that year's economy", new Vector3(HillLandscape.FootX + land.CrestWidth * .5f, land.Ground(HillLandscape.FootX + land.CrestWidth * .5f, land.CrestZ) + 12, land.CrestZ + 2), .36f, White, plate: true);
            labels.Add((crestName, Structure, true));
            // the wake's name reads over its ribs, about 10 px an em from the overview, on a plate where the crest's hillside, the
            // crowns, the companies' bundles and the bedrock's arcs run behind it
            var wake = Label("THE WAKE · the economy's past, one rib a year", new Vector3(HillLandscape.FootX + land.SliceWidth((land.FirstYear + land.Year) / 2) * .5f, land.Ground(HillLandscape.FootX + 30, HillLandscape.Z((land.FirstYear + land.Year) / 2)) + 16, HillLandscape.Z((land.FirstYear + land.Year) / 2)), .4f, Ice, plate: true);
            labels.Add((wake, Structure, false));
            // both are drawn over the companies' names, which keep clear of them and their plates (StackNames): every survivor's
            // line ends at the crest, around its name
            crestPlate = new Placed { Text = crestName, Margin = PlateMargin }; wakeName = new Placed { Text = wake, Margin = PlateMargin };
            Surface(fill, Part.Face);
            Lines(lines, Part.Face, false, false);
            var r = Lines(crest, Part.Crest, true, false); r.sharedMaterial.SetFloat("_FlowFreq", 1.5f); r.sharedMaterial.SetFloat("_FlowSpeed", .7f);
            r = Lines(spray, Part.Spray, true, false); r.sharedMaterial.SetFloat("_FlowFreq", 1.5f); r.sharedMaterial.SetFloat("_FlowSpeed", .7f);
        }

        /// <summary>The direction of time at the crest: an arrow laid along the wave's axis from the crest's far end out over
        /// the front, named at its middle. It stands in the world, so it points the way time runs from any pose (an arrow in
        /// text faces the camera and points screen-right: into the past, from every pose that looks back at the crest).</summary>
        void Arrow()
        {
            var b = new LineMeshBuilder(); Color c = WithAlpha(Ice, .8f);
            float x = HillLandscape.FootX + land.CrestWidth + 16, y = land.LayerAt(land.Year, 4, HillLandscape.FootX + land.CrestWidth * .9f) + 14, l = 2.2f;
            Vector3 tail = new Vector3(x, y, land.CrestZ + 1), head = new Vector3(x, y, land.CrestZ + 22);
            b.AddSegment(tail, head, c, 2, 0, Id(Part.Arrow), 1);
            // the head: one chevron across the ground and one upright, so it reads from above and from the side
            b.AddPolyline(new[] { head + new Vector3(-l * .6f, 0, -l), head, head + new Vector3(l * .6f, 0, -l) }, c, 2, 0, Id(Part.Arrow), 1);
            b.AddPolyline(new[] { head + new Vector3(0, -l * .6f, -l), head, head + new Vector3(0, l * .6f, -l) }, c, 2, 0, Id(Part.Arrow), 1);
            Lines(b, Part.Arrow, false, false);
            int latest = Latest;
            string after = land.Year >= latest ? "FUTURE · after " + land.Year + ", not yet made" : "LATER YEARS · " + (land.Year + 1) + " to " + latest;
            // the name, about twice the arrow's length on screen, reaches from its middle back over the crest's far end and into
            // what stands there: beside today's crest today's outline, from the companies' pose the tech crest's line and crowns,
            // in the replay's end overview a tag's stalk. It stands raised on a plate in every view that names it (all of them
            // Plated); Tick hides it under the hover card.
            var label = Label(after, (tail + head) * .5f + Vector3.up * 5, .5f, c, plate: true);
            labels.Add((label, TimeArrow, false)); arrowName = new Placed { Text = label, Margin = PlateMargin };
        }

        /// <summary>The present the wave is compared with: the year the land opens on (2025), which the views of the whole
        /// wave frame as now.</summary>
        static int Latest => EconomyState.DefaultYear(EconomyState.MaxYear);

        /// <summary>Whether a land's crest is drawn beside today's: an earlier year in 1972's view, the only view that shows the
        /// comparison. The years a replay or the scrubber passes through elsewhere build none of it.</summary>
        static bool BesideToday(HillLandscape l) => LandView.PresetId == "y1972" && l.Year < Latest;

        /// <summary>Under a tier's name on a crest that stands back in time (1972's view): the tier's share of all output then
        /// and today (the bedrock is tier 0), on a plate like the name's, or the crest line strikes it through. Sized for that
        /// view's pose (HillPresets, 190 units away): TECH's, the farthest, is 14 px an em at 1080 lines; a new pose needs them
        /// measured again.</summary>
        void Then(int tier, Vector3 at, Color color)
        {
            if (!besideToday) return;
            int latest = Latest; var data = LandService.Model.Data;
            // TECH's, the longest line at the narrowest tier, steps toward the camera so it ends before the TECH crowns
            TextMeshPro name = labels[labels.Count - 1].text;
            var share = Label(LandFacts.Percent(TierShare(data, tier, land.Year)) + " of all output · " + LandFacts.Percent(TierShare(data, tier, latest)) + " in " + latest,
                tier == 4 ? at + new Vector3(0, -2.1f, 6) : at + Vector3.down * 3.1f, .43f, color, plate: true);
            labels.Add((share, Earlier, false));
            Compare(share, .43f, name);
        }

        void Compare(TextMeshPro t, float size, TextMeshPro name)
        {
            Placed under = tierPlaces.Find(p => p.Text == name);
            compared.Add((new Placed { Text = t, At = t.transform.localPosition, Margin = PlateMargin }, size, under,
                t.GetPreferredValues(t.text).y, under == null ? 0 : name.GetPreferredValues(name.text).y));
        }

        /// <summary>The bedrock's name as the view and the screen give it room, and where it stands: upright in the bedrock's own
        /// view in one word, clear of the officeholders' heads; in the layers view on the middle of its face, clear of the
        /// block's lower edge.</summary>
        void WordBedrock(string view)
        {
            if (bedrockName == null) return;
            bool one = view == "foundation" && ScreenLayout.IsPortrait;
            string words = one ? "GOVERNMENT" : BedrockWords;
            if (bedrockName.Text.text != words) { bedrockName.Text.text = words; bedrockName.Half = Vector2.zero; }
            Vector3 at = view == "landscape" && !besideToday
                ? new Vector3(HillLandscape.FootX + land.CrestWidth * .34f, HillLandscape.Bedrock * .4f, land.CrestZ + .35f)
                : one ? bedrockBuilt + Vector3.right * (land.CrestWidth * .04f) : bedrockBuilt;
            if (bedrockName.At != at) { bedrockName.At = at; bedrockName.Text.transform.localPosition = at; }
        }

        const string BedrockWords = "GOVERNMENT · the bedrock everything stands on";
        Vector3 bedrockBuilt;

        /// <summary>
        /// The words of the faces before the companies' names are placed (and keep clear of them): the tiers' and the bedrock's
        /// at their places, 1972's shares under their names' letters. On an upright screen, in the views of the wave that name
        /// them, each word is held inside the frame's sides; 1972's, name and share together, on any screen, and the layers
        /// view's upright are lowered from the highest down until none lies on another.
        /// </summary>
        void SetWords(CameraRig rig, string view)
        {
            bool upright = ScreenLayout.IsPortrait && (view == "companies" || view == "y1972" || view == "landscape" || view == "foundation");
            bool apart = view == "y1972" || upright && view == "landscape";
            float gap = 6 * rig.Cam.pixelHeight / 1080f, margin = upright ? Side(rig) : 14 * rig.Cam.pixelHeight / 2160f;
            placed.Clear();
            foreach (var c in compared)
                if (c.name == null)
                {
                    c.word.Text.transform.localPosition = c.word.At;
                    if (!(upright || apart) || !c.word.Text.gameObject.activeSelf) continue;
                    Inside(rig, c.word, margin); placed.Add(OnScreen(rig, c.word));
                }
            // the highest first: tech down to raw materials, then the bedrock under them
            for (int k = 0; k < tierPlaces.Count; k++)
            {
                Placed name = tierPlaces[k < tierPlaces.Count - 1 ? tierPlaces.Count - 2 - k : k], share = null;
                if (name == bedrockName && !besideToday) continue;                    // ClearBedrock places it
                name.Text.transform.localPosition = name.At;
                foreach (var c in compared)
                    if (c.name == name)
                    {
                        // plate under plate
                        float clear = (c.nameTall * .5f + PlateMargin.y) * name.Text.transform.localScale.y + (c.tall * .5f + PlateMargin.y) * c.word.Text.transform.localScale.y;
                        share = c.word;
                        share.Text.transform.localPosition = share.At + Vector3.down * Mathf.Max(0, clear - (name.At.y - share.At.y));
                    }
                if (!(upright || apart) || !name.Text.gameObject.activeSelf) continue;
                Inside(rig, name, margin); if (share != null) Inside(rig, share, margin);
                if (!apart) continue;
                for (int step = 0; step <= placed.Count; step++)
                {
                    Rect box = OnScreen(rig, name);
                    if (share != null) { Rect under = OnScreen(rig, share); box = Rect.MinMaxRect(Mathf.Min(box.xMin, under.xMin), Mathf.Min(box.yMin, under.yMin), Mathf.Max(box.xMax, under.xMax), Mathf.Max(box.yMax, under.yMax)); }
                    float down = 0;
                    foreach (var other in placed) if (Grown(box, gap * .5f).Overlaps(Grown(other, gap * .5f))) down = Mathf.Max(down, box.yMax - other.yMin + gap + Spare);
                    if (down == 0) break;
                    Move(rig, name, rig.Cam.transform.up * -down);
                    if (share != null) Move(rig, share, rig.Cam.transform.up * -down);
                }
                placed.Add(OnScreen(rig, name));
                if (share != null) placed.Add(OnScreen(rig, share));
            }
        }

        /// <summary>Main thread: adds the boxes on screen of the names on the layers view's cut face, which stand where they are:
        /// the label system's names of the industries keep out of them as out of the HUD's blocks (<see cref="HillLabels"/>).</summary>
        public static void FaceNames(List<Rect> into, CameraRig rig)
        {
            if (!active || !active.content || LandView.PresetId != "landscape") return;
            foreach (var n in active.tierPlaces) if (n.Text.gameObject.activeInHierarchy) into.Add(OnScreen(rig, n));
        }

        /// <summary>Moves a label by so many screen pixels (given along the camera's own axes), at the depth it stands.</summary>
        static void Move(CameraRig rig, Placed p, Vector3 px)
        {
            Transform t = p.Text.transform; float per = rig.PixelsPerUnit(t.position);
            if (per > 0) t.position += px / per;
        }

        /// <summary>The room an upright picture's names keep to the frame's sides, px: 20 of a screen 1080 wide.</summary>
        static float Side(CameraRig rig) => 20f * rig.Cam.pixelWidth / 1080f;

        /// <summary>Holds a label whose place is in the picture inside the frame's sides.</summary>
        static void Inside(CameraRig rig, Placed p, float margin)
        {
            Rect box = OnScreen(rig, p); float wide = rig.Cam.pixelWidth;
            if (box.width == 0 || box.center.x < 0 || box.center.x > wide) return;
            float dx = Mathf.Max(0, margin - box.xMin) - Mathf.Max(0, box.xMax + margin - wide);
            if (dx != 0) Move(rig, p, rig.Cam.transform.right * dx);
        }

        /// <summary>A tier's share of all industries' value added in a year (BEA, industries.json).</summary>
        static double TierShare(Data.EconomyData data, int tier, int year)
        {
            double part = 0, all = 0;
            foreach (var ind in data.Industries) { double v = Math.Max(0, ind.ValueAdded.GrowthAt(year)); all += v; if (ind.TierIndex == tier) part += v; }
            return all > 0 ? part / all : 0;
        }

        /// <summary>All industries' value added in a year, in today's dollars.</summary>
        static double RealOutput(Data.EconomyData data, int year)
        {
            double sum = 0;
            foreach (var ind in data.Industries) sum += data.Real(Math.Max(0, ind.ValueAdded.GrowthAt(year)), year);
            return sum;
        }

        /// <summary>
        /// A crest that stands back in time beside today's (view "y1972"): today's crest outlined over it, at its place, so
        /// the two compare where they stand (today's own place in time is where the camera stands to look back at 1972),
        /// with how much more the economy makes after inflation; the road of lives runs on past the crest to now.
        /// </summary>
        void ThenAndNow()
        {
            int latest = Latest;
            if (land.Year == latest) today = land;
            if (!besideToday) return;
            // only the year's geometry is read: the players placed on it are the shown year's
            if (today == null || today.Year != latest) today = new HillLandscape(new LandSnapshot { Year = latest, Players = snapshot.Players });
            var b = new LineMeshBuilder(); var outline = new List<LinePoint>();
            // the label stands over the outline's middle tiers: clear of the year chip on the left and the arrow above the far end
            float z = land.CrestZ + .15f, x1 = HillLandscape.FootX + today.CrestWidth + 18, mid = HillLandscape.FootX + today.CrestWidth * .4f, top = 0;
            for (float x = HillLandscape.FootX - 8; x <= x1; x += .5f)
            {
                float g = today.Ground(x, today.CrestZ); if (Mathf.Abs(x - mid) < 25) top = Mathf.Max(top, g);
                outline.Add(new LinePoint(new Vector3(x, g + .05f, z), WithAlpha(White, .7f), 1.4f, 0, 1));
            }
            b.AddPolyline(outline, Id(Part.Ghost));
            Lines(b, Part.Ghost, false, false);
            var data = LandService.Model.Data;
            double growth = RealOutput(data, latest) / Math.Max(1e-9, RealOutput(data, land.Year));
            // the outline's peak runs through the caption: it stands on a plate
            labels.Add((Label("outline: the crest of <b>" + latest + "</b>, for scale\nthe economy makes " + growth.ToString("0.0", LandFacts.Ci) + " times as much" +
                (ScreenLayout.IsPortrait ? "\n" : " ") + "as in " + land.Year + ", after inflation",
                // upright it stands higher, over the arrow's name
                new Vector3(mid, top + (ScreenLayout.IsPortrait ? 30 : 9), z + 1), .34f, White, plate: true), Earlier, false));
            Compare(labels[labels.Count - 1].text, .34f, null);
        }

        // ------------------------------------------------------------------ company lifelines

        /// <summary>Height of a company above its ridge: the towers' beam (log of market value), grown in over its first years.</summary>
        static float Lift(double value) => 2 + Mathf.Log10(1 + (float)Math.Max(0, value)) * 2.4f;

        /// <summary>The companies' roads: a way for every company (others stand where it passes a year, <see cref="CompanyAtYear"/>),
        /// cut for the most valuable of the year shown, for every one that ended and for their buyers.</summary>
        void Lives()
        {
            CompaniesKey = null;
            if (lives == null) return;
            var all = lives.Lives;
            var alive = new List<int>(); var gone = new List<int>(); var drawn = new HashSet<int>();
            for (int i = 0; i < all.Length; i++)
            {
                var l = all[i];
                if (l.Founded > land.Year) continue;
                if (l.Alive || l.Ended > land.Year) alive.Add(i);
                else if (l.Ended >= land.FirstYear) gone.Add(i);
            }
            alive.Sort((a, c) => all[c].ValueAt(land.Year).CompareTo(all[a].ValueAt(land.Year)));
            gone.Sort((a, c) => all[c].Peak(out _).CompareTo(all[a].Peak(out _)));
            for (int n = 0; n < alive.Count && n < Survivors; n++) drawn.Add(alive[n]);
            foreach (int i in gone)
            {
                drawn.Add(i);
                // a purchase bends into its buyer's road, so the buyer has one, and so has the buyer's buyer
                for (int to = all[i].Successor; to >= 0 && all[i].Fate != "bankrupt" && all[to].Founded <= all[i].Ended && drawn.Add(to); to = all[to].Successor) { }
            }
            // companies of one industry lie side by side across their ridge in order of founding, those with a road first
            var byIndustry = new Dictionary<int, List<int>>();
            for (int i = 0; i < all.Length; i++)
            {
                if (!byIndustry.TryGetValue(all[i].Industry, out var list)) byIndustry[all[i].Industry] = list = new List<int>();
                list.Add(i);
            }
            var offset = new float[all.Length];
            foreach (var list in byIndustry.Values)
            {
                list.Sort((a, c) => all[a].Founded.CompareTo(all[c].Founded));
                int count = 0; foreach (int i in list) if (drawn.Contains(i)) count++;
                int k = 0; foreach (int i in list) if (drawn.Contains(i)) offset[i] = count == 1 ? 0 : (k++ / (float)(count - 1) - .5f) * 1.9f;
            }
            // The stored firms' towers (where survivors arrive), placed as HillActivityLayer places them.
            var towers = snapshot.Land.Towers; var halo = new Dictionary<int, Vector3>(); var at = new int[land.Hills.Length]; var total = new int[land.Hills.Length];
            foreach (var t in towers) total[t.Industry]++;
            foreach (var t in towers)
            {
                Vector3 seat = land.FirmSeat(t.Industry, at[t.Industry], total[t.Industry]); at[t.Industry]++;
                int life = lives.OfTower(t.Ticker, t.Name);
                if (life >= 0) { halo[life] = seat + Vector3.up * (2 + Mathf.Log10(1 + (float)Math.Max(0, t.MarketCap)) * 2.4f); towered.Add(life); }
            }
            var cut = new Cut { Fill = .42f };
            for (int i = 0; i < all.Length; i++)
            {
                var path = Path(i, offset, halo.TryGetValue(i, out Vector3 h) ? h : (Vector3?)null);
                if (path == null) continue;
                paths[i] = path;
                if (!drawn.Contains(i)) continue;
                CutRoad(cut, i, 1, Vector3.zero);
                for (int k = 0; k < path.Count; k += 4) samples.Add((i, path[k].Data));
                samples.Add((i, path[path.Count - 1].Data));
            }
            roads = Piece("Companies", cut);
            chosenRoad = Piece("Chosen company", new Cut());

            // the few that are named at first glance: the most valuable alive and the largest that ended; every other on hover
            for (int n = 0; n < gone.Count; n++)
            {
                var l = all[gone[n]];
                if (!paths.TryGetValue(gone[n], out var path)) continue;
                string fate = l.Fate == "bankrupt" ? "failed " + l.Ended : l.Fate == "breakup" ? "broken up " + l.Ended
                    : (l.Fate == "acquired" ? "bought " : "merged ") + l.Ended;
                Name(l.Name + " · " + fate, path[path.Count - 1].Data, Color.Lerp(path[0].Color, White, .5f), gone[n], n < 4);
            }
            int survivors = 0;
            for (int n = 0; n < alive.Count; n++)
            {
                if (!paths.TryGetValue(alive[n], out var path)) continue;
                bool named = survivors++ < 5;
                Name(all[alive[n]].Name, path[path.Count - 1].Data, Color.Lerp(path[path.Count - 1].Color, White, .5f), alive[n], named);
            }
            CompaniesKey = new HillPresets.ViewKey(new (string, Color)[] { ("Sells a need", EconomyStyle.Capital), ("Sells a want", EconomyStyle.Desire), ("Sells safety from a fear", EconomyStyle.Fear) },
                "Each road is one company over time, higher and broader with its market value; its colour is what it mostly sells, judged by an AI model (Jev). " +
                "A broken end: it failed. A bend into another road: it was bought. Drawn: " + Mathf.Min(Survivors, alive.Count) + " of " + alive.Count +
                " alive in " + land.Year + ", the most valuable" + (gone.Count > 0 ? ", and all " + gone.Count + " that ended." : "."));
        }

        /// <summary>One company's road: its plates, and the broken plate of a failure or a break-up.</summary>
        void CutRoad(Cut cut, int index, float broad, Vector3 lift)
        {
            var l = lives.Lives[index]; var path = paths[index];
            strand.Clear();
            foreach (var p in path) { Color tone = p.Color; strand.Add(p.Data + lift, p.WidthPx * broad, tone.linear); }
            bool ended = !l.Alive && l.Ended <= land.Year;
            bool broken = ended && (l.Fate == "bankrupt" || l.Fate == "breakup");
            // a purchase ends in a point, in its buyer's road or, where the buyer has none here, turned away from the ridge
            strand.Lay(cut, ended && !broken);
            if (!broken) return;
            Vector3 end = path[path.Count - 1].Data + lift;
            float w = Mathf.Max(2.2f, path[path.Count - 1].WidthPx * broad * 1.3f);
            Color c = path[path.Count - 1].Color; c = c.linear * .9f; c.a = 1;
            // three pieces of the last plate, apart, fallen and each askew its own way
            for (int k = 0; k < 3; k++)
            {
                Vector3 mid = end + new Vector3((k - 1) * w * .75f, -.9f - .9f * k + (k == 2 ? 1.3f : 0), 1.3f + 1.1f * k);
                float turn = .5f + 2.1f * k;
                Vector3 a = mid + new Vector3(Mathf.Cos(turn), .45f * Mathf.Sin(turn * 2), Mathf.Sin(turn)) * (w * .75f);
                Vector3 b = mid + new Vector3(Mathf.Cos(turn + 2.3f), -.35f, Mathf.Sin(turn + 2.3f)) * (w * .6f);
                Vector3 d = mid + new Vector3(Mathf.Cos(turn + 4.1f), .15f, Mathf.Sin(turn + 4.1f)) * (w * .55f);
                cut.Tri(a, b, d, c, Vector3.one * .7f);
            }
        }

        /// <summary>A piece of cut facets on the wave; its mesh goes with the wave.</summary>
        CutPiece Piece(string name, Cut cut)
        {
            var piece = new CutPiece(content.transform, name);
            cut.Into(piece.Mesh, 2000);
            owned.Add(piece.Mesh);
            return piece;
        }

        /// <summary>The roads as the table says; while one company is pointed at or chosen, the others step back under it.</summary>
        void FollowRoads()
        {
            if (roads == null) return;
            float light = EconomyEmphasis.Get(Keys[(int)Part.Lives]);
            bool one = focused >= 0 && !chosenRoad.Mesh.bounds.size.Equals(Vector3.zero) && chosenRoad.Mesh.vertexCount > 0;
            roads.Shown = light > .07f && roads.Mesh.vertexCount > 0;
            roads.Look(1, light * (one ? .45f : 1), Cut.Undimmed);
            float lit = EconomyEmphasis.Get(Keys[(int)Part.Focus]);
            chosenRoad.Shown = one && lit > .07f;
            chosenRoad.Look(1, 1.5f * lit, Cut.Undimmed);
        }

        /// <summary>A company's name over the end of its road, shown on hover (and in the companies' view when
        /// <paramref name="always"/>), moved clear of the labels before it on screen (<see cref="StackNames"/>).</summary>
        void Name(string text, Vector3 end, Color color, int life, bool always)
        {
            Vector3 at = end + Vector3.up * NameRise;
            var t = Label(text, at, .3f, color, plate: true);
            labels.Add((t, life, always)); companyNames.Add(new Placed { Text = t, At = at, Margin = PlateMargin });
        }

        /// <summary>
        /// Moves each company name shown, in the order they were built, to the first of its places (<see cref="Shift"/>) where
        /// its box on screen meets neither the labels drawn over it (the crest's and the wake's on their plates) nor the names
        /// placed before it; to the last place when none is free. Companies that ended in the same years on neighbouring ridges
        /// end at one point (Lehman Brothers and Washington Mutual, Bear Stearns and Countrywide in 2008), every survivor ends
        /// at the crest, around its name, and which way their names must part depends on the pose. A name stands
        /// <paramref name="raised"/> over the lines (<see cref="Raise"/>) once it has a free place; one that found none stays at
        /// the font's queue, under the plates it meets, rather than print over their text.
        /// </summary>
        void StackNames(CameraRig rig, bool raised)
        {
            const float Near = .6f;
            placed.Clear();
            Keep(rig, crestPlate); Keep(rig, wakeName);
            // the tiers' names, where the view shows them (SetWords has placed them), stay clear of the companies'
            foreach (var n in tierPlaces) Keep(rig, n);
            // upright the "What if?" button lies over the picture's upper corner, and its panel, when it is open, over more of it
            Vector2 chip = ScreenLayout.IsPortrait ? UI.HudBlocks.WhatIf : default;
            if (chip.y > 0) placed.Add(Rect.MinMaxRect(0, rig.Cam.pixelHeight - chip.y, chip.x, rig.Cam.pixelHeight));
            foreach (var n in companyNames)
            {
                if (!n.Text.gameObject.activeSelf) continue;
                Transform t = n.Text.transform; t.localPosition = n.At;
                Legible(rig, n.Text, .3f, 15);
                if (ScreenLayout.IsPortrait) Inside(rig, n, Side(rig));
                Rect box = OnScreen(rig, n);
                // a line: the text's own height
                float line = 2 * n.Half.y * t.localScale.y;
                int j = 0;
                while (j < 2 * NameLift && Meets(j < n.Lift ? Grown(box, Spare) : box, placed))
                {
                    j++;
                    t.localPosition = n.At + Vector3.up * Shift(j, line);
                    // lifted, it stands nearer the eye and so farther out: held inside again
                    if (ScreenLayout.IsPortrait) Inside(rig, n, Side(rig));
                    box = OnScreen(rig, n);
                }
                // upright the heading ends the places over a road's end: a name that found none stands beside those there
                if (ScreenLayout.IsPortrait && j == 2 * NameLift && Meets(box, placed))
                {
                    t.localPosition = n.At + Vector3.up * Shift(4, line);
                    box = OnScreen(rig, n);
                    float past = box.xMin;
                    foreach (var b in placed) if (b.yMin < box.yMax && b.yMax > box.yMin) past = Mathf.Max(past, b.xMax + 2 * Spare);
                    Move(rig, n, rig.Cam.transform.right * (past - box.xMin));
                    box = OnScreen(rig, n);
                }
                if (raisedText) Use(n.Text, raised && (j < 2 * NameLift || !Meets(box, placed)));
                n.Lift = j;
                placed.Add(box);
                // the same place on screen, nearer the eye: in front of the roads that pass before it, so its plate shows
                Vector3 eye = rig.Cam.transform.position;
                t.position = Vector3.Lerp(eye, t.position, Near);
                t.localScale *= Near;
            }
        }

        /// <summary>
        /// How far a company name's place <paramref name="j"/> stands from its own (world units, <paramref name="line"/> being
        /// its text's height): by turns under its line's end, as far under as its own stands over it, and a line up, each pair
        /// a line further out. Each name takes the nearest free place, over the end before under it; a whole line down would
        /// centre it on the end, its line's last stretch and mark (× a failure, ○ a takeover) drawn through its letters.
        /// </summary>
        static float Shift(int j, float line) => j % 2 == 1 ? -2 * NameRise - (j - 1) / 2 * line : j / 2 * line;

        /// <summary>Takes a label's box on screen, while it is shown, before the names are placed: they keep clear of it.</summary>
        void Keep(CameraRig rig, Placed p)
        {
            if (p != null && p.Text.gameObject.activeSelf) placed.Add(OnScreen(rig, p));
        }

        /// <summary>Steps the bedrock's name (whole lines, at most three) off the raw materials' name, on the side of it where
        /// it stands on screen: the companies view and the tour's last pose print one on the other, and no one place clears it
        /// in every pose. Beside today's crest both keep the places 1972's view was measured for (<see cref="Face"/>).</summary>
        void ClearBedrock(CameraRig rig)
        {
            if (bedrockName == null || rawName == null || besideToday || !bedrockName.Text.gameObject.activeSelf || !rawName.Text.gameObject.activeSelf) return;
            Transform t = bedrockName.Text.transform; t.localPosition = bedrockName.At;
            Rect raw = OnScreen(rig, rawName), box = OnScreen(rig, bedrockName);
            float line = 2 * bedrockName.Half.y * t.localScale.y * (box.center.y > raw.center.y ? 1 : -1);
            int k = 0;
            while (k < 3 && (k < bedrockName.Lift ? Grown(box, Spare) : box).Overlaps(raw))
            {
                k++;
                t.localPosition = bedrockName.At + Vector3.up * (line * k);
                box = OnScreen(rig, bedrockName);
            }
            bedrockName.Lift = k;
        }

        static Rect Grown(Rect r, float px) => new Rect(r.x - px, r.y - px, r.width + 2 * px, r.height + 2 * px);

        /// <summary>A label's box on screen (pixels): its text's half size and its margin about its place (the text is centred
        /// there), at its scale and the camera's pixels per unit there; empty behind the camera.</summary>
        static Rect OnScreen(CameraRig rig, Placed p)
        {
            if (p.Half == Vector2.zero) p.Half = p.Text.GetPreferredValues(p.Text.text) * .5f;
            Transform t = p.Text.transform; Vector3 at = t.position, s = rig.Cam.WorldToScreenPoint(at);
            if (s.z <= 0) return Rect.zero;
            Vector2 half = (p.Half + p.Margin) * (t.lossyScale.x * rig.PixelsPerUnit(at));
            return new Rect(s.x - half.x, s.y - half.y, 2 * half.x, 2 * half.y);
        }

        static bool Meets(Rect box, List<Rect> boxes)
        {
            foreach (var b in boxes) if (box.Overlaps(b)) return true;
            return false;
        }

        /// <summary>A company's way: from its birth (or the wake's first year) along its ridge, at the height of its
        /// market value and as broad as it, to its end. Survivors with a tower bend into the tower's place; a company that
        /// was bought bends into its buyer's way, or off its ridge where the buyer has none; a failed one ends where it failed.
        /// A point's width is the road's breadth there, in units of the land.</summary>
        List<LinePoint> Path(int index, float[] offset, Vector3? tower)
        {
            var l = lives.Lives[index];
            float start = Mathf.Max(l.Founded, land.FirstYear), end = l.Alive || l.Ended > land.Year ? land.Year : l.Ended;
            if (end < start || start > land.Year) return null;
            // what it mostly sells, in that colour: gold, rose and ice blended by halves would all read as one
            Color color = Color.Lerp(EconomyStyle.Capital, EconomyStyle.Motive(Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, .6f, l.FearShare))),
                l.Judged ? Mathf.SmoothStep(0, 1, Mathf.InverseLerp(.4f, .6f, l.Persuaded)) : 0);
            var path = new List<LinePoint>();
            float arrive = tower.HasValue ? (float)HillLandscape.YearAt(tower.Value.z) : end;
            for (float y = start; y <= end + .001f; y += .25f)
            {
                float z = HillLandscape.Z(y); Vector2 ridge = land.RidgeAt(y, l.Industry);
                float x = ridge.x + offset[index] * ridge.y * .5f;
                double v = l.ValueAt(y); float lift = Lift(v) * (l.Founded >= land.FirstYear ? Mathf.SmoothStep(0, 1, (y - l.Founded) / 3f) : 1);
                Vector3 p = new Vector3(x, land.RidgeTopAt(y, l.Industry) + lift, z);
                if (tower.HasValue)
                {
                    // The last years bend toward the tower's place, arriving exactly on it.
                    float t = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(arrive - 4, arrive, y));
                    if (y > arrive) break;
                    p = Vector3.Lerp(p, new Vector3(tower.Value.x, tower.Value.y, z), t);
                }
                path.Add(new LinePoint(p, color, Broad(v)));
            }
            if (path.Count == 0) return null;
            if (tower.HasValue) path.Add(new LinePoint(tower.Value, color, path[path.Count - 1].WidthPx));
            Vector3 last = path[path.Count - 1].Data; float wide = path[path.Count - 1].WidthPx;
            if (!l.Alive && l.Ended <= land.Year && l.Fate != "bankrupt" && l.Fate != "breakup")
            {
                bool bought = l.Successor >= 0 && lives.Lives[l.Successor].Founded <= l.Ended;
                Vector3 to = last + new Vector3(-2.5f, 2.5f, 3);
                if (bought)
                {
                    var buyer = lives.Lives[l.Successor]; Vector2 ridge = land.RidgeAt(l.Ended + 3, buyer.Industry);
                    to = new Vector3(ridge.x + offset[l.Successor] * ridge.y * .5f, land.RidgeTopAt(l.Ended + 3, buyer.Industry) + Lift(buyer.ValueAt(l.Ended + 3)),
                        Mathf.Min(HillLandscape.Z(l.Ended + 3), land.CrestZ - .4f));
                }
                for (int s = 1; s <= 10; s++)
                {
                    float t = s / 10f, side = Mathf.SmoothStep(0, 1, t);
                    Vector3 p = new Vector3(Mathf.Lerp(last.x, to.x, side), Mathf.Lerp(last.y, to.y, side) + Mathf.Sin(t * Mathf.PI) * (bought ? 2.5f : 0), Mathf.Lerp(last.z, to.z, t));
                    path.Add(new LinePoint(p, color, wide));
                }
            }
            return path;
        }

        /// <summary>A road's breadth (units of the land) for a market value ($B, 2025): wider by the same step for each ten times.</summary>
        static float Broad(double value) => .5f + .75f * Mathf.Log10(1 + (float)Math.Max(0, value));

        void DrawFocus()
        {
            // a company with no road in this wave (one clicked in another year's) has no card
            string text = "";
            var cut = new Cut { Fill = .45f };
            if (focused >= 0 && paths.TryGetValue(focused, out var path))
            {
                CutRoad(cut, focused, 1.35f, Vector3.up * .35f);
                var l = lives.Lives[focused]; Vector3 at = path[path.Count - 1].Data;
                double peak = l.Peak(out int peakYear);
                string life = l.Founded + "–" + (l.Alive ? "" : l.Ended.ToString(LandFacts.Ci)) + (l.Alive ? " · alive" : " · " + l.Fate);
                text = "<b>" + l.Name + "</b>  " + life + (l.Event != null ? " (" + l.Event + ")" : "") +
                    "\n" + LandService.Model.Data.Industries[l.Industry].Name + " · " + l.Sells +
                    "\npeak " + LandFacts.Money(peak) + " in " + peakYear + " (2025 $, approximate" + (l.Private ? ", private valuation" : "") + ")";
                // four judgments, each of the firm's sales on its own (0 to 100%), not shares of them: they need not add up to 100%
                if (l.Judged) text += "\nhow it sells, each judged on its own by Jev:" + (ScreenLayout.IsPortrait ? "\n" : " ") + "manufactured want " + LandFacts.Percent(l.Manufactured) + " · fear " + LandFacts.Percent(l.FearSold) +
                    " · captive " + LandFacts.Percent(l.Captive) + " · habit " + LandFacts.Percent(l.Habit);
                cardAt = path[path.Count / 2].Data;
            }
            // a new card (another company's, or a new wave's) decides afresh whether it steps clear of the crest's name
            focusLabel.text = text; cardLifted = false;
            if (text.Length > 0) { cardPlate.localScale = PlateSize(focusLabel); card.Half = Vector2.zero; }
            if (chosenRoad != null) cut.Into(chosenRoad.Mesh, 2000);
        }

        /// <summary>Threads from the road (the population's lifelines at the crest year) out to every cohort on the wave.</summary>
        void Fan()
        {
            var b = new LineMeshBuilder();
            Vector3 road = frame.Local(EconomyStage.OnRoad(land.Year, GraphStyle.HumansY, EconomyStyle.FramingRho)), toward = Vector3.zero; int n = 0;
            for (int i = 0; i < land.People.Length; i++)
            {
                if (land.Cloud[i]) continue;
                Vector3 to = land.People[i] + Vector3.up * .3f; var pts = new LinePoint[25]; toward += to; n++;
                for (int s = 0; s < pts.Length; s++)
                {
                    float t = s / 24f; Vector3 p = Vector3.Lerp(road, to, t); p.y = Mathf.Lerp(road.y, to.y, t * t) + Mathf.Sin(t * Mathf.PI) * 2;
                    pts[s] = new LinePoint(p, WithAlpha(People, .5f), .7f, 0, 1);
                }
                b.AddFlowPath(pts, Id(Part.Fan), .4f, i * .21f);
            }
            // the fan's name reads over the crest, the threads and the road's ribbons that run behind it, on a plate; it is shown
            // only where it is large enough to read (Tick)
            labels.Add((Label("the road of lives fans out into the economy", road + new Vector3(4, 4, -2), .18f, People, plate: true), Road, false));
            // The families' view looks along the fan from a few dozen units: its own smaller label, a little way out along it.
            if (n > 0) labels.Add((Label("the road of lives fans out into the economy", Vector3.Lerp(road, toward / n, .15f) + Vector3.up * 2.5f, .1f, People, true), Families, false));
            Lines(b, Part.Fan, true, false);
        }

        /// <summary>Money along time, as two roads of plates at the crest: what the households save leaves over the edge into
        /// the future as gold (capital that builds what comes next), and their debt arrives from there in white (spending
        /// drawn from income not yet earned); the words beside them give both sums, without the top 1%, whose stones float
        /// apart. The scenario's balances are used while one runs.</summary>
        void Future()
        {
            var players = snapshot.Players.Players; var program = PlayerMindProgram.Active;
            if (program != null && program.Players.Length != players.Length) program = null;
            double saved = 0, owed = 0;
            for (int i = 0; i < players.Length; i++)
            {
                if (land.Cloud[i]) continue;
                double saving = program?.Players[i].Saving ?? players[i].Saving, debt = program?.Players[i].Debt ?? players[i].Debt;
                if (saving > .05) saved += saving;
                if (debt > .05) owed += debt;
            }
            float middle = HillLandscape.FootX + land.CrestWidth * .46f, high = land.Ground(middle, land.CrestZ) + 3;
            savingRoad = OverTheEdge("Saving", new Vector3(middle + 9, high, land.CrestZ - 4), new Vector3(middle + 9, high * .55f, land.CrestZ + 34), EconomyStyle.Capital);
            debtRoad = OverTheEdge("Debt", new Vector3(middle - 9, high * .55f, land.CrestZ + 34), new Vector3(middle - 9, high, land.CrestZ - 4), White);
            // no arrows in the text: it faces the camera, which looks back at the crest from the future
            var at = new Vector3(middle, high * .55f - 4, land.CrestZ + 44);
            var sums = Label("<color=#FFC456><b>SAVING</b> · " + LandFacts.Money(saved) + " a year, sent into the future</color>\n<b>DEBT</b> · " +
                LandFacts.Money(owed) + " owed, drawn from future income\n<size=80%>simulated households, without the top 1%</size>", at, .4f, White, plate: true);
            labels.Add((sums, Rivers, false));
            savingWord = new Placed { Text = sums, At = at, Margin = PlateMargin };
        }

        /// <summary>One road of money across the crest, arched, its last plate a point: which way it goes.</summary>
        CutPiece OverTheEdge(string name, Vector3 from, Vector3 to, Color colour)
        {
            var road = new Strand { Plate = 4, Gap = .6f, Speed = .25f, Light = .55f, Rim = .45f, Face = new Vector3(0, 1, .4f) };
            Color tone = colour.linear; tone.a = 1;
            for (int k = 0; k <= 24; k++) { float t = k / 24f; road.Add(Vector3.Lerp(from, to, t) + Vector3.up * Mathf.Sin(t * Mathf.PI) * 6, 4.5f, tone); }
            var cut = new Cut { Fill = .5f };
            road.Lay(cut, point: true);
            return Piece(name, cut);
        }

        // ------------------------------------------------------------------ picking

        void Pick(Camera camera)
        {
            HoverCompany = -1;
            if (!PointerInput.Available || UI.HillExplorer.Depth >= 3 || EventSystem.current && EventSystem.current.IsPointerOverGameObject()) return;
            if (EconomyEmphasis.Get(Keys[(int)Part.Lives]) < .2f && (SelectedCompany < 0 || LandView.PresetId != "strategy")) return;
            // the spending view tells the stored firms (at their towers): the pointer finds only their lines there, each a firm the
            // view can draw in full (HillStrategyLayer.Focus)
            bool strategy = LandView.PresetId == "strategy";
            Vector2 pointer = PointerInput.Position; float best = 12 * camera.pixelHeight / 1080f;
            foreach (var s in samples)
            {
                if (strategy && !towered.Contains(s.company)) continue;
                Vector3 screen = camera.WorldToScreenPoint(frame.World(s.at));
                if (screen.z <= 0) continue;
                float d = Vector2.Distance(pointer, screen); if (d < best) { best = d; HoverCompany = s.company; }
            }
            if (PointerInput.PressedThisFrame) pressed = pointer;
            if (PointerInput.ReleasedThisFrame && Vector2.Distance(pressed, pointer) < 5 && HillLandscapeLayer.HoverPlayer < 0)
                SelectedCompany = HoverCompany;
        }

        // ------------------------------------------------------------------ plumbing

        static Color Ridge(string level, int tier)
        {
            if (level == "matter") return WithAlpha(EconomyStyle.Matter, .55f);
            if (level == "life") return WithAlpha(EconomyStyle.Life, .55f);
            return WithAlpha(Color.Lerp(EconomyStyle.CapitalDim, EconomyStyle.Capital, (tier - 2) / 2f), .5f);
        }

        /// <summary>A mesh of lines. Data lines blend over what is behind them (where many meet, the top one's hue shows instead
        /// of a sum turning white); additive lines are the highlight, with the full pulse.</summary>
        MeshRenderer Lines(LineMeshBuilder b, Part part, bool flow, bool additive)
        {
            Mesh mesh = b.ToMesh("Wave " + part); owned.Add(mesh);
            Material material = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, 3204, additive, 0, flow ? additive ? 1 : Pulse : 0)); owned.Add(material);
            if (flow) { material.SetFloat("_FlowFreq", 2); material.SetFloat("_FlowSpeed", .4f); }
            var r = AddMesh("Wave " + part, mesh, material); r.transform.SetParent(content.transform, false);
            renderers.Add((r, part)); return r;
        }

        void Surface(SurfaceMeshBuilder b, Part part)
        {
            Mesh mesh = b.ToMesh("Wave " + part); owned.Add(mesh);
            Material material = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, 3194)); owned.Add(material);
            var r = AddMesh("Wave " + part, mesh, material); r.transform.SetParent(content.transform, false);
            renderers.Add((r, part));
        }

        /// <summary>A label facing the camera. One read <paramref name="over"/> the crest's lines is drawn after the hills, and
        /// one on a <paramref name="plate"/> also hides the lines
        /// behind it.</summary>
        TextMeshPro Label(string text, Vector3 at, float size, Color color, bool over = false, bool plate = false)
        {
            // a raised label is made under the layer (active), so the text wakes with the font's material to raise and can be
            // measured for its plate, then joins the hidden content
            over |= plate;
            var go = new GameObject("Wave label"); go.transform.SetParent(over ? transform : content.transform, false); go.transform.localPosition = at;
            var t = go.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = 24; t.alignment = TextAlignmentOptions.Center;
            t.color = color; t.textWrappingMode = TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(60, 8);
            if (over)
            {
                if (raisedText == null && t.fontSharedMaterial != null) { raisedText = new Material(t.fontSharedMaterial) { renderQueue = NameQueue }; raisedText.SetInt("unity_GUIZTestMode", (int)CompareFunction.Always); owned.Add(raisedText); }
                if (raisedText != null) t.fontSharedMaterial = raisedText;
                if (plate) Plate(t, PlateAlpha);
                go.transform.SetParent(content.transform, false);
            }
            go.transform.localScale = Vector3.one * size * LabelScale; return t;
        }

        /// <summary>A dark plate behind a label (a unit square scaled by <see cref="PlateSize"/>; it turns, scales and hides with
        /// the label), hiding <paramref name="alpha"/> of what is behind it: drawn after the hills and before the label's raised
        /// text (<paramref name="queue"/>), shown as its <paramref name="part"/> is (a name's in the views of the wave and the
        /// encounters', <see cref="Plated"/>; the hover card's wherever the card is). A label whose text changes sizes its plate
        /// again when it does (the hover card's, <see cref="DrawFocus"/>).</summary>
        Transform Plate(TextMeshPro t, float alpha, int queue = NameQueue - 1, Part part = Part.Plate)
        {
            var b = new SurfaceMeshBuilder();
            b.AddBand(new[] { new Vector3(-.5f, -.5f, 0), new Vector3(.5f, -.5f, 0) }, new[] { new Vector3(-.5f, .5f, 0), new Vector3(.5f, .5f, 0) },
                new[] { (Color32)WithAlpha(GraphStyle.Background, alpha) }, Id(part), 1);
            Mesh mesh = b.ToMesh("Wave plate"); owned.Add(mesh);
            Material material = GraphMaterials.Raw(GraphMaterials.Surface(Color.white, 1, queue)); owned.Add(material);
            // over the land, like the words on it: turned to the eye, half of it sank into the cut face
            material.SetFloat("_EdgeSoft", 0); material.SetFloat("_ZTest", (float)CompareFunction.Always);
            var r = AddMesh("Wave plate", mesh, material); r.transform.SetParent(t.transform, false); r.transform.localScale = PlateSize(t);
            renderers.Add((r, part)); return r.transform;
        }

        /// <summary>A label's plate in the label's own units: its text with the label system's margin (<see cref="PlateMargin"/>)
        /// on every side.</summary>
        static Vector3 PlateSize(TextMeshPro t)
        {
            Vector2 s = t.GetPreferredValues(t.text) + 2 * PlateMargin;
            return new Vector3(s.x, s.y, 1);
        }

        /// <summary>The wave is seen from a few hundred units: its labels are drawn larger than the hills' close-up ones.</summary>
        const float LabelScale = 2.2f;

        static Color WithAlpha(Color c, float a) { c.a = a; return c; }

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            owned.Clear(); renderers.Clear(); labels.Clear(); samples.Clear(); paths.Clear(); towered.Clear(); content = null; roads = chosenRoad = savingRoad = debtRoad = null; focusLabel = null; raisedText = null;
            companyNames.Clear(); decades.Clear(); tierNames.Clear(); tierPlaces.Clear(); compared.Clear(); crestName = null; cardPlate = null; crestPlate = wakeName = bedrockName = rawName = arrowName = card = savingWord = null; stackedView = null;
            cardOverArrow = false;
        }

        /// <summary>Sets the wave on screen aside (still drawn) for a rebuild: it goes when the new one is complete.</summary>
        void Retire()
        {
            DropRetired();
            retired = content; retiredOwned.AddRange(owned);
            owned.Clear(); renderers.Clear(); labels.Clear(); samples.Clear(); paths.Clear(); towered.Clear(); content = null; roads = chosenRoad = savingRoad = debtRoad = null; focusLabel = null; raisedText = null;
            companyNames.Clear(); decades.Clear(); tierNames.Clear(); tierPlaces.Clear(); compared.Clear(); crestName = null; cardPlate = null; crestPlate = wakeName = bedrockName = rawName = arrowName = card = savingWord = null; stackedView = null;
            cardOverArrow = false;
        }

        void DropRetired()
        {
            foreach (var o in retiredOwned) if (o) Destroy(o);
            if (retired) Destroy(retired);
            retiredOwned.Clear(); retired = null;
        }

        void OnDestroy() { Clear(); DropRetired(); HoverCompany = SelectedCompany = -1; if (active == this) active = null; }
    }
}
