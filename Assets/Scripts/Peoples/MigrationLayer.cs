using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Humans;

namespace Why
{
    /// <summary>
    /// How our species spread, the last three hundred thousand years: one blue line in Africa beside the other humans' green ones,
    /// which end in embers; then it opens like a fan (<see cref="PeoplesFan"/>) into the peoples of the world, each leaving at its
    /// date for its place from west to east, a line for every million of them. Small heads travel out along the lanes. Where two
    /// kinds of humans met, their lines touch, and a green thread runs on beside ours.
    /// </summary>
    public sealed class MigrationLayer : GraphLayer
    {
        /// <summary>World units a metre of head takes: the ones who stand for their kind, and the travellers.</summary>
        const float PortraitScale = 1.15f, TravellerScale = 0.60f;

        /// <summary>How far a head turns from the side toward the viewer, degrees.</summary>
        const float Toward = 24f;

        /// <summary>Our line comes in from far beyond the left edge, the way it climbs in the view of the family.</summary>
        const double Long = 9e6;

        /// <summary>World units a unit of <see cref="PeoplesFan.X"/> takes in this view (its length over its log span).</summary>
        const float UnitsPerX = 2.17f;

        /// <summary>World units a traveller moves in a second, and the time when the first people left for good, when they set out.</summary>
        const float Speed = 0.11f;
        const double SetOut = 6.4e4;

        /// <summary>Pixels (1080p) a world unit takes in this view, across and out from our line, and a traveller's height in them.</summary>
        const float Across = 186, Outward = 150, TravellerPx = 36;

        /// <summary>What is left of a traveller while it passes behind a name.</summary>
        const float Behind = 0.10f;

        static readonly Color GreenText = new Color(0.82f, 0.97f, 0.84f), BlueText = new Color(0.80f, 0.88f, 1f), DimGreenText = new Color(0.62f, 0.80f, 0.65f),
            NameText = new Color(0.94f, 0.97f, 1f), SideText = new Color(0.72f, 0.79f, 0.90f);

        readonly ViewOpening opening = new ViewOpening("prehistory", 1.3f, true);
        readonly FoldingLines lines = new FoldingLines(), soft = new FoldingLines();
        readonly LightMesh embers = new LightMesh();
        readonly Undimming undimming = new Undimming();
        readonly ObjectMarks things = new ObjectMarks();
        readonly EventPlaces events = new EventPlaces();
        readonly List<Word> words = new List<Word>();
        readonly List<Portrait> portraits = new List<Portrait>();
        readonly List<Traveller> travellers = new List<Traveller>();
        readonly List<LinePoint> points = new List<LinePoint>(512);
        readonly List<Vector3> closed = new List<Vector3>(512);
        PeoplesData data;
        PeoplesFan fan;
        Material lineMat, softMat;
        MeshRenderer lineRenderer, softRenderer;
        bool shown, wordsShown, phone, tall;

        /// <summary>A label and where it stands: on a wide screen, and on a tall one, where time runs down.</summary>
        sealed class Word
        {
            public LabelSpec Label;
            public Vector3 Wide, Tall;
            public Vector2 WideOffset, TallOffset;
            public TextAlignmentOptions WideAlign, TallAlign;
            public bool WideOnly, TallOnly;

            /// <summary>On a tall screen the lanes lie so close that no name finds room between them: these pass behind it.</summary>
            public bool OverLanes;

            public Word(LabelSpec label)
            {
                Label = label;
                Wide = Tall = label.Data;
                WideOffset = TallOffset = label.PixelOffset;
                WideAlign = TallAlign = label.Align;
            }

            public Word OnTall(Vector3 at, Vector2 offset, TextAlignmentOptions align)
            {
                Tall = at;
                TallOffset = offset;
                TallAlign = align;
                return this;
            }
        }

        /// <summary>A head that stands for its kind on its line.</summary>
        sealed class Portrait
        {
            public string Name, Id;
            public int Highlight;
            public Head Head;
            public Vector3 Data;
            public LabelSpec Label;
        }

        /// <summary>A small head on its way from Africa to where its people live, again and again.</summary>
        sealed class Traveller
        {
            public Head Head;
            public int Highlight;
            public string Id;
            public Vector3[] Way;

