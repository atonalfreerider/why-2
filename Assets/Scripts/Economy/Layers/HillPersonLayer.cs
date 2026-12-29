using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Economy.Draw;
using Why.Economy.Emphasis;
using Why.Economy.Land;
using Why.Economy.Model;

namespace Why.Economy.Layers
{
    /// <summary>Where the followed person's structures stand (land-local), published by <see cref="HillPersonLayer"/> for
    /// the view presets and the dilemma arena.</summary>
    public static class PersonFocus
    {
        public static PersonLife Life { get; internal set; }
        /// <summary>How high the head of the close-up stands over its place (world units).</summary>
        public const float HeadHigh = 4.8f;
        /// <summary>The person's place on the hillside, the mind in the head that stands on it, the arena beside it, the ladder's center.</summary>
        public static Vector3 Place { get; internal set; } = new Vector3(80, 20, 0);
        public static Vector3 Mind { get; internal set; } = new Vector3(80, 28, 0);
        public static Vector3 Arena { get; internal set; } = new Vector3(70, 26, 0);
        public static Vector3 LadderCenter { get; internal set; } = new Vector3(60, 12, 0);
        /// <summary>The ladder view's eye, so that the whole life stands in its frame: how far it stands from
        /// <see cref="LadderCenter"/>, and how wide a slice of it an upright screen must hold.</summary>
        public static float LadderDistance { get; internal set; } = 90;
        public static float LadderWidth { get; internal set; } = 90;
        /// <summary>The ladder view's eye: its turn from the land's own and how steeply it looks down (degrees).</summary>
        public const float LadderYaw = 118, LadderPitch = 16;
        /// <summary>False until a person was placed (the presets then use a default near the crest).</summary>
        public static bool Ready { get; internal set; }
        /// <summary>Incremented whenever the person or the land changes.</summary>
        public static int Version { get; internal set; }
        /// <summary>The views of the followed person.</summary>
        public static bool IsView(string id) => id == "atom" || id == "dilemma" || id == "ladder";
    }

    /// <summary>
    /// The person followed and their economic ladder (view "ladder"): the inspected person when one is selected, else a
    /// documented notable (the striver first; <see cref="PersonLife"/>). This layer chooses them, places them
    /// (<see cref="PersonFocus"/>), names the tour's points and draws the ladder; <see cref="HillCloseUpLayer"/> draws the
    /// close-up.
    /// <para><b>Ladder.</b> The person's adult life across the wave: each year at that year's z (the road's time), on
    /// the household's hill at the rung of the year's income rank, as one road of cut plates turning from labor blue to
    /// capital gold as agency rises (gold when in control), broader with net worth; jumps between hills arc over the ground;
    /// the life's events are stones on the road, the five that weigh most named; a thin white rail of plates runs at the
    /// parent's earnings rank; a walker repeats the life in a loop.</para>
    /// Synthetic people (one line = 100,000 people); motives and placements are model assumptions.
    /// </summary>
    [GraphScenes(EconomyLayouts.HillsScene)]
    public sealed class HillPersonLayer : GraphLayer
    {
        public override int Order => 59;
        enum Part { Atom, Pulls, Ladder, Count }
        /// <summary>Each part's emphasis key, by <see cref="Part"/>: its alpha in every view is the emphasis table's
        /// (EmphasisTable), and the meshes this layer builds carry the key's highlight ids.</summary>
        static readonly int[] Keys = EconomyEmphasis.Keys("person", "atom", "pulls", "ladder");
        static float Id(Part part) => EconomyEmphasis.Id(Keys[(int)part]);
        /// <summary>How many of a life's events are named.</summary>
        const int NamedEvents = 5;
        /// <summary>The smallest and the largest em (px at 1080 lines) of the ladder's names.</summary>
        const float TextPx = 15, MostPx = 21;
        /// <summary>How much of the way from the ladder's eye to its place a name is drawn: the same place on that view's
        /// screen, in front of the land and the road that stand before it.</summary>
        const float Near = .55f;
        static readonly Color Gold = EconomyStyle.Capital, Blue = EconomyStyle.Wages,
            White = new Color(1, .96f, .9f), Rose = EconomyStyle.Desire, Ice = EconomyStyle.Fear;
        readonly List<(Renderer renderer, Part part)> renderers = new List<(Renderer, Part)>();
        readonly List<(TextMeshPro text, float size)> labels = new List<(TextMeshPro, float)>();
        readonly Strand strand = new Strand { Plate = 2.8f, Gap = .5f, Speed = .25f, Light = .45f, Rim = .45f };
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        LandSnapshot snapshot; HillLandscape land; GameObject content; LandFrame frame;
        GameObject walker;
        Head walking;
        CutPiece underfoot, marks;
        float walkingSize, walkingYaw = float.NaN; TextMeshPro walkerLabel;
        readonly WorldLabelPlates plates = new WorldLabelPlates("Person plate", .9f, 3295, 3296);
        /// <summary>The road's names are drawn after the walker's head (3300), which passes behind them.</summary>
        readonly WorldLabelPlates namePlates = new WorldLabelPlates("Person name plate", .9f, 3305, 3306);
        /// <summary>A name on the road: its words and plate, its stone, where the ladder's eye sets it, the point its
        /// leader goes to from there, and the leader.</summary>
        sealed class RoadName
        {
            public TextMeshPro Text; public Renderer Words, Plate; public Vector3 Stone, Home, End; public Transform Leader;
            public int Weight;
        }
        readonly List<RoadName> named = new List<RoadName>();
        /// <summary>Upright: the places (screen) the names set so far take up.</summary>
        readonly List<Rect> taken = new List<Rect>();
        /// <summary>Upright: where the heading ends.</summary>
        UI.HudBlocks heading;
        /// <summary>How high the walker's head stands where the pose is near.</summary>
        const float HeadTall = 2.3f;
        /// <summary>The walker caption's plate, resized whenever the walker reaches another year.</summary>
        Transform walkerPlate;
        Vector3[] path; float[] pathLength; int[] pathRecord;
        int person = -2, selection = -2, shownRecord = -1;
        float clock;

