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
    /// date for its place from west to east, a line for every million of them. Small figures walk out along the lanes. Where two
    /// kinds of humans met, their lines touch, and a green thread runs on beside ours.
    /// </summary>
    public sealed class MigrationLayer : GraphLayer
    {
        /// <summary>World units a metre of body takes: the ones who stand for their kind, and the travellers.</summary>
        const float PortraitScale = 0.35f, TravellerScale = 0.12f;

        /// <summary>Our line comes in from far beyond the left edge, the way it climbs in the view of the family.</summary>
        const double Long = 9e6;

        /// <summary>World units a unit of <see cref="PeoplesFan.X"/> takes in this view (its length over its log span).</summary>
        const float UnitsPerX = 2.17f;

        /// <summary>Travellers take quicker steps than a body at ease, and set out when the first people left for good.</summary>
        const float Brisk = 1.6f;
        const double SetOut = 6.4e4;

        /// <summary>Pixels (1080p) a world unit takes in this view, across and out from our line, and a traveller's height in them.</summary>
        const float Across = 186, Outward = 150, TravellerPx = 40;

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
        FigureMaterials theirSkin, ourSkin, travellerSkin;
        HomininBody travellerBody;
        bool shown, wordsShown, phone, tall;

        /// <summary>A label and where it stands: on a wide screen, and on a tall one, where time runs down.</summary>
        sealed class Word
        {
            public LabelSpec Label;
            public Vector3 Wide, Tall;
            public Vector2 WideOffset, TallOffset;
            public TextAlignmentOptions WideAlign, TallAlign;
            public bool WideOnly, TallOnly;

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

        /// <summary>A body that walks in place on its line.</summary>
        sealed class Portrait
        {
            public string Name;
            public HomininFigure Figure;
            public Vector3 Data;
            public float Phase;
            public LabelSpec Label;
        }

        /// <summary>A small figure on its way from Africa to where its people live, again and again.</summary>
        sealed class Traveller
        {
            public HomininFigure Figure;
            public Vector3[] Way;

            /// <summary>How clear of names it is at each point of its way (0..1).</summary>
            public float[] Clear;
            public float Phase;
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
                var w = new Word(things.Add(m, data.ShapeOf(m.id), at, 0.20f, PeoplesData.Blue, PeoplesData.MarkIdBase + i, true));
                if (m.id == "burial") w.OnTall(at, new Vector2(-24, 10), TextAlignmentOptions.Right);   // time runs beside it there
                else if (m.on == "africa") w.OnTall(at, new Vector2(24, 14), TextAlignmentOptions.Left);
                words.Add(w);
            }

            Bodies();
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
                .OnTall(Place(met, 3.0e4), new Vector2(9, 0), TextAlignmentOptions.Left);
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

        void Bodies()
        {
            PeoplesData.Species ours = Array.Find(data.species, s => s.id == "sapiens"), theirs = Array.Find(data.species, s => s.id == "neanderthal");
            int africa = fan.Find("africa"), ourId = PeoplesData.PeopleIdBase + africa, theirId = PeoplesData.IdBase + 1 + Array.IndexOf(data.species, theirs);
            float gap = phone ? 0.070f : 0.041f, edge = 0.0062f / PortraitScale;

            // a man, a woman and a child of five: their mean heights
            Stand("Homo sapiens", Person(ours, 171, 0), Place(africa, 2.55e5), PeoplesData.Blue, ourId);
            Stand("Homo sapiens (woman)", Person(ours, 159, 0.35f), Place(africa, 2.23e5), PeoplesData.Blue, ourId);
            Stand("Homo sapiens (child)", Person(ours, 110, 0), Place(africa, 1.99e5), PeoplesData.Blue, ourId);
            Portrait other = Stand("Neanderthal", theirs, At(1.42e5, data.HeightOf(theirs.brain), fan.Middle(africa, 1.42e5) + theirs.aside), PeoplesData.Green, theirId);
            Word theirName = Text("Neanderthal", other.Data, new Vector2(0, 14), TextAlignmentOptions.Center, 15.5f, 8, GreenText, theirId, "hominin:" + theirs.id);
            theirName.WideOnly = true;
            other.Label = theirName.Label;
            other.Label.Fixed = true;
            Vector3 start = At(2.78e5, GraphStyle.HumansY, 0);
            Text("Our species in Africa", start, new Vector2(0, -17), TextAlignmentOptions.Left, 16.5f, 9, NameText, ourId, "hominin:sapiens").WideOnly = true;
            Text("Our species", At(2.35e5, GraphStyle.HumansY, 0), new Vector2(12, 0), TextAlignmentOptions.Left, 16.5f, 9, NameText, ourId, "hominin:sapiens").TallOnly = true;
            Text("EAST", Place(data.peoples.Length - 1, PeoplesFan.End), new Vector2(9, 39), TextAlignmentOptions.Left, 14.5f, 8, SideText, ourId, null).WideOnly = true;
            Text("WEST", Place(0, PeoplesFan.End), new Vector2(9, -28), TextAlignmentOptions.Left, 14.5f, 8, SideText, ourId, null).WideOnly = true;

            travellerBody = HomininBody.Sculpt(ours, PeoplesData.Blue, ourId, phone ? 0.16f : 0.105f, 0.0062f / TravellerScale);
            for (int i = 0; i < data.peoples.Length; i++)
            {
                if (phone && i % 2 == 1) continue;
                Vector3[] way = Way(i);
                travellers.Add(new Traveller { Figure = new HomininFigure(travellerBody, TravellerScale), Way = way, Clear = ClearOfNames(way), Phase = Mathf.Repeat(i * 0.618f + 0.15f, 1) });
            }

            Portrait Stand(string name, PeoplesData.Species s, Vector3 at, Color tint, int id)
            {
                var p = new Portrait { Name = name, Data = at, Phase = Mathf.Repeat(portraits.Count * 0.31f, 1), Figure = new HomininFigure(HomininBody.Sculpt(s, tint, id, gap, edge), PortraitScale) };
                portraits.Add(p);
                return p;
            }
        }

        /// <summary>One of our species, of another height; a woman's hips are wider than her chest (<paramref name="funnel"/>).</summary>
        static PeoplesData.Species Person(PeoplesData.Species s, float height, float funnel)
        {
            PeoplesData.Body b = s.body;
            float small = Mathf.InverseLerp(160, 110, height);
            return new PeoplesData.Species
            {
                id = s.id, name = s.name, brain = s.brain, height = height,
                body = new PeoplesData.Body
                {
                    head = b.head, hip = b.hip - 0.03f * small, arms = b.arms, girth = b.girth * (funnel > 0 ? 0.93f : 1), lean = b.lean, crouch = b.crouch, belly = b.belly + 0.25f * small,
                    funnel = Mathf.Max(b.funnel, funnel), neck = b.neck, hand = b.hand, foot = b.foot, grip = b.grip
                }
            };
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
            softMat = GraphMaterials.Line(Color.white, 1, GraphMaterials.QueueHumans + 3);
            lineMat = GraphMaterials.Line(Color.white, 1, GraphMaterials.QueueHumans + 4, true, 0, 1);
            lineMat.SetFloat("_FlowFreq", 95);
            lineMat.SetFloat("_FlowSpeed", 0.22f);
            int count = lines.VertexCount + soft.VertexCount, bodies = 0;
            softRenderer = AddMesh("Peoples glow", soft.ToMesh("Peoples glow"), softMat);
            lineRenderer = AddMesh("Peoples", lines.ToMesh("Peoples"), lineMat);
            softRenderer.enabled = lineRenderer.enabled = false;
            embers.Upload("Peoples embers", transform, GraphMaterials.QueueHumans + 5);
            things.Upload(transform, GraphMaterials.QueueHumans + 14);

            theirSkin = new FigureMaterials(GraphMaterials.QueueHumans + 20, 1.3f, 1.6f, 1.9f);
            ourSkin = new FigureMaterials(GraphMaterials.QueueHumans + 20, 2.0f, 5, 2.9f);   // blue gives the eye less light than green
            foreach (Portrait p in portraits)
            {
                p.Figure.Raise(p.Name, transform, p.Label == null ? ourSkin : theirSkin, p.Figure.Mesh(p.Name), null);
                bodies += p.Figure.VertexCount;
            }

            travellerSkin = new FigureMaterials(GraphMaterials.QueueHumans + 16, 1.9f, 7, 2.6f);
            Mesh small = travellers.Count > 0 ? travellers[0].Figure.Mesh("Traveller") : null;
            foreach (Traveller t in travellers) t.Figure.Raise("Traveller", transform, travellerSkin, small, null);
            events.Add("out_of_africa", ya => new Vector2(GraphStyle.HumansY, fan.Middle(fan.Find("africa"), ya)));
            events.Add("agriculture", ya => new Vector2(GraphStyle.HumansY, fan.Middle(fan.Find("near_east"), ya)));
            Debug.Log($"[Why] MigrationLayer: {data.peoples.Length} peoples, {count} line vertices, {portraits.Count} bodies ({bodies} vertices), " +
                      $"{travellers.Count} travellers ({travellerBody.VertexCount} vertices each)");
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
                ShowBodies(false);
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

            // where time runs down the screen nobody can walk along it
            bool walking = open > 0.003f && !tall;
            ShowBodies(walking);
            if (walking)
            {
                theirSkin.SetAlpha(open, undim);
                ourSkin.SetAlpha(open, undim);
                travellerSkin.SetAlpha(open, undim);
                Vector3 eye = rig.transform.position, up = Upright.For(rig);
                foreach (Portrait p in portraits) moved |= Walk(p, eye, up);
                foreach (Traveller t in travellers) Travel(t, open, eye, up);
            }

            if (moved) ctx.Labels.MarkDirty();
        }

        void ShowBodies(bool on)
        {
            foreach (Portrait p in portraits) p.Figure.Shown = on;
            foreach (Traveller t in travellers) t.Figure.Shown = on;
        }

        static bool Walk(Portrait p, Vector3 eye, Vector3 up)
        {
            Vector3 top = p.Figure.Stand(GraphWarp.ToWorld(p.Data), (float)((FlowClock.Seconds * p.Figure.Pace + p.Phase) % 1), eye, up);
            if (p.Label == null || (p.Label.Data - top).sqrMagnitude < 1e-7f) return false;
            p.Label.Data = top;
            return true;
        }

        /// <summary>A traveller's moment: its steps are as long as the way it makes, and it fades at the ends and behind names.</summary>
        static void Travel(Traveller t, float alpha, Vector3 eye, Vector3 up)
        {
            HomininFigure f = t.Figure;
            float length = (float)(PeoplesFan.X(SetOut) - PeoplesFan.X(5.4e3)) * UnitsPerX;
            double cycles = FlowClock.Seconds * f.Pace * Brisk, rounds = cycles * f.Stride / length + t.Phase;
            float along = (float)(rounds - Math.Floor(rounds)), k = along * (t.Way.Length - 1);
            int i = Mathf.Min((int)k, t.Way.Length - 2);
            f.Fade(alpha * Mathf.Clamp01(along * 14) * Mathf.Clamp01((1 - along) * 14) * Mathf.Lerp(Behind, 1, Mathf.Lerp(t.Clear[i], t.Clear[i + 1], k - i)));
            f.Stand(GraphWarp.ToWorld(Vector3.Lerp(t.Way[i], t.Way[i + 1], k - i)), (float)((cycles + t.Phase * 7) % 1), eye, up);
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
            }

            ctx.Labels.MarkDirty();
        }
    }
}