            /// <summary>How clear of names it is at each point of its way (0..1).</summary>
            public float[] Clear;
            public float Phase;
        }

        /// <summary>The lanes and the lines beside them, a place every little way along each (data space).</summary>
        readonly List<Vector3[]> ways = new List<Vector3[]>();

        static MigrationLayer current;

        /// <summary>The lanes as a camera sees them now, piece by piece (pixels from the bottom left); none while they are not there.</summary>
        public static void LanesOn(Camera cam, List<(Vector2 a, Vector2 b)> into)
        {
            if (current == null || !current.shown) return;
            foreach (Vector3[] way in current.ways)
            {
                Vector3 before = default;
                for (int i = 0; i < way.Length; i++)
                {
                    Vector3 at = cam.WorldToScreenPoint(GraphWarp.ToWorld(way[i]));
                    if (i > 0 && at.z > 0 && before.z > 0) into.Add((before, at));
                    before = at;
                }
            }
        }

        void OnDestroy()
        {
            if (current == this) current = null;
        }

        public override int Order => 43;
        public override IEnumerable<string> RequiredTexts => new[] { PeoplesData.Resource };

        void Awake() => phone = SystemInfo.deviceType == DeviceType.Handheld;

        // ------------------------------------------------------------------ laying out

        public override void Prepare(GraphContext ctx)
        {
            data = PeoplesData.Parse(ctx.Text(PeoplesData.Resource));
            var world = ctx.Shared<HumanWorld>(HumanWorld.SharedKey);
            if (data == null || world == null)
            {
                data = null;
                return;
            }

            fan = new PeoplesFan(data, world, ctx.NowYear);
            for (int i = 0; i < data.species.Length; i++)
                if (data.species[i].aside > 0) Other(data.species[i], PeoplesData.IdBase + 1 + i);
            for (int i = 0; i < data.peoples.Length; i++) Lane(i);
            for (int i = 0; i < data.tries.Length; i++) FirstStep(data.tries[i], PeoplesData.TryIdBase + i);
            for (int i = 0; i < data.marks.Length; i++)
            {
                PeoplesData.Mark m = data.marks[i];
                int on = fan.Find(m.on);
                if (on < 0) continue;
                Vector3 at = Place(on, m.at);
                LabelSpec name = things.Add(m, data.ShapeOf(m.id), at, 0.20f, PeoplesData.Blue, PeoplesData.MarkIdBase + i, true);
                // (a lane rises close to the left of the hand)
                if (m.id == "painted_hand") name.PixelOffset += new Vector2(9, 0);
                var w = new Word(name);
                // time runs beside them there: between its dates; the other side is the Neanderthals'
                if (m.id == "burial") w.OnTall(at, new Vector2(-24, 10), TextAlignmentOptions.Right);
                else if (m.on == "africa") w.OnTall(at, new Vector2(-16, -7), TextAlignmentOptions.Right);
                else w.OverLanes = true;
                words.Add(w);
            }

            Heads();
            foreach (Word w in words) ctx.Labels.Add(w.Label);
        }

        Vector3 Place(int people, double yearsAgo, bool folded = false) => At(yearsAgo, data.TrunkHeight(yearsAgo), fan.Middle(people, yearsAgo, folded));

        static Vector3 At(double yearsAgo, float y, float rho) => new Vector3(DeepTime.Arc(yearsAgo), y, rho);