        public override void Prepare(GraphContext ctx) { }
        public override void Upload(GraphContext ctx) { frame = EconomyStage.Land(); frame.Place(transform); }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (HillLandscapeLayer.Current == null || LandService.Current == null || LandService.Model?.Lives == null) return;
            if (HillLandscapeLayer.Current.Source != LandService.Current) return;   // the landscape catches up first
            // The landscape object is rebuilt for every selection or scenario step with the same geometry: only a new year's
            // land or another person rebuilds (and restarts the arena).
            if (snapshot != LandService.Current || land == null || land.Source != LandService.Current || selection != EconomyState.Person)
            {
                if (!HillRebuilds.Take()) return;
                Build();
            }
            if (content == null) return;
            float ladder = EconomyEmphasis.Get(Keys[(int)Part.Ladder]);
            bool show = ladder > 0;
            content.SetActive(show); if (!show) return;
            clock = (float)FlowClock.Seconds;   // the flow clock: the walker walks at a frozen year, alike in every capture
            foreach (var e in renderers) EconomyEmphasis.Apply(e.renderer, Keys[(int)e.part]);
            if (walking != null)
            {
                walking.Alpha = ladder;
                underfoot.Look(ladder, 1, Id(Part.Ladder));
                marks.Look(ladder, 1, Id(Part.Ladder));
            }
            foreach (var e in labels)
            {
                bool on = ladder >= .99f;
                e.text.gameObject.SetActive(on); if (!on) continue;
                e.text.transform.rotation = rig.Cam.transform.rotation;
                // a name keeps at least TextPx letters however far the pose stands
                e.text.transform.localScale = Vector3.one * e.size;
                float em = HillWaveLayer.EmPx(rig, e.text.transform);
                if (em > 1e-3f && (em < TextPx || em > MostPx)) e.text.transform.localScale = Vector3.one * (e.size * Mathf.Clamp(em, TextPx, MostPx) / em);
            }
            SetNames(rig, ladder >= .99f, ctx.Labels);
            Walk(rig, ctx.Labels);
        }

