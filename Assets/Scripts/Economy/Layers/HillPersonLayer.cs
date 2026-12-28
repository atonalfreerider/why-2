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
        /// <summary>The person's place on the hillside, the mind in the head that stands on it, the arena beside it, the ladder's center and span.</summary>
        public static Vector3 Place { get; internal set; } = new Vector3(80, 20, 0);
        public static Vector3 Mind { get; internal set; } = new Vector3(80, 28, 0);
        public static Vector3 Arena { get; internal set; } = new Vector3(70, 26, 0);
        public static Vector3 LadderCenter { get; internal set; } = new Vector3(60, 12, 0);
        public static float LadderSpan { get; internal set; } = 90;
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
    /// the household's hill at the rung of the year's income rank, as a line turning from labor blue to capital gold as
    /// agency rises (gold when in control); jumps between hills arc over the ground; markers name the life's events;
    /// a faint ghost runs at the parent's earnings rank; a walker repeats the life in a loop.</para>
    /// Synthetic people (one line = 100,000 people); motives and placements are model assumptions. Every mark is drawn at
    /// intensity 1 and blended (<see cref="Glow"/>), so the hues that code labor and control stay true.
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
        /// <summary>The marks' intensity: the bloom starts above 1 and is kept for the pointer's highlight; brighter, the
        /// ladder's path blooms to the ghost's white and loses its blue-to-gold.</summary>
        const float Glow = 1;
        /// <summary>How far a flow's pulse brightens a line (1 = the shader's fourfold): a sheen, under the bloom.</summary>
        const float Pulse = .2f;
        static readonly Color Gold = new Color(1, .70f, .20f), Blue = new Color(.36f, .70f, 1), Steel = new Color(.55f, .66f, .80f),
            White = new Color(1, .96f, .9f), Rose = new Color(1, .25f, .50f), Ice = new Color(.45f, .82f, 1);
        readonly List<(Renderer renderer, Part part)> renderers = new List<(Renderer, Part)>();
        readonly List<(TextMeshPro text, Part part)> labels = new List<(TextMeshPro, Part)>();
        readonly List<UnityEngine.Object> owned = new List<UnityEngine.Object>();
        LandSnapshot snapshot; HillLandscape land; GameObject content; LandFrame frame;
        GameObject walker;
        Head walking;
        CutPiece underfoot, marks;
        float walkingSize, walkingYaw = float.NaN; TextMeshPro walkerLabel;
        readonly WorldLabelPlates plates = new WorldLabelPlates("Person plate", .9f);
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
                e.text.gameObject.SetActive(on); if (on) e.text.transform.rotation = rig.Cam.transform.rotation;
            }
            Walk(rig);
        }

        void Walk(CameraRig rig)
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
                int record = pathRecord[k];
                var life = PersonFocus.Life;
                if (record != shownRecord && life != null && record >= 0 && record < life.Records.Length)
                {
                    shownRecord = record; var r = life.Records[record];
                    walkerLabel.text = "<b>" + life.Years[record] + "</b> · age " + (int)r.Age + " · income rank " + PersonLife.Pct(r.IncomeRank) +
                        "\nnet worth " + PersonLife.Money(r.Wealth) + (r.InControl ? " · in control" : "");
                    if (walkerPlate) walkerPlate.localScale = PlateSize(walkerLabel);
                }
            }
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
            var points = new List<LinePoint>(); var walk = new List<Vector3>(); var records = new List<int>();
            var ghost = new List<LinePoint>(); var b = new LineMeshBuilder(); var stones = new Cut();
            Vector3 Point(int k, float rank)
            {
                var r = life.Records[k]; int ind = life.IndustryAt(k);
                float z = Mathf.Min(HillLandscape.Z(life.Years[k] + .5), land.CrestZ - .6f);
                if (k == n - 1) z = land.CrestZ - 3;
                return land.Rung(life.Years[k] + .5, ind, rank, Owner(r) && rank == r.IncomeRank, z, .35f);
            }
            float parent = life.Traits?.ParentRank ?? .5f;
            Vector3[] at = new Vector3[n];
            for (int k = 0; k < n; k++) at[k] = Point(k, life.Records[k].IncomeRank);
            float cut = Mathf.Max(.05f, LandService.Model.Lives.ControlThreshold);
            for (int k = 0; k < n; k++)
            {
                var r = life.Records[k];
                float gold = r.InControl ? 1 : Mathf.Clamp01((r.Agency - .3f) / Mathf.Max(.05f, cut - .3f)) * .45f;
                Color c = Color.Lerp(Blue, Gold, gold); float width = 2.6f + Mathf.Log10(1 + Math.Max(0, r.Wealth)) * .35f;
                if (k > 0)
                {
                    // Between years the line follows the ground; a move to another hill arcs over it.
                    bool jump = life.IndustryAt(k) != life.IndustryAt(k - 1);
                    for (int s = 1; s < 6; s++)
                    {
                        float t = s / 6f; Vector3 p = Vector3.Lerp(at[k - 1], at[k], t);
                        p.y = Mathf.Max(p.y, land.Ground(p.x, p.z) + .35f) + (jump ? Mathf.Sin(t * Mathf.PI) * (2 + Vector3.Distance(at[k - 1], at[k]) * .12f) : 0);
                        points.Add(new LinePoint(p, c, width, .05f, Glow)); walk.Add(p); records.Add(k - 1);
                    }
                }
                points.Add(new LinePoint(at[k], c, width, .05f, Glow)); walk.Add(at[k]); records.Add(k);
                Vector3 g = Point(k, parent); ghost.Add(new LinePoint(g, WithAlpha(White, .28f), 1.3f, .02f, Glow));
            }
            b.AddFlowPath(points, Id(Part.Ladder), .5f);
            if (ghost.Count > 1) b.AddPolyline(ghost, Id(Part.Ladder));
            // Events: a mark and a short label (alternating heights so neighbors do not collide).
            int e = 0;
            foreach (var ev in life.Events)
            {
                Vector3 p = at[ev.Index]; float h = 2.2f + (e++ % 3) * 1.3f; Color c = EventColor(ev.Kind);
                b.AddSegment(p, p + Vector3.up * h, WithAlpha(c, .7f), 1.4f, .02f, Id(Part.Ladder), Glow);
                stones.Stone(p + Vector3.up * .1f, .42f, new Color(c.r, c.g, c.b).linear * .55f);
                Label(ev.Year + " · " + ev.Text, p + Vector3.up * (h + .45f), .13f, Color.Lerp(c, Color.white, .3f), Part.Ladder);
            }
            var now = life.Now;
            Label("<b>" + life.Year + "</b> · income rank " + PersonLife.Pct(now.IncomeRank) + " · net worth " + PersonLife.Money(now.Wealth) +
                  "\nparents' earnings rank " + PersonLife.Pct(parent) + " (white ghost)", at[n - 1] + new Vector3(0, 6.5f, 2), .15f, White, Part.Ladder);
            Label("THE LADDER · synthetic person #" + life.Person + " (" + life.Why + ")\nheight = rung of household income on the household's hill · blue labor, gold in control",
                at[0] + new Vector3(0, 8, -2), .16f, White, Part.Ladder);
            Lines(b, Part.Ladder, true, "Ladder path");
            marks = new CutPiece(content.transform, "Ladder marks");
            owned.Add(marks.Mesh);
            stones.Into(marks.Mesh, 600);
            path = walk.ToArray(); pathRecord = records.ToArray(); pathLength = new float[path.Length];
            for (int k = 1; k < path.Length; k++) pathLength[k] = pathLength[k - 1] + Vector3.Distance(path[k - 1], path[k]);
            walker = new GameObject("Ladder walker");
            walker.transform.SetParent(content.transform, false);
            walker.transform.localPosition = path[0];
            HeadShape shape = HeadShapes.Get(HeadShapes.Anyone);
            walkingSize = 2.3f / (shape.Top - shape.Foot);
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
            // drawn after every line of the view (queue 3252): the path, the hills' outlines, the wave's ribs and the gold lines
            // it walks across pass under the caption instead of hatching it; on a dark plate (sized to each year's text in Walk),
            // so the near-white path it stands over at the crest does not eat its near-white letters
            walkerLabel = Raised(Label("", path[0], .14f, White, Part.Ladder)); walkerPlate = Plate(walkerLabel); shownRecord = -1;
            Vector3 lo = path[0], hi = path[0]; foreach (var p in path) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
            PersonFocus.LadderCenter = (lo + hi) * .5f; PersonFocus.LadderSpan = Mathf.Max(30, (hi - lo).magnitude);
        }

        /// <summary>The walker's head looks where it goes, three quarters to whoever looks from the ladder's pose.</summary>
        void Turn(Vector3 going)
        {
            float view = (ViewPresets.Get("ladder") ?? HillPresets.Person("ladder")).Pose().Yaw - EconomyStage.Land().Yaw;
            Vector3 right = Quaternion.Euler(0, view, 0) * Vector3.right, ahead = Quaternion.Euler(0, view, 0) * Vector3.forward;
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
        MeshRenderer Lines(LineMeshBuilder b, Part part, bool flow, string name)
        {
            Mesh mesh = b.ToMesh(name); owned.Add(mesh);
            Material material = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1, 3220, false, 0, flow ? Pulse : 0)); owned.Add(material);
            if (flow) { material.SetFloat("_FlowFreq", 1.6f); material.SetFloat("_FlowSpeed", .5f); }
            var r = AddMesh(name, mesh, material); r.transform.SetParent(content.transform, false);
            renderers.Add((r, part)); return r;
        }

        TextMeshPro Label(string text, Vector3 at, float size, Color color, Part part)
        {
            var go = new GameObject("Person label"); go.transform.SetParent(content.transform, false); go.transform.localPosition = at;
            var t = go.AddComponent<TextMeshPro>(); t.text = text; t.fontSize = 24; t.alignment = TextAlignmentOptions.Center;
            t.color = color; t.textWrappingMode = TextWrappingModes.NoWrap; t.rectTransform.sizeDelta = new Vector2(40, 8);
            go.transform.localScale = Vector3.one * size; labels.Add((t, part)); return t;
        }

        TextMeshPro Raised(TextMeshPro t) => plates.Raise(t);

        Transform Plate(TextMeshPro t) => plates.AttachPlate(t, AddMesh);

        static Vector3 PlateSize(TextMeshPro t) => WorldLabelPlates.PlateSize(t);

        static Color WithAlpha(Color c, float a) => c.WithAlpha(a);

        void Clear()
        {
            foreach (var o in owned) if (o) Destroy(o);
            if (content) Destroy(content);
            plates.Clear();
            owned.Clear(); renderers.Clear(); labels.Clear(); content = null; walker = null; walking = null; underfoot = marks = null; walkerLabel = null; path = null;
            walkerPlate = null;
        }

        void OnDestroy() { Clear(); PersonFocus.Life = null; PersonFocus.Ready = false; }
    }
}