        /// <summary>A people: its first line from where it came from, the lines its millions add, and a thread of the others in it.</summary>
        void Lane(int people)
        {
            PeoplesData.People p = data.peoples[people];
            int id = PeoplesData.PeopleIdBase + people, n = fan.Lines(people);
            bool first = string.IsNullOrEmpty(p.parent);
            for (int line = 0; line < n; line++)
            {
                double from = first && line == 0 ? Long : fan.Begins(people, line);
                Trace(from, PeoplesFan.End, ya => fan.Offset(people, line, ya) * PeoplesFan.PerMillion, people, ya =>
                {
                    // one strong line in Africa that shares itself out as the fan opens
                    float one = first && line == 0 ? Mathf.InverseLerp((float)PeoplesFan.X(5e4), (float)PeoplesFan.X(7.5e4), (float)PeoplesFan.X(ya)) : 0;
                    Color c = PeoplesData.TierColor(ya);
                    float light = line == 0 ? 0.95f * Leaving(p, ya) : 0.80f;
                    return new LinePoint(default, Fade(c, light * Ending(ya)), Mathf.Lerp(line == 0 ? 2.4f : 1.35f, 4.4f, one), 0, 1.5f);
                });
                Commit(lines, id, line == 0 ? 1 : 0);
                if (line == 0 || line >= n - 2) Keep();
            }

            foreach ((float px, float alpha) in Halo.Bands(30, 0.20f, phone ? 3 : 8))
            {
                Trace(first ? Long : p.leaves, PeoplesFan.End, _ => 0, people, ya => new LinePoint(default, Fade(PeoplesData.TierColor(ya), alpha * Ending(ya) * Leaving(p, ya)), px));
                Commit(soft, id);
            }

            Thread(people, p.neander, "neanderthal", -1.6f);
            if (p.denisova >= 1) Thread(people, p.denisova, "denisovan", 1.6f);

            // the last ones out are still on their way when the picture ends, close to the lane before theirs
            Vector3 end = Place(people, PeoplesFan.End);
            bool last = people == data.peoples.Length - 1;
            string key = "people:" + p.id;
            // on a tall screen history lies below the picture: empty labels keep its thousand names off the lanes' ends (the first
            // lies on the years) and out of the room under them
            if (people > 0) Text("M", end, new Vector2(0, 34), TextAlignmentOptions.Center, 56, -1, Color.clear, id, null).TallOnly = true;
            Text("M", end, new Vector2(0, -144), TextAlignmentOptions.Center, 110, -1, Color.clear, id, null).TallOnly = true;
            // on a tall screen in three rows under the lanes, where the widest make room for their neighbours
            bool wide = p.id == "southeast_asia" || last;
            Text(p.name, end, new Vector2(9, last ? 11 : 0), TextAlignmentOptions.Left, 16.5f, 9, NameText, id, key)
                .OnTall(end, new Vector2(wide ? 15 : people == 0 ? 10 : 0, -15 - 26 * (people % 3)),
                    wide ? TextAlignmentOptions.Right : people == 0 ? TextAlignmentOptions.Left : TextAlignmentOptions.Center);
            Anchors.Register(new Anchor
            {
                Key = key, Label = p.name, Blurb = string.IsNullOrEmpty(p.debated) ? p.blurb : p.blurb + " " + p.debated, Level = GraphLevel.Humans,
                YearsAgo = p.settled, EndYearsAgo = 0, Y = GraphStyle.HumansY, Rho = fan.Middle(people, p.settled), Ids = IdRange.Single(id), Tier = 2
            });
        }

        /// <summary>What a people carries on of other humans it met: a green thread beside its line.</summary>
        void Thread(int people, float percent, string species, float beside)
        {
            int s = Array.FindIndex(data.species, x => x.id == species);
            if (percent <= 0 || s < 0) return;
            double from = Math.Min(data.species[s].meetsAt, data.peoples[people].leaves);
            Trace(from, PeoplesFan.End, _ => beside * 0.5f * PeoplesFan.PerMillion, people,
                ya => new LinePoint(default, Fade(PeoplesData.Green, 0.85f * Ending(ya)), 0.55f * percent, 0, 1));
            Commit(lines, PeoplesData.IdBase + 1 + s);
        }

        /// <summary>A people's line comes up out of the one it leaves.</summary>
        static float Leaving(PeoplesData.People p, double yearsAgo)
        {
            if (string.IsNullOrEmpty(p.parent)) return 1;
            double left = PeoplesFan.X(p.leaves);
            return Mathf.SmoothStep(0, 1, (float)((left - PeoplesFan.X(yearsAgo)) / (0.7 * (left - PeoplesFan.X(p.settled)))));
        }

        /// <summary>The picture dissolves at its end, where the civilizations take over: an ember would say that a line ends.</summary>
        static float Ending(double yearsAgo) => Mathf.SmoothStep(0, 1, Mathf.InverseLerp((float)PeoplesFan.X(PeoplesFan.End), (float)PeoplesFan.X(5.0e3), (float)PeoplesFan.X(yearsAgo)));