        /// <summary>
        /// Wide, every name stands where the ladder's eye set it. Upright the frame is too narrow for that: each name, the
        /// weightiest first, takes the first place about its stone that lies inside the frame's sides, under the heading,
        /// over the key and on no name before it; one that finds none waits until its stone is pointed at, and one that
        /// would show through the tour's card waits too.
        /// </summary>
        void SetNames(CameraRig rig, bool on, LabelSystem blocks)
        {
            bool upright = ScreenLayout.IsPortrait && LandView.PresetId == "ladder";
            Camera cam = rig.Cam;
            float unit = cam.pixelWidth / 1080f, side = 20 * unit, lowest = 560 * unit, highest = cam.pixelHeight;
            RoadName pointed = null;
            if (upright)
            {
                heading ??= new UI.HudBlocks(GraphRoot.Instance);
                highest -= Mathf.Max(heading.HeadingFoot, UI.HudBlocks.Chip.y) + 8 * unit;
                if (PointerInput.Available && !Why.UI.HudKit.PointerOverUi())
                {
                    float near = 45 * unit;
                    foreach (var n in named)
                    {
                        Vector3 s = cam.WorldToScreenPoint(content.transform.TransformPoint(n.Stone));
                        float d = Vector2.Distance(s, PointerInput.Position);
                        if (s.z > 0 && d < near) { near = d; pointed = n; }
                    }
                }
            }
            taken.Clear();
            if (pointed != null) Set(pointed, true);
            foreach (var n in named) if (n != pointed) Set(n, false);

            void Set(RoadName n, bool first)
            {
                bool stands = on, led = true;
                Vector3 end = n.End;
                n.Text.transform.localPosition = n.Home;
                if (on && upright)
                {
                    Vector3 home = cam.WorldToScreenPoint(n.Text.transform.position), stone = cam.WorldToScreenPoint(content.transform.TransformPoint(n.Stone));
                    Vector2 size = (Vector2)n.Plate.transform.lossyScale * rig.PixelsPerUnit(n.Text.transform.position);
                    float up = size.y * .5f + 30 * unit, out_ = size.x * .5f + 30 * unit;
                    stands = false;
                    for (int k = 0; k < 11 && !stands && home.z > 0 && stone.z > 0; k++)
                    {
                        Vector2 c = k == 0 ? (Vector2)home : (Vector2)stone + (k == 1 ? new Vector2(0, up) : k == 2 ? new Vector2(0, up + 80 * unit) :
                            k == 3 ? new Vector2(-out_, 0) : k == 4 ? new Vector2(out_, 0) : k == 5 ? new Vector2(0, -up) : k == 6 ? new Vector2(0, up + 160 * unit) :
                            k == 7 ? new Vector2(-out_, 80 * unit) : k == 8 ? new Vector2(out_, 80 * unit) : k == 9 ? new Vector2(0, -up - 80 * unit) : new Vector2(0, up + 260 * unit));
                        c.x = Mathf.Clamp(c.x, side + size.x * .5f, Mathf.Max(side + size.x * .5f, cam.pixelWidth - side - size.x * .5f));
                        var box = new Rect(c - size * .5f, size);
                        stands = first || box.yMin >= lowest && box.yMax <= highest;
                        for (int i = 0; i < taken.Count && stands; i++) stands = !box.Overlaps(taken[i]);
                        if (!stands) continue;
                        taken.Add(box);
                        // it keeps the place it waits for: the names after it stand where they stand without the card
                        if (!first && blocks.UnderHud(box)) { stands = false; break; }
                        n.Text.transform.position = cam.ScreenToWorldPoint(new Vector3(c.x, c.y, home.z));
                        // the leader comes to the plate's edge, not through the letters to its middle
                        Vector2 off = (Vector2)stone - c;
                        float edge = Mathf.Min(size.x * .5f / Mathf.Max(1e-3f, Mathf.Abs(off.x)), size.y * .5f / Mathf.Max(1e-3f, Mathf.Abs(off.y)));
                        led = edge < 1;
                        end = content.transform.InverseTransformPoint(cam.ScreenToWorldPoint(new Vector3(c.x + off.x * edge, c.y + off.y * edge, home.z)));
                    }
                }
                // the road's last words wait while the walker's face passes behind them: the caption over the head says as much
                if (stands && n.Weight < 0 && walker != null)
                {
                    float tall = HeadTall * walker.transform.localScale.y;
                    Rect face = OnScreen(cam, walker.transform.position + Vector3.up * (tall * .55f), Vector2.one * tall);
                    stands = !OnScreen(cam, n.Plate.transform.position, n.Plate.transform.lossyScale).Overlaps(face);
                }

                n.Words.enabled = n.Plate.enabled = stands;
                n.Leader.gameObject.SetActive(stands && led);
                Vector3 way = end - n.Stone;
                n.Leader.localPosition = n.Stone;
                n.Leader.localRotation = Quaternion.FromToRotation(Vector3.up, way);
                n.Leader.localScale = new Vector3(1, way.magnitude, 1);
            }
        }

