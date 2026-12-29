using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace Why
{
    /// <summary>
    /// The human family, the last nine million years: our line leaves the apes' and climbs as its brain grows, from the height of
    /// life to the height of humans, turning from green to blue where our species begins. The other upright apes split off it,
    /// each living as long as its fossils say and ending in an ember; at a few of them its head stands, all at one scale, looking the
    /// way time runs, the mind in it at its true volume.
    /// </summary>
    public sealed class HomininLayer : GraphLayer
    {
        /// <summary>World units a metre of head takes, one scale for all; heads are drawn larger than the bodies they stand for were.</summary>
        const float MetresToWorld = 2.6f;

        /// <summary>A tall screen's heads stand closer together, and are drawn this much smaller.</summary>
        const float TallScale = 0.62f;

        /// <summary>World units a unit of the hearth and the hand axe takes.</summary>
        const float ThingSize = 0.80f;

        /// <summary>How far a head turns from the side toward the viewer, degrees.</summary>
        const float Toward = 24f;

        /// <summary>The view's log offset: points spread evenly in ln(years + this) are even on screen.</summary>
        const double Lens = 2e5;

        const double SplitYearsAgo = 7.4e6, WindowOld = 6e7;

        /// <summary>The names of the lesser known species join in from this close.</summary>
        const float CloseDistance = 5.2f;

        /// <summary>Events of our own line.</summary>
        static readonly string[] OnOurLine = { "first_hominins", "first_stone_tools", "homo_erectus", "control_of_fire", "homo_sapiens" };

        /// <summary>The second place of a line's name, under the line's end.</summary>
        static readonly Vector2[] Below = { new Vector2(3, -15) };

        /// <summary>The places of a head's name over its crown (px at 1080p): where the others' stands, then a little aside and higher.</summary>
        static readonly Vector2[] OverCrown = { new Vector2(0, 15), new Vector2(-24, 15), new Vector2(0, 27), new Vector2(-24, 27), new Vector2(-44, 27), new Vector2(-54, 42), new Vector2(0, 42) };

        static readonly Color GreenText = new Color(0.82f, 0.97f, 0.84f), OurText = new Color(0.94f, 0.97f, 1f), DimGreenText = new Color(0.62f, 0.80f, 0.65f);

        readonly Undimming undimming = new Undimming();
        readonly ViewOpening opening = new ViewOpening("hominins");
        readonly LineMeshBuilder lines = new LineMeshBuilder(4096), soft = new LineMeshBuilder(1024);
        readonly LightMesh embers = new LightMesh();
        readonly List<LabelSpec> labels = new List<LabelSpec>(), lineNames = new List<LabelSpec>(), closeLabels = new List<LabelSpec>();
        readonly List<Kin> walkers = new List<Kin>();

        /// <summary>Names that stand elsewhere on a tall screen: there, and here.</summary>
        readonly List<(LabelSpec name, Vector2 tall, TextAlignmentOptions tallAlign, Vector2 wide, TextAlignmentOptions wideAlign)> tallPlaces =
            new List<(LabelSpec, Vector2, TextAlignmentOptions, Vector2, TextAlignmentOptions)>();
        readonly HomininStones things = new HomininStones();
        readonly EventPlaces events = new EventPlaces();
        PeoplesData data;
        Material lineMat, softMat;
        MeshRenderer lineRenderer, softRenderer;
        Rect[] stands;

        /// <summary>The hand axe and the hearth: where each stands, its name (at its top) and its width for its height.</summary>
        readonly List<(Vector3 at, LabelSpec name, float wide)> stones = new List<(Vector3 at, LabelSpec name, float wide)>();

        /// <summary>Points along the splinters' lines and whether a line joins each to the one before it: in the data, in the world and on screen.</summary>
        readonly List<(Vector3 at, bool joined, bool ours)> way = new List<(Vector3, bool, bool)>(512);
        Vector3[] wayWorld;
        Vector2[] wayScreen;
        int seen, warped = -1;
        bool shown, wordsShown, closeShown, linesNamed, phone, tall;

        /// <summary>A head on its line.</summary>
        sealed class Kin
        {
            public string Species, Id;
            public bool Ours, Small;
            public Head Head;
            public int Highlight;
            public Vector3 Data, Wide, Tall;
            public LabelSpec Name, Volume;

            /// <summary>Where the brain's size is written: beside the vault, on the side the face turns from; over the name; before the face.</summary>
            public Vector3 Behind, Top, Before;
        }

        public override int Order => 42;
        public override IEnumerable<string> RequiredTexts => new[] { PeoplesData.Resource };

        void Awake() => phone = SystemInfo.deviceType == DeviceType.Handheld;

        // ------------------------------------------------------------------ laying out

        public override void Prepare(GraphContext ctx)
        {
            data = PeoplesData.Parse(ctx.Text(PeoplesData.Resource));
            if (data == null) return;
            Trunk();
            for (int i = 0; i < data.species.Length; i++) Add(data.species[i], PeoplesData.IdBase + 1 + i);
            for (int i = 0; i < data.marks.Length; i++)
            {
                PeoplesData.Mark m = data.marks[i];
                if (m.on != "trunk") continue;
                Vector3 at = At(m.at, data.TrunkHeight(m.at), 0);
                // (made by a mind: blue)
                LabelSpec name = things.Add(m, at, (m.id == "hearth" ? 0.44f : 0.36f) * ThingSize, PeoplesData.Blue, PeoplesData.MarkIdBase + i);
                // the flame stands higher than the stone: its name over the tips of it; the stone's beside it, clear of the face before it
                if (m.id == "hearth") name.PixelOffset += new Vector2(0, 14);
                else
                {
                    name.PixelOffset = new Vector2(12, -3);
                    name.Align = TextAlignmentOptions.Left;
                }

                labels.Add(name);
                stones.Add((at, name, m.id == "hearth" ? 1.2f : 0.6f));
                // where heads stand close, it goes under our line, clear of them
                tallPlaces.Add((name, m.id == "hearth" ? new Vector2(27, -74) : new Vector2(34, -57), TextAlignmentOptions.Left, name.PixelOffset, name.Align));
            }

            foreach (LabelSpec l in labels) ctx.Labels.Add(l);
            foreach (LabelSpec l in lineNames) ctx.Labels.Add(l);
            foreach (LabelSpec l in closeLabels) ctx.Labels.Add(l);
        }

        /// <summary>Our line, and the level one it leaves: the apes that stayed apes.</summary>
        void Trunk()
        {
            var level = new List<LinePoint>();
            foreach (double ya in Steps(SplitYearsAgo, 0, 60))
            {
                Vector3 p = At(ya, GraphStyle.LifeY, 0);
                if (level.Count % 4 == 0) way.Add((p, level.Count > 0, false));
                level.Add(new LinePoint(p, Fade(PeoplesData.Green, 0.42f), 1.8f, 0, 0.7f));
            }

            lines.AddPolyline(level, PeoplesData.IdBase, 1);
            labels.Add(Text("Chimpanzees and bonobos", At(8.6e5, GraphStyle.LifeY, 0), new Vector2(0, 11), TextAlignmentOptions.Left, 14, 5, DimGreenText));

            var core = new List<LinePoint>();
            foreach (double ya in Steps(WindowOld, 0, 320))
            {
                Vector3 p = At(ya, data.TrunkHeight(ya), 0);
                if (core.Count % 8 == 0) way.Add((p, core.Count > 0, true));
                Color c = PeoplesData.TierColor(ya);
                core.Add(new LinePoint(p, Fade(Color.Lerp(c, Color.white, 0.10f), 1), 4.6f, 0, 1.3f));
            }

            lines.AddPolyline(core, PeoplesData.IdBase, 1);
            foreach ((float px, float alpha) in Halo.Bands(38, 0.30f, phone ? 5 : 11))
            {
                var ring = new List<LinePoint>(core.Count);
                foreach (LinePoint p in core) ring.Add(new LinePoint(p.Data, Fade(PeoplesData.TierColor(DeepTime.YearsAgo(p.Data.x)), alpha), px, 0, 0.9f));
                soft.AddPolyline(ring, PeoplesData.IdBase);
            }
        }

        void Add(PeoplesData.Species s, int id)
        {
            bool ours = s.id == "sapiens";
            Vector3 end = ours ? At(0, data.TrunkHeight(0), 0) : Splinter(s, id);
            Anchors.Register(new Anchor
            {
                Key = "hominin:" + s.id, Label = s.latin, Blurb = string.IsNullOrEmpty(s.debated) ? s.blurb : s.blurb + " " + s.debated,
                Level = ours ? GraphLevel.Humans : GraphLevel.Life, YearsAgo = s.start, EndYearsAgo = s.end, Y = end.y, Rho = end.z, Ids = IdRange.Single(id), Tier = 2
            });

            if (s.HasBody)
            {
                Vector3 at = s.on > 0 ? At(s.stands, data.TrunkHeight(s.stands), 0) : At(s.stands, end.y, end.z);
                // the name over the head, the brain's size beside the vault, where the head turns its back
                LabelSpec name = Text(s.name, at, new Vector2(0, 15), TextAlignmentOptions.Center, ours ? 18.5f : 16.5f, 9, ours ? OurText : GreenText),
                    volume = Text(Litres(s, ours), at, new Vector2(-6, -2), TextAlignmentOptions.Right, 14.5f, 8, GraphStyle.TextDim);
                name.Fixed = volume.Fixed = true;
                volume.With = name; // a size does not stand alone, without whose it is
                Sign(name, s, id, labels);
                Sign(volume, s, id, labels);
                // over its crown the splinters run: the name stands above them, to the left of where they rise; beside another one two of them end
                if (s.id == "habilis") name.PixelOffset = new Vector2(-44, 42);
                if (s.id == "erectus") name.PixelOffset = new Vector2(14, 15);
                // on a tall screen the last two stand side by side at the frame's edge, and lines rise over the first of Homo
                float right = ours ? 34 : s.id == "neanderthal" ? 22 : s.id == "floresiensis" ? 30 : s.id == "habilis" ? -25 : 0;
                if (right != 0) tallPlaces.Add((name, new Vector2(right, 15), TextAlignmentOptions.Right, name.PixelOffset, name.Align));
                // over their crowns the splinters run: the name stands clear above them
                if (s.id == "erectus") tallPlaces.Add((name, new Vector2(26, 42), TextAlignmentOptions.Right, name.PixelOffset, name.Align));
                // on a tall screen two heads stand earlier on their lines: there they would hide the hand axe and the hearth, or be hidden
                double earlier = s.id == "afarensis" ? 3.75e6 : s.id == "habilis" ? 2.3e6 : s.id == "erectus" ? 1.28e6 : 0;
                Vector3 tallAt = earlier > 0 ? At(earlier, data.TrunkHeight(earlier), 0) : at;
                walkers.Add(new Kin { Species = s.name, Id = s.id, Highlight = id, Ours = ours, Small = s.small > 0, Data = at, Wide = at, Tall = tallAt, Name = name, Volume = volume });
            }
            else
            {
                // on its line's end, or beside its ember where that is taken
                LabelSpec name = Text(s.name, end, new Vector2(3, 13), TextAlignmentOptions.Right, 14.5f, 6, DimGreenText);
                name.Fallbacks = Below;
                if (s.label == "right")
                {
                    name.Align = TextAlignmentOptions.Left;
                    name.PixelOffset = new Vector2(11, 0);
                }
                else if (s.label == "above")
                {
                    // (between the face before it and the head behind it)
                    name.Align = TextAlignmentOptions.Center;
                    name.PixelOffset = new Vector2(8, 16);
                }

                Sign(name, s, id, s.small > 0 ? closeLabels : lineNames);
            }
        }

        /// <summary>A brain's size as people say it: the first and the last say what is measured.</summary>
        static string Litres(PeoplesData.Species s, bool ours) =>
            (ours || s.id == "sahelanthropus" ? "brain " : "") + (s.brain / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + " litres";

        static void Sign(LabelSpec name, PeoplesData.Species s, int id, List<LabelSpec> among)
        {
            name.AnchorKey = "hominin:" + s.id;
            name.Ids = IdRange.Single(id);
            among.Add(name);
        }

        static LabelSpec Text(string text, Vector3 at, Vector2 offset, TextAlignmentOptions align, float px, float priority, Color color) => new LabelSpec
        {
            Text = text, Data = at, PixelOffset = offset, Align = align, SizePx = px, Priority = PeoplesBackdrop.First + priority, Color = color, Ids = IdRange.Single(PeoplesData.IdBase),
            Undimmed = true, OnTop = true, Hidden = true
        };

        /// <summary>
        /// A species' line: faint where it is inferred (from its parent to its first fossil), bright while it lived, an ember
        /// where its fossils end. Returns that end.
        /// </summary>
        Vector3 Splinter(PeoplesData.Species s, int id)
        {
            float y = data.HeightOf(s.brain);
            double part = s.part > 0 ? s.part : s.start * 1.07;
            PeoplesData.Species parent = string.IsNullOrEmpty(s.parent) ? null : Array.Find(data.species, p => p.id == s.parent);
            Vector2 from = parent == null ? new Vector2(data.TrunkHeight(part), 0) : new Vector2(data.HeightOf(parent.brain), parent.lane);

            // it turns off quickly, then keeps its level: ours is the line that goes on rising
            double x0 = Math.Log(part + Lens), x1 = Math.Log(s.end + Lens), bend = Math.Min(0.22, x0 - x1);
            var link = new List<LinePoint>(64);
            var life = new List<LinePoint>(64);
            const int n = 96;
            for (int i = 0; i <= n; i++)
            {
                double x = x0 + (x1 - x0) * i / n, ya = Math.Max(Math.Exp(x) - Lens, 0);
                float t = Mathf.Clamp01((float)((x0 - x) / bend)), e = t * t * (3 - 2 * t);
                Vector3 p = At(ya, Mathf.Lerp(from.x, y, e), Mathf.Lerp(from.y, s.lane, e));
                bool known = ya <= s.start;
                var faint = new LinePoint(p, Fade(PeoplesData.Green, 0.34f), 1.5f, 0, 0.8f);
                if (i % 4 == 0) way.Add((p, i > 0, false));
                if (!known || life.Count == 0) link.Add(faint);
                if (known) life.Add(new LinePoint(p, Fade(PeoplesData.Green, 0.85f), 2.4f, 0, 0.95f));
            }

            if (link.Count > 1) lines.AddPolyline(link, id, 1);
            if (life.Count > 1) lines.AddPolyline(life, id, 1);
            Vector3 end = At(s.end, y, s.lane);
            embers.Add(end, PeoplesData.Green, 6.5f, id * 0.381f);
            return end;
        }

        static Vector3 At(double yearsAgo, float y, float rho) => new Vector3(DeepTime.Arc(yearsAgo), y, rho);

        static IEnumerable<double> Steps(double from, double to, int n)
        {
            double a = Math.Log(from + Lens), b = Math.Log(to + Lens);
            for (int i = 0; i <= n; i++) yield return Math.Max(Math.Exp(a + (b - a) * i / n) - Lens, 0);
        }

        static Color32 Fade(Color c, float alpha)
        {
            c.a = alpha;
            return c;
        }

        // ------------------------------------------------------------------ drawing

        public override void Upload(GraphContext ctx)
        {
            if (data == null) return;
            softMat = GraphMaterials.Line(Color.white, 1, GraphMaterials.QueueHumans + 3);
            lineMat = GraphMaterials.Line(Color.white, 1, GraphMaterials.QueueHumans + 4, true, 0, 1);
            lineMat.SetFloat("_FlowFreq", 90);
            lineMat.SetFloat("_FlowSpeed", 0.22f);
            softRenderer = AddMesh("Family glow", soft.ToMesh("Family glow"), softMat);
            lineRenderer = AddMesh("Family", lines.ToMesh("Family"), lineMat);
            softRenderer.enabled = lineRenderer.enabled = false;
            embers.Upload("Family embers", transform, GraphMaterials.QueueHumans + 5);
            things.Upload(transform, GraphMaterials.QueueHumans + 24);
            ctx.Labels.Things.Add(Under);

            // the mind is what grows along the line: brighter than the face, so that one sees it from afar, and as it grows the face round
            // it turns from living matter to mind, green to blue
            foreach (Kin w in walkers)
            {
                w.Head = new Head(transform, w.Id, PeoplesData.Blue, GraphMaterials.QueueHumans + 20, w.Species) { Id = w.Highlight, MindBright = 1.7f };
                if (w.Head.Shape != null) w.Head.Life = Head.LifeOf(w.Head.Shape.Litres);
            }

            stands = new Rect[walkers.Count];
            wayWorld = new Vector3[way.Count];
            wayScreen = new Vector2[way.Count];
            foreach (string e in OnOurLine) events.Add(e, ya => new Vector2(data.TrunkHeight(ya), 0));
            Debug.Log($"[Why] HomininLayer: {data.species.Length} species, {walkers.Count} heads, {lines.VertexCount + soft.VertexCount} line vertices");
        }

        /// <summary>A head under the pointer answers as its name does: the same card opens.</summary>
        LabelSpec Under(Vector2 at)
        {
            if (!shown || opening.Value < 0.5f || stands == null) return null;
            for (int i = 0; i < stands.Length; i++)
                if (walkers[i].Head.Shown && stands[i].Contains(at)) return walkers[i].Name;
            return null;
        }

        public override void OnFocus(ViewPreset preset) => events.Move(preset.Id == "hominins");

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (data == null) return;
            opening.Step();
            float a = opening.Value;
            bool turned = tall != ScreenLayout.IsPortrait;
            tall = ScreenLayout.IsPortrait;
            Words(ctx, a > 0.35f, rig.Pose.Distance < CloseDistance, turned);
            float undim = undimming.Step();
            embers.Tick(rig, a, undim);
            bool moved = things.Tick(rig, a, undim);
            if (shown != opening.Shown || turned)
            {
                shown = opening.Shown;
                lineRenderer.enabled = softRenderer.enabled = shown;
                foreach (Kin w in walkers)
                {
                    w.Head.Shown = shown && !(tall && w.Small);
                    w.Data = tall ? w.Tall : w.Wide;
                }
            }

            if (!shown) return;
            GraphMaterials.SetAlpha(lineMat, a);
            GraphMaterials.SetAlpha(softMat, a);
            Undimming.Set(lineMat, undim);
            Undimming.Set(softMat, undim);
            Vector3 eye = rig.transform.position, up = Upright.For(rig);
            foreach (Kin w in walkers)
                if (w.Head.Shown) moved |= Stand(w, eye, up, tall ? TallScale : 1, a * undim);
            moved |= NameLines(rig);
            if (moved) ctx.Labels.MarkDirty();
        }

        /// <summary>
        /// Stands a head with its neck's cut on its line, looking the way time runs, turned a little toward the viewer, upright on the
        /// screen; true when its name has to move with it.
        /// </summary>
        static bool Stand(Kin w, Vector3 eye, Vector3 up, float grow, float alpha)
        {
            Vector3 at = GraphWarp.ToWorld(w.Data);
            Quaternion facing = PeoplesView.Profile(at, eye, up, Toward);
            float size = MetresToWorld * grow;
            Vector3 origin = at - facing * new Vector3(0, w.Head.Shape.Foot * size, 0);
            w.Head.Place(origin, facing, size);
            w.Head.Alpha = alpha;
            w.Head.Tick();
            // the name over the crown; the brain's size beside the vault, on the side the face turns from
            Vector3 top = origin + facing * new Vector3(0, w.Head.Shape.Top * size, 0),
                beside = origin + facing * new Vector3(0, w.Head.Shape.MindAt.y * size, w.Head.Shape.Back * size);
            w.Behind = beside;
            w.Top = top;
            w.Before = origin + facing * new Vector3(0, w.Head.Shape.MindAt.y * size, w.Head.Shape.Front * size);
            if ((w.Name.Data - top).sqrMagnitude < 1e-7f) return false;
            w.Name.Data = top;
            return true;
        }

        /// <summary>
        /// Shows the names of lines, but none across a body that stands before it, and the brains' sizes, but none that a line
        /// strikes through: their places on screen change with the camera only. True when one came or went.
        /// </summary>
        bool NameLines(CameraRig rig)
        {
            int view = unchecked(rig.Version * 397 + GraphWarp.Version);
            if (view == seen) return false;
            seen = view;
            Camera cam = rig.Cam;
            for (int i = 0; i < stands.Length; i++)
            {
                Kin w = walkers[i];
                Vector3 foot = cam.WorldToScreenPoint(GraphWarp.ToWorld(w.Data)), head = cam.WorldToScreenPoint(w.Name.Data);
                float tallness = w.Head.Shown ? head.y - foot.y : 0;
                stands[i] = new Rect(foot.x - 0.36f * tallness, foot.y, 0.72f * tallness, tallness);
            }

            LayWay(cam);
            bool changed = false;
            foreach (LabelSpec l in lineNames) changed |= Name(l, linesNamed);
            foreach (LabelSpec l in closeLabels) changed |= Name(l, closeShown);
            // over the crown of Homo habilis the splinters run: its name takes the first place there that none runs through
            if (!tall)
                foreach (Kin w in walkers)
                    if (w.Id == "habilis") changed |= Crown(w);
            foreach (Kin w in walkers) changed |= Litre(w, wordsShown && !(tall && w.Small));
            return changed;

            bool Crown(Kin w)
            {
                // where none is free it stands high over the crown, clear of the names of the lines under it
                Vector2 before = w.Name.PixelOffset, at = OverCrown[OverCrown.Length - 1];
                bool found = false;
                foreach (Vector2 place in OverCrown)
                {
                    Rect letters = Letters(w.Name, place);
                    if (Struck(letters) || OnEnd(letters, 3)) continue;
                    // a line's name, the smaller word, gives way only where no free place spares it
                    bool onName = OnLineName(letters);
                    if (!found || !onName) at = place;
                    found = true;
                    if (!onName) break;
                }

                w.Name.PixelOffset = at;
                return before != at;
            }

            bool OnLineName(Rect letters)
            {
                foreach (LabelSpec l in lineNames)
                    if (!l.Hidden && letters.Overlaps(Letters(l, l.PixelOffset))) return true;
                return false;
            }

            // whether the dot a splinter ends in lies on letters; on a tall screen, where names are few, the places are left as they are
            bool OnEnd(Rect letters, float clear)
            {
                if (tall) return false;
                float dot = clear * LabelSystem.UiScale;
                Rect r = new Rect(letters.x - dot, letters.y - dot, letters.width + 2 * dot, letters.height + 2 * dot);
                for (int i = 1; i < wayScreen.Length; i++)
                    if (way[i].joined && (i + 1 == way.Count || !way[i + 1].joined) && r.Contains(wayScreen[i])) return true;
                return false;
            }

            // the first of the places round the head that no line runs through, no other head stands in and no name takes; hidden where
            // there is none. (The names of the heads and lines have already been chosen: the size gives way.)
            bool Litre(Kin w, bool wanted)
            {
                LabelSpec l = w.Volume;
                Vector3 was = l.Data;
                Vector2 before = l.PixelOffset;
                bool hidden = l.Hidden;
                // beside the vault, above the name, left of the name, before the face, higher up and to the left, under the neck
                for (int place = 0; wanted && place < 6; place++)
                {
                    // where heads stand close a size set further off reads as another head's
                    if (tall && (place == 2 || place == 4 || place == 5)) continue;
                    l.Data = place == 0 ? w.Behind : place == 3 ? w.Before : place == 5 ? GraphWarp.ToWorld(w.Data) : w.Top;
                    l.Align = place == 1 ? TextAlignmentOptions.Center : place == 3 || place == 5 ? TextAlignmentOptions.Left : TextAlignmentOptions.Right;
                    // above the name: over its middle, so where the name goes aside the size goes with it
                    Vector2 named = w.Name.PixelOffset;
                    float over = w.Name.Align == TextAlignmentOptions.Center ? named.x : 0;
                    l.PixelOffset = place == 0 ? new Vector2(-6, -2) : place == 1 ? new Vector2(over, named.y + 2 * w.Name.SizePx + 1) : place == 3 ? new Vector2(7, -2) :
                        place == 2 ? new Vector2(named.x - 0.5f * w.Name.Width - 10, named.y) : place == 4 ? new Vector2(-14, 3.6f * w.Name.SizePx) : new Vector2(2, -21);
                    Rect letters = Letters(l, l.PixelOffset);
                    bool outside = letters.xMin < 0 || letters.xMax > cam.pixelWidth;
                    // a size keeps further from an end's dot than a name: beside it, it reads as that line's
                    if (outside || Struck(letters) || OnEnd(letters, 8) || Covered(letters) && place > 0 || OverStone(letters) || Named(letters, w)) continue;
                    l.Hidden = false;
                    return hidden || (was - l.Data).sqrMagnitude > 1e-7f || before != l.PixelOffset;
                }

                l.Hidden = true;
                return !hidden;
            }

            bool OverStone(Rect letters)
            {
                foreach ((Vector3 at, LabelSpec name, float wide) in stones)
                {
                    Vector3 foot = cam.WorldToScreenPoint(GraphWarp.ToWorld(at)), top = cam.WorldToScreenPoint(name.Data);
                    float tallness = top.y - foot.y;
                    if (new Rect(foot.x - 0.5f * wide * tallness, foot.y, wide * tallness, tallness).Overlaps(letters)) return true;
                }

                return false;
            }

            // whether a name, or a size written before this one, takes this place
            bool Named(Rect letters, Kin own)
            {
                const float room = 9;
                Rect r = new Rect(letters.x - room, letters.y - room, letters.width + 2 * room, letters.height + 2 * room);
                foreach (Kin w in walkers)
                    if (!w.Name.Hidden && r.Overlaps(Letters(w.Name, w.Name.PixelOffset))) return true;

                foreach (Kin w in walkers)
                {
                    if (w == own) break;
                    if (!w.Volume.Hidden && r.Overlaps(Letters(w.Volume, w.Volume.PixelOffset))) return true;
                }

                foreach (LabelSpec l in lineNames)
                    if (!l.Hidden && r.Overlaps(Letters(l, l.PixelOffset))) return true;
                return false;
            }

            bool Name(LabelSpec l, bool wanted)
            {
                Rect second = Letters(l, Below[0]);
                Vector2[] others = wanted && !Covered(second) && !Struck(second) ? Below : null;
                bool other = l.Fallbacks != others;
                l.Fallbacks = others;
                return Show(l, wanted && !Covered(Letters(l, l.PixelOffset))) || other;
            }

            bool Show(LabelSpec l, bool on)
            {
                if (l.Hidden != on) return false;
                l.Hidden = !on;
                return true;
            }

            // about where a name's letters stand at an offset from its point
            Rect Letters(LabelSpec l, Vector2 offset)
            {
                float unit = LabelSystem.UiScale, width = (l.Width > 0 ? l.Width : 0.5f * l.SizePx * l.Text.Length) * unit, height = 0.7f * l.SizePx * unit;
                Vector2 at = (Vector2)cam.WorldToScreenPoint(l.Fixed ? l.Data : GraphWarp.ToWorld(l.Data)) + offset * unit;
                float left = l.Align == TextAlignmentOptions.Left ? at.x : l.Align == TextAlignmentOptions.Right ? at.x - width : at.x - 0.5f * width;
                return new Rect(left, at.y - 0.5f * height, width, height);
            }
        }

        /// <summary>Where our line and the splinters' run on screen.</summary>
        void LayWay(Camera cam)
        {
            if (warped != GraphWarp.Version)
            {
                warped = GraphWarp.Version;
                for (int i = 0; i < wayWorld.Length; i++) wayWorld[i] = GraphWarp.ToWorld(way[i].at);
            }

            Matrix4x4 m = cam.projectionMatrix * cam.worldToCameraMatrix;
            float w = 0.5f * cam.pixelWidth, h = 0.5f * cam.pixelHeight;
            for (int i = 0; i < wayWorld.Length; i++)
            {
                Vector3 v = m.MultiplyPoint(wayWorld[i]);
                wayScreen[i] = new Vector2((v.x + 1) * w, (v.y + 1) * h);
            }
        }

        /// <summary>Whether a line runs through letters or close by them, or ends at them with its ember.</summary>
        bool Struck(Rect letters)
        {
            float px = LabelSystem.UiScale;
            Rect near = Around(letters, LineAirPx * px), off = Around(letters, OursAirPx * px), at = Around(letters, EmberAirPx * px);
            for (int i = 1; i < wayScreen.Length; i++)
            {
                if (way[i].joined && Meet(wayScreen[i - 1], wayScreen[i], way[i].ours ? off : near)) return true;
                if (way[i].joined && (i + 1 == wayScreen.Length || !way[i + 1].joined) && at.Contains(wayScreen[i])) return true;
            }

            return false;

            static Rect Around(Rect r, float by) => new Rect(r.x - by, r.y - by, r.width + 2 * by, r.height + 2 * by);
        }

        /// <summary>So far letters keep from a line, from our own broad one, and from the ember at the end of one (px at 1080p).</summary>
        const float LineAirPx = 2, OursAirPx = 10, EmberAirPx = 9;

        /// <summary>Whether a straight piece of line runs through a box: their extents overlap, and the box has corners on both sides of it.</summary>
        static bool Meet(Vector2 a, Vector2 b, Rect r)
        {
            if (Mathf.Max(a.x, b.x) < r.xMin || Mathf.Min(a.x, b.x) > r.xMax || Mathf.Max(a.y, b.y) < r.yMin || Mathf.Min(a.y, b.y) > r.yMax) return false;
            float p = Side(r.xMin, r.yMin), q = Side(r.xMax, r.yMin), s = Side(r.xMin, r.yMax), t = Side(r.xMax, r.yMax);
            return Mathf.Min(Mathf.Min(p, q), Mathf.Min(s, t)) <= 0 && Mathf.Max(Mathf.Max(p, q), Mathf.Max(s, t)) >= 0;

            float Side(float x, float y) => (b.x - a.x) * (y - a.y) - (b.y - a.y) * (x - a.x);
        }

        /// <summary>Whether a head stands where letters would be written.</summary>
        bool Covered(Rect letters)
        {
            foreach (Rect body in stands)
                if (body.height > 0 && body.Overlaps(letters)) return true;
            return false;
        }

        /// <summary>A tall screen names the heads only, and leaves two of them out.</summary>
        void Words(GraphContext ctx, bool on, bool close, bool turned)
        {
            close &= on;
            if (on == wordsShown && close == closeShown && !turned) return;
            wordsShown = on;
            closeShown = close;
            foreach (LabelSpec l in labels) l.Hidden = !on;
            foreach (LabelSpec l in lineNames) l.Hidden = true;   // NameLines shows them
            foreach (LabelSpec l in closeLabels) l.Hidden = true;
            linesNamed = on && (!tall || close);
            seen = 0;
            if (tall)
                foreach (Kin w in walkers)
                    if (w.Small) w.Name.Hidden = w.Volume.Hidden = true;
            foreach (var p in tallPlaces)
            {
                p.name.PixelOffset = tall ? p.tall : p.wide;
                p.name.Align = tall ? p.tallAlign : p.wideAlign;
            }

            ctx.Labels.MarkDirty();
        }
    }
}