        /// <summary>Another kind of human: its own green line beside ours, dipping to touch it where the two had children.</summary>
        void Other(PeoplesData.Species s, int id)
        {
            int africa = fan.Find("africa"), met = string.IsNullOrEmpty(s.meets) ? -1 : fan.Find(s.meets);
            float height = data.HeightOf(s.brain);
            Vector3 Where(double ya, bool folded)
            {
                float rho = fan.Middle(africa, ya, folded) + s.aside * (folded ? 0.1f : 1), y = height;
                if (met >= 0)
                {
                    double off = (PeoplesFan.X(ya) - PeoplesFan.X(s.meetsAt)) / (s.id == "neanderthal" ? 0.15 : 0.08);
                    float near = Mathf.Exp((float)(-off * off));
                    rho = Mathf.Lerp(rho, fan.Middle(met, ya, folded) + 0.012f, near);
                    y = Mathf.Lerp(y, GraphStyle.HumansY, near);
                }

                return At(ya, y, rho);
            }

            points.Clear();
            closed.Clear();
            foreach (double ya in Steps(s.start, s.end))
            {
                points.Add(new LinePoint(Where(ya, false), Fade(PeoplesData.Green, 0.62f), 2.1f, 0, 0.85f));
                closed.Add(Where(ya, true));
            }

            Commit(lines, id, 1);
            Keep();
            embers.Add(Where(s.end, false), PeoplesData.Green, 6f, id * 0.381f);
            if (met >= 0) embers.Add(Where(s.meetsAt, false), PeoplesData.Green, 5f, id * 0.7f, 9);

            double named = Math.Min(s.start, 3.0e5), namedTall = s.id == "neanderthal" ? 9.0e4 : s.id == "denisovan" ? 1.55e5 : s.id == "erectus" ? 2.62e5 : 0;
            Word name = Text(s.name, Where(named, false), new Vector2(0, 12), TextAlignmentOptions.Left, 14.5f, 7, DimGreenText, id, "hominin:" + s.id);
            if (namedTall > 0) name.OnTall(Where(namedTall, false), new Vector2(s.id == "erectus" ? 18 : 9, 0), TextAlignmentOptions.Left);
            name.TallOnly = s.id == "neanderthal";   // on a wide screen its body carries the name

            if (met < 0) return;
            // the share is written where the thread runs clear of the others
            float share = s.id == "neanderthal" ? data.peoples[met].neander : data.peoples[met].denisova;
            bool top = s.meets == "australia";
            Text(share.ToString("0") + "% " + (top ? "Denisovan" : "Neanderthal"), Place(met, top ? 3.0e4 : 3.4e4), new Vector2(0, top ? 17 : -14), TextAlignmentOptions.Center, 14.5f, 7, GreenText, id, "hominin:" + s.id)
                .OnTall(Place(met, 3.0e4), new Vector2(9, 0), TextAlignmentOptions.Left).OverLanes = !top;
        }

        /// <summary>People who left and did not last: a short line off ours, and its ember.</summary>
        void FirstStep(PeoplesData.Try t, int id)
        {
            int parent = fan.Find(t.parent);
            double x0 = PeoplesFan.X(t.leaves), x1 = PeoplesFan.X(t.end);
            float Out(double ya) => t.aside * Mathf.SmoothStep(0, 1, (float)((x0 - PeoplesFan.X(ya)) / (0.6 * (x0 - x1))));
            Trace(t.leaves, t.end, ya => Out(ya), parent, _ => new LinePoint(default, Fade(PeoplesData.Blue, 0.85f), 2f, 0, 1));
            Commit(lines, id, 1);
            Vector3 end = At(t.end, GraphStyle.HumansY, fan.Middle(parent, t.end) + t.aside);
            embers.Add(end, PeoplesData.Blue, 5.5f, id * 0.29f);
            Anchors.Register(new Anchor
            {
                Key = "try:" + t.id, Label = "First steps out of Africa", Blurb = t.blurb, Level = GraphLevel.Humans, YearsAgo = t.leaves, EndYearsAgo = t.end, Y = end.y, Rho = end.z,
                Ids = IdRange.Single(id), Tier = 2
            });
            if (!string.IsNullOrEmpty(t.name)) Text(t.name, end, new Vector2(11, 1), TextAlignmentOptions.Left, 14.5f, 6, BlueText, id, "try:" + t.id).WideOnly = true;
        }