        void Walk(CameraRig rig, LabelSystem blocks)
        {
            if (walker == null || path == null) return;
            walking.Tick();
            if (path.Length < 2) return;
            float total = pathLength[pathLength.Length - 1], period = Mathf.Clamp(total / 9f, 10, 22);
            float d = Mathf.Repeat(clock / period, 1.08f) / 1.0f * total;   // a short rest at the end before it repeats
            d = Mathf.Min(d, total);
            int k = Array.BinarySearch(pathLength, d); if (k < 0) k = Mathf.Clamp(~k - 1, 0, path.Length - 2); else k = Mathf.Min(k, path.Length - 2);
            float seg = Mathf.Max(1e-5f, pathLength[k + 1] - pathLength[k]);
            Vector3 at = Vector3.Lerp(path[k], path[k + 1], (d - pathLength[k]) / seg);
            walker.transform.localPosition = at;
            // the head keeps a size one reads however far the pose stands
            float near = Mathf.Max(1, Vector3.Distance(rig.Cam.transform.position, walker.transform.position) / 55f);
            walker.transform.localScale = new Vector3(near, near, near);
            Turn(path[k + 1] - path[k]);
            if (walkerLabel)
            {
                // The caption keeps the size it has from the nearest ladder pose (36 units) however far the walker is: a long
                // life's pose stands three or four times farther, where it shrank to glyphs of two or three pixels. Its foot
                // stays just over the walker's head.
                float grow = Mathf.Max(1, Vector3.Distance(rig.Cam.transform.position, walker.transform.position) / 36f);
                walkerLabel.transform.localPosition = at + Vector3.up * (2.9f * near + .4f * grow);
                walkerLabel.transform.localScale = Vector3.one * (.14f * grow);
                walkerLabel.transform.rotation = rig.Cam.transform.rotation;
                float em = HillWaveLayer.EmPx(rig, walkerLabel.transform);
                if (em > 1e-3f) walkerLabel.transform.localScale *= Mathf.Clamp(em, TextPx, MostPx) / em;
                int record = pathRecord[k];
                var life = PersonFocus.Life;
                if (record != shownRecord && life != null && record >= 0 && record < life.Records.Length)
                {
                    shownRecord = record; var r = life.Records[record];
                    walkerLabel.text = "<b>" + life.Years[record] + "</b> · age " + (int)r.Age + " · income rank " + PersonLife.Pct(r.IncomeRank) +
                        "\nnet worth " + PersonLife.Money(r.Wealth) + (r.InControl ? " · in control" : "");
                    if (walkerPlate) walkerPlate.localScale = PlateSize(walkerLabel);
                }
                bool free = true;
                // upright the caption steps in from the frame's sides, and past "What if?" while it stands as high (the way
                // back is a glide over the 60 px below the button); under the tour's card it would show through
                if (walkerPlate && ScreenLayout.IsPortrait)
                {
                    Vector3 s = rig.Cam.WorldToScreenPoint(walkerLabel.transform.position);
                    float per = rig.PixelsPerUnit(walkerLabel.transform.position), unit = rig.Cam.pixelWidth / 1080f, side = 20 * unit;
                    Vector2 half = (Vector2)walkerPlate.lossyScale * (per * .5f), chip = UI.HudBlocks.Chip + new Vector2(8, 8) * unit;
                    float top = rig.Cam.pixelHeight - s.y - half.y;
                    float left = Mathf.Lerp(side, Mathf.Max(side, chip.x), (chip.y + 60 * unit - top) / (60 * unit));
                    // the frame's right side has the last word: an end cut off says less than a corner under the button
                    float step = Mathf.Min(Mathf.Max(s.x, left + half.x), rig.Cam.pixelWidth - side - half.x) - s.x;
                    if (s.z > 0 && per > 0) walkerLabel.transform.position += rig.Cam.transform.right * (step / per);
                    free = !GraphRoot.Instance.TourActive || !blocks.UnderHud(new Rect(new Vector2(s.x + step, s.y) - half, 2 * half));
                }
                // no name lies on another: the caption keeps quiet while it would cross one of the road's names
                if (walkerPlate)
                {
                    Rect own = OnScreen(rig.Cam, walkerPlate.position, walkerPlate.lossyScale);
                    foreach (var n in named) if (n.Plate.gameObject.activeInHierarchy && n.Plate.enabled && OnScreen(rig.Cam, n.Plate.transform.position, n.Plate.transform.lossyScale).Overlaps(own)) { free = false; break; }
                }
                walkerLabel.enabled = free;
                if (walkerPlate) walkerPlate.GetComponent<Renderer>().enabled = free;
            }
        }

        /// <summary>The place and size of what faces the camera, a plate or the walker's head, as the camera sees them.</summary>
        static Rect OnScreen(Camera cam, Vector3 at, Vector2 size)
        {
            Transform eye = cam.transform; Vector3 v = at - eye.position;
            float depth = Mathf.Max(1e-3f, Vector3.Dot(v, eye.forward));
            size /= depth;
            return new Rect(new Vector2(Vector3.Dot(v, eye.right), Vector3.Dot(v, eye.up)) / depth - size * .5f, size);
        }

        // ------------------------------------------------------------------ build

        void Build()
        {
            Clear();
            snapshot = LandService.Current; land = HillLandscapeLayer.Current; selection = EconomyState.Person;
            var lives = LandService.Model.Lives; var data = LandService.Model.Data;
            var life = PersonLife.Build(lives, data, snapshot.Year, selection);
            PersonFocus.Life = life; PersonFocus.Version++;
            if (life == null) { PersonFocus.Ready = false; HillPresets.RefreshPersonViews(); return; }
            person = life.Person;
            content = new GameObject("The followed person"); content.transform.SetParent(transform, false);
            var now = life.Now; int last = life.Records.Length - 1, industry = life.IndustryAt(last);
            Vector3 place = land.Rung(life.Year + .5, industry, now.IncomeRank, Owner(now), land.CrestZ - 3, 0);
            PersonFocus.Place = place; PersonFocus.Mind = place + Vector3.up * PersonFocus.HeadHigh * .6f;
            // The arena floats over the valley side of the person, a little back in time, clear of the slope.
            Vector3 arena = place + new Vector3(-12, 0, -5); arena.y = Mathf.Max(place.y, land.Ground(arena.x, arena.z)) + 5.5f;
            PersonFocus.Arena = arena;
            Ladder(life, data);
            PersonFocus.Ready = true;
            Register(life, data);
            HillPresets.RefreshPersonViews();
            Debug.Log("[Why] Person " + life.Person + " (" + life.Why + ") " + life.Year + ": " + life.Records.Length + " adult years, " + life.Events.Count +
                " events, industry " + (industry >= 0 ? data.Industries[industry].Id : "none") + ", rank " + PersonLife.Pct(now.IncomeRank) +
                ", strategy " + PrisonersDilemma.Name(life.Traits.Strategy) + "; drives and placements are model assumptions.");
        }

        static bool Owner(PersonYear r) => r.SelfEmployed && r.IncomeRank > .6f;

        // ------------------------------------------------------------------ the ladder