        void Heads()
        {
            PeoplesData.Species theirs = Array.Find(data.species, s => s.id == "neanderthal");
            int africa = fan.Find("africa"), ourId = PeoplesData.PeopleIdBase + africa, theirId = PeoplesData.IdBase + 1 + Array.IndexOf(data.species, theirs);

            // a man, a woman and a child, as they are (Data/frontier/heads.json)
            Stand("Homo sapiens", "man", Place(africa, 2.55e5), ourId);
            Stand("Homo sapiens (woman)", "woman", Place(africa, 2.23e5), ourId);
            Stand("Homo sapiens (child)", "child", Place(africa, 1.99e5), ourId);
            Portrait other = Stand("Neanderthal", "neanderthal", At(1.42e5, data.HeightOf(theirs.brain), fan.Middle(africa, 1.42e5) + theirs.aside), theirId);
            // (beside the head: over it runs the line of Homo erectus)
            Word theirName = Text("Neanderthal", other.Data, new Vector2(36, -34), TextAlignmentOptions.Left, 15.5f, 8, GreenText, theirId, "hominin:" + theirs.id);
            theirName.WideOnly = true;
            other.Label = theirName.Label;
            other.Label.Fixed = true;
            Vector3 start = At(2.78e5, GraphStyle.HumansY, 0);
            Text("Our species in Africa", start, new Vector2(0, -17), TextAlignmentOptions.Left, 16.5f, 9, NameText, ourId, "hominin:sapiens").WideOnly = true;
            // (to the left of our line, between two dates: on its other side the Neanderthals' runs close by)
            Text("Our species", At(2.35e5, GraphStyle.HumansY, 0), new Vector2(-14, 5), TextAlignmentOptions.Right, 16.5f, 9, NameText, ourId, "hominin:sapiens").TallOnly = true;
            Text("EAST", Place(data.peoples.Length - 1, PeoplesFan.End), new Vector2(9, 39), TextAlignmentOptions.Left, 14.5f, 8, SideText, ourId, null).WideOnly = true;
            Text("WEST", Place(0, PeoplesFan.End), new Vector2(9, -28), TextAlignmentOptions.Left, 14.5f, 8, SideText, ourId, null).WideOnly = true;

            for (int i = 0; i < data.peoples.Length; i++)
            {
                if (phone && i % 2 == 1) continue;
                Vector3[] way = Way(i);
                travellers.Add(new Traveller
                {
                    Id = i % 2 == 0 ? "man" : "woman", Highlight = PeoplesData.PeopleIdBase + africa, Way = way, Clear = ClearOfNames(way), Phase = Mathf.Repeat(i * 0.618f + 0.15f, 1)
                });
            }

            Portrait Stand(string name, string head, Vector3 at, int id)
            {
                var p = new Portrait { Name = name, Id = head, Data = at, Highlight = id };
                portraits.Add(p);
                return p;
            }
        }

        /// <summary>The way from Africa to a people's place, in points that are even on screen.</summary>
        Vector3[] Way(int people)
        {
            const int n = 128;
            var way = new Vector3[n];
            double a = PeoplesFan.X(SetOut), b = PeoplesFan.X(data.peoples[people].id == "islands" ? 4.1e3 : 5.4e3);
            for (int i = 0; i < n; i++) way[i] = Place(people, PeoplesFan.YearsAgo(a + (b - a) * i / (n - 1)));
            return way;
        }

        /// <summary>Where along a way a traveller would walk through a name that stands centred between the lanes.</summary>
        float[] ClearOfNames(Vector3[] way)
        {
            var clear = new float[way.Length];
            for (int i = 0; i < way.Length; i++)
            {
                double x = PeoplesFan.X(DeepTime.YearsAgo(way[i].x));
                clear[i] = 1;
                foreach (Word w in words)
                {
                    LabelSpec l = w.Label;
                    if (w.TallOnly || w.WideAlign != TextAlignmentOptions.Center) continue;
                    float up = (w.Wide.z - way[i].z) * Outward + w.WideOffset.y;
                    if (up < -8 || up > TravellerPx + 8) continue;
                    float beside = Mathf.Abs((float)(PeoplesFan.X(DeepTime.YearsAgo(w.Wide.x)) - x)) * UnitsPerX * Across - 3.7f * l.Text.Length;
                    clear[i] = Mathf.Min(clear[i], Mathf.SmoothStep(0, 1, (beside - 8) / 28));
                }
            }

            return clear;
        }