        void Ladder(PersonLife life, Data.EconomyData data)
        {
            int n = life.Records.Length; if (n == 0) return;
            var walk = new List<Vector3>(); var records = new List<int>(); var road = new Cut { Fill = .45f };
            Vector3 Point(int k, float rank)
            {
                var r = life.Records[k]; int ind = life.IndustryAt(k);
                float z = Mathf.Min(HillLandscape.Z(life.Years[k] + .5), land.CrestZ - .6f);
                if (k == n - 1) z = land.CrestZ - 3;
                return land.Rung(life.Years[k] + .5, ind, rank, Owner(r) && rank == r.IncomeRank, z, .8f);
            }
            Quaternion look = Quaternion.Euler(PersonFocus.LadderPitch, PersonFocus.LadderYaw, 0);
            strand.Face = Vector3.up - look * Vector3.forward;
            float parent = life.Traits?.ParentRank ?? .5f;
            Vector3[] at = new Vector3[n];
            for (int k = 0; k < n; k++) at[k] = Point(k, life.Records[k].IncomeRank);
            float cut = Mathf.Max(.05f, LandService.Model.Lives.ControlThreshold);
            strand.Clear();
            for (int k = 0; k < n; k++)
            {
                var r = life.Records[k];
                float gold = r.InControl ? 1 : Mathf.Clamp01((r.Agency - .3f) / Mathf.Max(.05f, cut - .3f)) * .45f;
                Color c = Color.Lerp(Blue.linear, Gold.linear, gold); float width = 1.3f + Mathf.Log10(1 + Math.Max(0, r.Wealth)) * .22f;
                if (k > 0)
                {
                    // Between years the road follows the ground; a move to another hill arcs over it.
                    bool jump = life.IndustryAt(k) != life.IndustryAt(k - 1);
                    for (int s = 1; s < 6; s++)
                    {
                        float t = s / 6f; Vector3 p = Vector3.Lerp(at[k - 1], at[k], t);
                        p.y = Mathf.Max(p.y, land.Ground(p.x, p.z) + .8f) + (jump ? Mathf.Sin(t * Mathf.PI) * (2 + Vector3.Distance(at[k - 1], at[k]) * .12f) : 0);
                        strand.Add(p, width, c); walk.Add(p); records.Add(k - 1);
                    }
                }
                strand.Add(at[k], width, c); walk.Add(at[k]); records.Add(k);
            }
            strand.Lay(road);
            strand.Clear();
            Vector3 before = default;
            for (int k = 0; k < n; k++)
            {
                Vector3 to = Point(k, parent);
                // the rail lies over the ground between two hills too, never through it
                for (int s = 1; k > 0 && s < 6; s++)
                {
                    Vector3 p = Vector3.Lerp(before, to, s / 6f);
                    p.y = Mathf.Max(p.y, land.Ground(p.x, p.z) + .8f);
                    strand.Add(p, .7f, White.linear);
                }
                strand.Add(to, .7f, White.linear); before = to;
            }
            strand.Lay(road);
            // Events: a stone on the road for each; those that weigh most are named, on plates, each with a thin leader.
            var weighty = new List<int>(life.Events.Count);
            for (int i = 0; i < life.Events.Count; i++) weighty.Add(i);
            weighty.Sort((a, b) => { int w = Weight(life.Events[a].Kind).CompareTo(Weight(life.Events[b].Kind)); return w != 0 ? w : a.CompareTo(b); });
            if (weighty.Count > NamedEvents) weighty.RemoveRange(NamedEvents, weighty.Count - NamedEvents);
            var frameOf = Fit(walk, at, parent, Point);
            var placed = new List<(float x, float y, float halfX, float halfY)>();
            var now = life.Now;
            Name("<b>" + life.Year + "</b> · income rank " + PersonLife.Pct(now.IncomeRank) + " · net worth " + PersonLife.Money(now.Wealth) +
                  "\nparents' earnings rank " + PersonLife.Pct(parent) + " (white rail)", at[n - 1], 6.5f, White, frameOf, placed,
                  WithAlpha(White, .5f), 2, -1);
            for (int i = 0; i < life.Events.Count; i++)
            {
                var ev = life.Events[i]; Vector3 p = at[ev.Index]; Color c = EventColor(ev.Kind);
                road.Stone(p + Vector3.up * .8f, weighty.Contains(i) ? 1.7f : 1, c.linear);
                if (!weighty.Contains(i)) continue;
                // the named events of one year share one plate, in the colour of the first that stands there
                bool told = false;
                for (int j = 0; j < i; j++) told |= life.Events[j].Year == ev.Year && weighty.Contains(j);
                if (told) continue;
                string text = ev.Year + " · " + ev.Text;
                for (int j = i + 1, line = text.Length; j < life.Events.Count; j++)
                {
                    if (life.Events[j].Year != ev.Year || !weighty.Contains(j)) continue;
                    // (a long plate breaks: at the edge of an upright frame one line of three events runs out of it)
                    string more = life.Events[j].Text;
                    bool full = line + 3 + more.Length > 30;
                    text += (full ? "\n" : " · ") + more;
                    line = full ? more.Length : line + 3 + more.Length;
                }
                Name(text, p, 4, Color.Lerp(c, Color.white, .35f), frameOf, placed, WithAlpha(c, .8f), 3.5f, Weight(ev.Kind));
            }
            // (a stable order: of two names that weigh the same, the earlier stands first)
            for (int i = 1; i < this.named.Count; i++)
                for (int j = i; j > 0 && this.named[j - 1].Weight > this.named[j].Weight; j--)
                    (this.named[j - 1], this.named[j]) = (this.named[j], this.named[j - 1]);
            marks = new CutPiece(content.transform, "Ladder road");
            owned.Add(marks.Mesh);
            road.Into(marks.Mesh, 600);
            path = walk.ToArray(); pathRecord = records.ToArray(); pathLength = new float[path.Length];
            for (int k = 1; k < path.Length; k++) pathLength[k] = pathLength[k - 1] + Vector3.Distance(path[k - 1], path[k]);
            walker = new GameObject("Ladder walker");
            walker.transform.SetParent(content.transform, false);
            walker.transform.localPosition = path[0];
            HeadShape shape = HeadShapes.Get(HeadShapes.Anyone);
            walkingSize = HeadTall / (shape.Top - shape.Foot);
            walking = new Head(walker.transform, HeadShapes.Anyone, PeoplesData.Blue, 3300, "Ladder walker") { Run = .6f, MindBright = .6f };
            walking.Shown = true;
            walkingYaw = float.NaN;
            // (a life of one year has nowhere to go yet)
            Turn(path.Length > 1 ? path[1] - path[0] : Vector3.zero);
            underfoot = new CutPiece(walker.transform, "Ring underfoot");
            owned.Add(underfoot.Mesh);
            var ring = new Cut();
            ring.Ring(Vector3.zero, .7f, .95f, 10, 0, Mathf.PI * 2, .08f, .08f, new Color(.12f, .24f, .50f));
            ring.Into(underfoot.Mesh, 4);
            // drawn after the road (queue 3296), on a dark plate (sized to each year's text in Walk), so the road it stands
            // over at the crest does not eat its letters
            walkerLabel = Raised(Label("", path[0], .14f, White)); walkerPlate = Plate(walkerLabel); shownRecord = -1;
            // the caption's size is the walk's own (Walk)
            labels.RemoveAt(labels.Count - 1);
        }

        /// <summary>The ladder view's eye: from <see cref="PersonFocus.LadderYaw"/> and <see cref="PersonFocus.LadderPitch"/>,
        /// aimed at the middle of what the life covers as seen from there, far enough that all of it stands between the
        /// title and the bar (<see cref="PersonFocus"/>'s ladder fields).</summary>
        (Vector3 eye, Quaternion look) Fit(List<Vector3> walk, Vector3[] at, float parent, Func<int, float, Vector3> point)
        {
            var all = new List<Vector3>(walk);
            for (int k = 0; k < at.Length; k++) { all.Add(point(k, parent)); all.Add(at[k] + Vector3.up * 7); }
            Quaternion look = Quaternion.Euler(PersonFocus.LadderPitch, PersonFocus.LadderYaw, 0);
            Vector3 across = look * Vector3.right, up = look * Vector3.up, ahead = look * Vector3.forward, from = all[0];
            Vector2 lo = Vector2.positiveInfinity, hi = Vector2.negativeInfinity;
            foreach (var p in all)
            {
                var q = new Vector2(Vector3.Dot(p - from, across), Vector3.Dot(p - from, up));
                lo = Vector2.Min(lo, q); hi = Vector2.Max(hi, q);
            }
            Vector3 middle = from + across * ((lo.x + hi.x) * .5f) + up * ((lo.y + hi.y) * .5f);
            float tall = Mathf.Tan(CameraRig.FieldOfView * .5f * Mathf.Deg2Rad), wide = tall * 16 / 9;
            float distance = 36;
            foreach (var p in all)
            {
                Vector3 v = p - middle;
                float near = Vector3.Dot(v, ahead);
                distance = Mathf.Max(distance, Mathf.Abs(Vector3.Dot(v, across)) / (wide * .72f) - near, Mathf.Abs(Vector3.Dot(v, up)) / (tall * .6f) - near);
            }
            PersonFocus.LadderCenter = middle;
            PersonFocus.LadderDistance = distance;
            PersonFocus.LadderWidth = (hi.x - lo.x) * 1.15f;
            return (middle - ahead * distance, look);
        }

        /// <summary>A name on a plate <paramref name="high"/> over a place of the road, raised further until it clears, as the
        /// ladder's eye sees it, every name placed before it, with a thin leader from the place (one segment a unit long,
        /// stretched to where the name stands).</summary>
        void Name(string text, Vector3 over, float high, Color color, (Vector3 eye, Quaternion look) from,
            List<(float x, float y, float halfX, float halfY)> placed, Color thread, float width, int weight)
        {
            var t = namePlates.Raise(Label(text, over + Vector3.up * high, .5f, color));
            Renderer plate = namePlates.AttachPlate(t, AddMesh).GetComponent<Renderer>();
            Vector3 across = from.look * Vector3.right, up = from.look * Vector3.up, ahead = from.look * Vector3.forward;
            Vector3 v = t.transform.localPosition - from.eye; float depth = Mathf.Max(1, Vector3.Dot(v, ahead));
            // the letters as large as they will be drawn from there (TextPx of 1080 lines)
            float em = TextPx / 1080f * 2 * Mathf.Tan(CameraRig.FieldOfView * .5f * Mathf.Deg2Rad) * depth;
            Vector3 half = PlateSize(t) * (Mathf.Max(.5f, em / 2.4f) * .5f / depth);
            float x = Vector3.Dot(v, across) / depth, start = Vector3.Dot(v, up) / depth, y = start;
            for (bool moved = true; moved;)
            {
                moved = false;
                foreach (var q in placed)
                    if (Mathf.Abs(x - q.x) < half.x + q.halfX && Mathf.Abs(y - q.y) < (half.y + q.halfY) * .999f) { y = q.y + half.y + q.halfY; moved = true; }
            }
            placed.Add((x, y, half.x, half.y * 1.15f));   // (and a little air: the upright eye stands farther than this one)
            Vector3 stands = t.transform.localPosition + up * ((y - start) * depth);
            t.transform.localPosition = Vector3.Lerp(from.eye, stands, Near);
            t.transform.localScale *= Near;
            labels[labels.Count - 1] = (t, labels[labels.Count - 1].size * Near);
            var line = new LineMeshBuilder();
            line.AddSegment(Vector3.zero, Vector3.up, thread, width, 0, Id(Part.Ladder), 1);
            named.Add(new RoadName
            {
                Text = t, Words = t.GetComponent<Renderer>(), Plate = plate, Stone = over, Home = t.transform.localPosition, End = stands,
                Leader = Lines(line, Part.Ladder, "Ladder leader"), Weight = weight
            });
        }

        static int Weight(PersonLife.Kind k)
        {
            switch (k)
            {
                case PersonLife.Kind.Control: return 0;
                case PersonLife.Kind.Inherited: case PersonLife.Kind.Business: case PersonLife.Kind.Discharged: return 1;
                case PersonLife.Kind.Home: case PersonLife.Kind.JobLost: case PersonLife.Kind.DebtPeak: return 2;
                case PersonLife.Kind.Married: case PersonLife.Kind.MarriageEnded: return 3;
                case PersonLife.Kind.Child: return 4;
                default: return 5;
            }
        }