        /// <summary>Lays a line along a people's lane into the working lists, open and folded.</summary>
        void Trace(double from, double to, Func<double, float> beside, int people, Func<double, LinePoint> look)
        {
            points.Clear();
            closed.Clear();
            foreach (double ya in Steps(from, to))
            {
                float off = beside(ya);
                LinePoint p = look(ya);
                p.Data = Place(people, ya) + new Vector3(0, 0, off);
                points.Add(p);
                closed.Add(Place(people, ya, true) + new Vector3(0, 0, off * 0.1f));
            }
        }

        void Commit(FoldingLines into, float id, float flow = 0) => into.Add(points, closed, id, flow);

        /// <summary>Remembers the line just laid, thinned out, for those who keep off it.</summary>
        void Keep()
        {
            const int every = 8;
            var way = new Vector3[(points.Count - 1) / every + 2];
            for (int i = 0; i < way.Length; i++) way[i] = points[Mathf.Min(i * every, points.Count - 1)].Data;
            ways.Add(way);
        }

        static IEnumerable<double> Steps(double from, double to)
        {
            double a = PeoplesFan.X(from), b = PeoplesFan.X(to);
            yield return from;

            // close together where the lanes turn, wide apart where they run straight
            for (double x = a; ;)
            {
                double ya = PeoplesFan.YearsAgo(x);
                x -= ya > 2.2e5 ? 0.05 : ya > 8.5e4 ? 0.016 : ya > 1.9e4 ? 0.010 : 0.020;
                if (x <= b + 0.004) break;
                yield return PeoplesFan.YearsAgo(x);
            }

            yield return to;
        }

        Word Text(string text, Vector3 at, Vector2 offset, TextAlignmentOptions align, float px, float priority, Color color, int id, string anchor)
        {
            var w = new Word(new LabelSpec
            {
                Text = text, Data = at, PixelOffset = offset, Align = align, SizePx = px, Priority = PeoplesBackdrop.First + priority, Color = color, Ids = IdRange.Single(id), AnchorKey = anchor,
                Undimmed = true, OnTop = true, Hidden = true
            });
            words.Add(w);
            return w;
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
            current = this;
            softMat = GraphMaterials.Line(Color.white, 1, GraphMaterials.QueueHumans + 3);
            lineMat = GraphMaterials.Line(Color.white, 1, GraphMaterials.QueueHumans + 4, true, 0, 1);
            lineMat.SetFloat("_FlowFreq", 95);
            lineMat.SetFloat("_FlowSpeed", 0.22f);
            int count = lines.VertexCount + soft.VertexCount;
            softRenderer = AddMesh("Peoples glow", soft.ToMesh("Peoples glow"), softMat);
            lineRenderer = AddMesh("Peoples", lines.ToMesh("Peoples"), lineMat);
            softRenderer.enabled = lineRenderer.enabled = false;
            embers.Upload("Peoples embers", transform, GraphMaterials.QueueHumans + 5);
            things.Upload(transform, GraphMaterials.QueueHumans + 14);

            foreach (Portrait p in portraits)
                p.Head = new Head(transform, p.Id, PeoplesData.Blue, GraphMaterials.QueueHumans + 20, p.Name) { Id = p.Highlight };
            foreach (Traveller t in travellers)
                t.Head = new Head(transform, t.Id, PeoplesData.Blue, GraphMaterials.QueueHumans + 16, "Traveller") { Id = t.Highlight, Lives = false, Bright = 1.35f };
            events.Add("out_of_africa", ya => new Vector2(GraphStyle.HumansY, fan.Middle(fan.Find("africa"), ya)));
            events.Add("agriculture", ya => new Vector2(GraphStyle.HumansY, fan.Middle(fan.Find("near_east"), ya)));
            Debug.Log($"[Why] MigrationLayer: {data.peoples.Length} peoples, {count} line vertices, {portraits.Count} heads, {travellers.Count} travellers");
        }

        public override void OnFocus(ViewPreset preset) => events.Move(preset.Id == "prehistory");

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (data == null) return;
            opening.Step();
            float a = opening.Value, open = Mathf.Clamp01((a - 0.55f) / 0.45f);
            Words(ctx, a > 0.8f);
            float undim = undimming.Step();
            embers.Tick(rig, open, undim);
            bool moved = things.Tick(rig, open, undim);
            if (shown != opening.Shown)
            {
                shown = opening.Shown;
                lineRenderer.enabled = softRenderer.enabled = shown;
            }