        /// <summary>The walker's head looks where it goes, three quarters to whoever looks from the ladder's pose.</summary>
        void Turn(Vector3 going)
        {
            Quaternion view = Quaternion.Euler(0, PersonFocus.LadderYaw, 0);
            Vector3 right = view * Vector3.right, ahead = view * Vector3.forward;
            Vector3 faces = right * (Vector3.Dot(going, right) < 0 ? -.85f : .85f) - ahead * .55f;
            float yaw = Mathf.Atan2(faces.x, faces.z) * Mathf.Rad2Deg;
            if (yaw == walkingYaw) return;
            walkingYaw = yaw;
            walking.Place(Vector3.up * (.15f - walking.Shape.Foot * walkingSize), Quaternion.Euler(0, yaw, 0), walkingSize);
        }

        static Color EventColor(PersonLife.Kind k)
        {
            switch (k)
            {
                case PersonLife.Kind.Control: case PersonLife.Kind.Inherited: case PersonLife.Kind.Business: case PersonLife.Kind.Home: return Gold;
                case PersonLife.Kind.DebtPeak: case PersonLife.Kind.Discharged: case PersonLife.Kind.JobLost: return Ice;
                case PersonLife.Kind.Married: case PersonLife.Kind.Child: case PersonLife.Kind.MarriageEnded: return Rose;
                default: return Blue;
            }
        }

        // ------------------------------------------------------------------ anchors

        void Register(PersonLife life, Data.EconomyData data)
        {
            var now = life.Now; double ya = DeepTime.NowYear - life.Year;
            void Put(string key, string label, string blurb, Vector3 local) => Anchors.Register(new Anchor
            {
                Key = key, Label = label, Blurb = blurb, Level = GraphLevel.Humans, YearsAgo = ya, EndYearsAgo = ya, Tier = 1, Fixed = frame.World(local)
            });
            // each label carries its year, so the tour's pointer does not add a deep-time "22 months ago" to it
            Put("atom:person", "Synthetic person #" + life.Person, "A synthetic person (" + life.Why + ") at age " + (int)now.Age + " on the hillside: household income rank " + PersonLife.Pct(now.IncomeRank) + ".", PersonFocus.Place + Vector3.down * 1.2f);
            Put("atom:mind", "The mind · " + life.Year, "Five wants and five fears, weighed with reason (" + PersonLife.Pct(now.Reason) + "); fear is " + PersonLife.Pct(now.FearShare) + " of the motive.", PersonFocus.Mind);
            Put("ladder:path", "The ladder · " + life.Years[0] + "-" + life.Year, life.Records.Length + " adult years across the wave, " + life.Events.Count + " events.", PersonFocus.LadderCenter);
            // the dilemma view moves this to a free place of its own picture, and the tour keeps the anchor it found: made once
            if (!Anchors.TryGet("dilemma:arena", out _))
                Put("dilemma:arena", "Tit for tat · " + life.Year, "Repeated encounters with five counterparts.", PersonFocus.Arena);
        }

        // ------------------------------------------------------------------ plumbing

        /// <summary>A mesh of lines, blended: where threads meet at the person, the top one's hue shows instead of a sum
        /// turning white.</summary>
        Transform Lines(LineMeshBuilder b, Part part, string name)
        {
            Mesh mesh = b.ToMesh(name); owned.Add(mesh);
            // after the road (queue 3290), so a leader is not cut where it crosses the plates
            Material material = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, 3292)); owned.Add(material);
            var r = AddMesh(name, mesh, material); r.transform.SetParent(content.transform, false);
            renderers.Add((r, part));
            return r.transform;
        }

        TextMeshPro Label(string text, Vector3 at, float size, Color color)
        {
            var go = new GameObject("Person label"); go.transform.SetParent(content.transform, false); go.transform.localPosition = at;
            var t = go.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = 24; t.alignment = TextAlignmentOptions.Center;
            t.color = color; t.textWrappingMode = TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(40, 8);
            go.transform.localScale = Vector3.one * size; labels.Add((t, size)); return t;
        }

        TextMeshPro Raised(TextMeshPro t) => plates.Raise(t);

        Transform Plate(TextMeshPro t) => plates.AttachPlate(t, AddMesh);

        static Vector3 PlateSize(TextMeshPro t) => WorldLabelPlates.PlateSize(t);

        static Color WithAlpha(Color c, float a) => c.WithAlpha(a);

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            plates.Clear(); namePlates.Clear();
            owned.Clear(); renderers.Clear(); labels.Clear(); named.Clear(); content = null; walker = null; walking = null; underfoot = marks = null; walkerLabel = null; path = null;
            walkerPlate = null;
        }

        void OnDestroy() { Clear(); PersonFocus.Life = null; PersonFocus.Ready = false; }
    }
}