            if (!shown)
            {
                ShowHeads(false);
                return;
            }

            // it opens out of our one line, and folds into the band the next view grows from
            lines.Fold(1 - a);
            soft.Fold(1 - a);
            float light = Mathf.Clamp01(a * 2.5f);
            GraphMaterials.SetAlpha(lineMat, light);
            GraphMaterials.SetAlpha(softMat, light);
            Undimming.Set(lineMat, undim);
            Undimming.Set(softMat, undim);

            // where time runs down the screen nobody can travel along it
            bool walking = open > 0.003f && !tall;
            ShowHeads(walking);
            if (walking)
            {
                Vector3 eye = rig.transform.position, up = Upright.For(rig);
                foreach (Portrait p in portraits) moved |= Stand(p, eye, up, open * undim);
                foreach (Traveller t in travellers) Travel(t, open * undim, eye, up);
            }

            if (moved) ctx.Labels.MarkDirty();
        }

        void ShowHeads(bool on)
        {
            foreach (Portrait p in portraits) p.Head.Shown = on;
            foreach (Traveller t in travellers) t.Head.Shown = on;
        }

        /// <summary>A head with its neck's cut on its line; true when its name has to move with it.</summary>
        static bool Stand(Portrait p, Vector3 eye, Vector3 up, float alpha)
        {
            Vector3 at = GraphWarp.ToWorld(p.Data);
            Quaternion facing = PeoplesView.Profile(at, eye, up, Toward);
            Vector3 origin = at - facing * new Vector3(0, p.Head.Shape.Foot * PortraitScale, 0);
            p.Head.Place(origin, facing, PortraitScale);
            p.Head.Alpha = alpha;
            p.Head.Tick();
            if (p.Label == null) return false;
            Vector3 top = origin + facing * new Vector3(0, p.Head.Shape.Top * PortraitScale, 0);
            if ((p.Label.Data - top).sqrMagnitude < 1e-7f) return false;
            p.Label.Data = top;
            return true;
        }

        /// <summary>A traveller's moment: it goes at an even pace and fades at the ends and behind names.</summary>
        static void Travel(Traveller t, float alpha, Vector3 eye, Vector3 up)
        {
            float length = (float)(PeoplesFan.X(SetOut) - PeoplesFan.X(5.4e3)) * UnitsPerX;
            double rounds = FlowClock.Seconds * Speed / length + t.Phase;
            float along = (float)(rounds - Math.Floor(rounds)), k = along * (t.Way.Length - 1);
            int i = Mathf.Min((int)k, t.Way.Length - 2);
            Vector3 at = GraphWarp.ToWorld(Vector3.Lerp(t.Way[i], t.Way[i + 1], k - i));
            Quaternion facing = PeoplesView.Profile(at, eye, up, Toward);
            t.Head.Place(at - facing * new Vector3(0, t.Head.Shape.Foot * TravellerScale, 0), facing, TravellerScale);
            t.Head.Alpha = alpha * Mathf.Clamp01(along * 14) * Mathf.Clamp01((1 - along) * 14) * Mathf.Lerp(Behind, 1, Mathf.Lerp(t.Clear[i], t.Clear[i + 1], k - i));
            t.Head.Tick();
        }

        void Words(GraphContext ctx, bool on)
        {
            bool turned = tall != ScreenLayout.IsPortrait;
            if (on == wordsShown && !turned) return;
            wordsShown = on;
            tall = ScreenLayout.IsPortrait;
            foreach (Word w in words)
            {
                LabelSpec l = w.Label;
                l.Hidden = !on || (tall ? w.WideOnly : w.TallOnly);
                if (!turned) continue;
                l.Data = tall ? w.Tall : w.Wide;
                l.PixelOffset = tall ? w.TallOffset : w.WideOffset;
                l.Align = tall ? w.TallAlign : w.WideAlign;
                l.Plate = tall && w.OverLanes ? Axis.TimeAxisLayer.Behind : default;
            }

            ctx.Labels.MarkDirty();
        }
    }
}
