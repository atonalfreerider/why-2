using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The tab "Next year", the first of "What next": fifteen lines, each in a lane of its own, five to a tier. On the left a road of cut
    /// plates, one a year, drawn between the lowest and the highest of the years shown: what is known. Then a thin blade across all lanes,
    /// past which everything is guessed. From the last known plate three loose runs open to a gate, a cut frame that has the same height for
    /// every line and stands for "eight of ten". In a year of the past what came flies in: through the gate, or past it, and then it lies
    /// outside, dark, at the height where it came, tied to its gate. For the year to come the gates stand open and empty, and loose plates
    /// breathe in them. At the left the head of "Why" looks along the lanes. Every number is read from year.json
    /// (Tools/frontier/predict/year); what was worked out carries its sign.
    /// </summary>
    public sealed partial class NextYear : GraphLayer
    {
        public const string Path = "Data/frontier/year";

        /// <summary>Plates of what is known on a road: one for each year shown.</summary>
        const int Known = 15;

        /// <summary>The bodies of "Why": the head that looks is cut out of them.</summary>
        const string Bodies = "Data/frontier/person-bodies";

        /// <summary>Kind of a pick made here.</summary>
        public const string Kind = "yearline";

        /// <summary>After the river, whose stage this stands on.</summary>
        public override int Order => 57;

        public override IEnumerable<string> RequiredTexts => new[] { Path };

        public override IEnumerable<string> RequiredBytes => new[] { Bodies };

        // ------------------------------------------------------------------ the file

        sealed class File
        {
            public string score = "", first = "";
            public Line[] lines;
        }

        internal sealed class Line
        {
            public string id, name, full, unit, tier, kind, say, source, url;
            public double[][] years, past;
            public double? before, middle;
            public int beforeYear;
            public double[] fifty, eighty;

            [JsonIgnore] public readonly Dictionary<int, double> Value = new Dictionary<int, double>();
            [JsonIgnore] public readonly Dictionary<int, double[]> Guess = new Dictionary<int, double[]>(); // middle, low, high
            [JsonIgnore] public int Tier, Lane, Index;
            [JsonIgnore] public bool Log, Change;

            /// <summary>Its usual yearly change, in what its height is counted in.</summary>
            [JsonIgnore] public double Step = 1;

            /// <summary>So many years of the past in which what came fell outside the range, of so many; how far off the middle was, in the middle of all.</summary>
            [JsonIgnore] public int Outside, Tried;

            [JsonIgnore] public double Off = double.NaN;

            [JsonIgnore] public Color Color => Tier == 0 ? GraphStyle.Matter : Tier == 1 ? GraphStyle.Life : GraphStyle.Humans;

            public double F(double v) => Log ? Math.Log(v) : v;
        }

        static NextYear now;
        File file;
        Line[] lines;
        readonly Line[,] lane = new Line[3, 5];
        int first = 1980, next = 2027;

        /// <summary>There is something to show.</summary>
        public static bool Ready => now != null && now.built;

        /// <summary>The tab is the one that is open.</summary>
        public static bool Open => Ready && NextState.Yearly;

        /// <summary>The years the year line runs over here: the roads end at one of them, the loose plate is the year after.</summary>
        public static (int first, int last) Span => now == null ? (1980, 2026) : (now.first, now.next - 1);

        static string sentence = "";
        static int said = -1;

        public static string Sentence
        {
            get
            {
                if (now == null) return "";
                int year = now.Asked + 1;
                if (year == said) return sentence;
                said = year;
                return sentence = "<b><cspace=-0.04em><color=#FFFFFF>The next year, " + year.ToString(CultureInfo.InvariantCulture) + ".</color></cspace></b>";
            }
        }

        public static string Score => now?.file?.score ?? "";

        int Asked => Mathf.Clamp(FrontierState.YearOf(FrontierState.Year), first, next - 1);

        public override void Prepare(GraphContext ctx)
        {
            Skull(ctx.Bytes(Bodies));
            string text = ctx.Text(Path);
            if (string.IsNullOrEmpty(text)) return;
            file = JsonConvert.DeserializeObject<File>(text);
            if (file?.lines == null) return;
            List<Line> all = new List<Line>();
            int last = int.MinValue, earliest = int.MaxValue;
            foreach (Line l in file.lines)
            {
                l.Tier = l.tier == "matter" ? 0 : l.tier == "life" ? 1 : 2;
                foreach (double[] y in l.years ?? Array.Empty<double[]>()) l.Value[(int)y[0]] = y[1];
                if (l.before.HasValue) l.Value[l.beforeYear] = l.before.Value;
                foreach (double[] p in l.past ?? Array.Empty<double[]>())
                {
                    l.Guess[(int)p[0]] = new[] { p[1], p[2], p[3] };
                    last = Math.Max(last, (int)p[0]);
                    earliest = Math.Min(earliest, (int)p[0]);
                }

                // a line whose publisher names no open licence comes without its values
                if (l.Value.Count > 1) all.Add(l);
            }

            if (all.Count == 0 || last == int.MinValue) return;
            next = last + 1;
            first = earliest;
            foreach (Line l in all)
            {
                if (l.middle.HasValue && l.eighty != null) l.Guess[next] = new[] { l.middle.Value, l.eighty[0], l.eighty[1] };
                l.Log = l.kind == "amount";
                foreach (double v in l.Value.Values) l.Log &= v > 0;
                // an index, a sum of money or of power made is told by how it changes; a price, a count or a share by what it is
                string unit = l.unit ?? "";
                l.Change = unit.Contains("is 100") || unit.StartsWith("billions", StringComparison.Ordinal) || unit.StartsWith("terawatt", StringComparison.Ordinal);
                double sum = 0;
                int n = 0;
                foreach (KeyValuePair<int, double> y in l.Value)
                {
                    if (!l.Value.TryGetValue(y.Key - 1, out double was)) continue;
                    sum += Math.Abs(l.F(y.Value) - l.F(was));
                    n++;
                }

                l.Step = n > 0 && sum > 0 ? sum / n : 1;
                List<double> off = new List<double>();
                foreach (KeyValuePair<int, double[]> g in l.Guess)
                {
                    if (g.Key >= next || !l.Value.TryGetValue(g.Key, out double real)) continue;
                    l.Tried++;
                    if (real < g.Value[1] || real > g.Value[2]) l.Outside++;
                    off.Add(l.Log || l.Change ? Math.Abs(g.Value[0] / real - 1) * 100 : Math.Abs(g.Value[0] - real));
                }

                off.Sort();
                if (off.Count > 0) l.Off = 0.5 * (off[(off.Count - 1) / 2] + off[off.Count / 2]);
            }

            // on each terrace the line that fell most stands in front and lowest, the one that rose most at the back: they open like a fan
            for (int t = 0; t < 3; t++)
            {
                List<Line> mine = all.FindAll(l => l.Tier == t);
                mine.Sort((a, b) => Ends(a).CompareTo(Ends(b)));
                for (int i = 0; i < mine.Count && i < 5; i++)
                {
                    lane[t, i] = mine[i];
                    mine[i].Lane = i;
                }
            }

            List<Line> kept = new List<Line>();
            for (int t = 2; t >= 0; t--)
            {
                for (int i = 4; i >= 0; i--)
                {
                    if (lane[t, i] == null) continue;
                    lane[t, i].Index = kept.Count;
                    kept.Add(lane[t, i]);
                }
            }

            lines = kept.ToArray();
        }

        /// <summary>How high a road ends today, in its own steps.</summary>
        double Ends(Line l)
        {
            double from = Base(l, next - 1);
            return l.Guess.TryGetValue(next, out double[] g) ? (l.F(g[0]) - from) / l.Step : 0;
        }

        /// <summary>What heights are counted from when the roads end at a year: the first plate shown.</summary>
        static double Base(Line l, int year)
        {
            for (int y = year - Known + 1; y <= year; y++)
            {
                if (l.Value.TryGetValue(y, out double v)) return l.F(v);
            }

            return l.Guess.TryGetValue(year + 1, out double[] g) ? l.F(g[0]) : 0;
        }

        // ------------------------------------------------------------------ the picture

        // The whole tab is one flat picture that faces the first view, so that a lane and a gate are so many pixels high and no lane lies
        // nearer than another. It is laid out in the pixels of that view and only then put on the stage; its relief is what the facets need
        // to catch the light.

        /// <summary>The first view looks down a very little.</summary>
        const float Pitch = 4f;

        /// <summary>How high the screen is in units of the stage, in the plane of the picture.</summary>
        const float Screen6 = 6.6f;

        static readonly Vector3 Middle = new Vector3(0, 3.7f, 0.6f);

        /// <summary>A card, as wide as the panel makes it.</summary>
        const float CardWide = 392, NameSize = 15, HeaderSize = 14;

        /// <summary>The picture's measures in pixels of the first view, the foot of the screen 0.</summary>
        struct Room
        {
            public float Wide, High, Unit;
            public float Head, HeadHigh, HeadAt; // the head: its middle across, how long it is, its middle up
            public float Start, End, Slot;       // the roads
            public float Blade, Gate, GateWide, Past, Names;
            public float Foot, Top, Lane, Apart, Frame, Plate, Travel, Name; // lanes: their foot and top, height, the wider gap between tiers, the gate's height, a plate's half height
            public int Tiers;                    // how many tiers are shown
            public int Only;                     // the one tier that is shown, -1 all
        }

        bool built;
        Material solid, glass, behind, beam;
        Mesh roads, ray;
        Transform head, gem;
        MeshRenderer roadsR, headR, gemR, rayR;
        LabelSystem labels;
        readonly List<LabelSpec> specs = new List<LabelSpec>();
        LabelSpec[] names;
        LabelSpec known, guessed;
        Pick[] picks;
        float appear;
        bool shownLabels;

        Room room;
        float widest, carded = -1, cardTo;
        int shaped = -1;
        bool upright, walked;
        Transform picture;

        float Distance => Screen6 / (2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f));

        /// <summary>World units of one pixel of the first view.</summary>
        float Px => Screen6 / Mathf.Max(1, room.High);

        /// <summary>A place of the picture: across and up in pixels, and how far toward the viewer (also in pixels).</summary>
        Vector3 At(float x, float y, float near = 0) => new Vector3((x - 0.5f * room.Wide) * Px, (y - 0.5f * room.High) * Px, -near * Px);

        Vector3 World(float x, float y) => picture.TransformPoint(At(x, y));

        /// <summary>The first view of the tab: the picture, straight on.</summary>
        public static CameraPose Pose() => now != null && now.built
            ? new CameraPose { Target = NextStage.ToWorld(Middle), Yaw = 0, Pitch = Pitch, Distance = now.Distance }
            : NextStage.Opening();

        /// <summary>How much room the names take right of the gates, in pixels.</summary>
        float Widest()
        {
            if (widest > 0) return widest;
            foreach (Line l in lines)
            {
                for (int y = first; y < next; y++)
                {
                    Say(l, y, out string guess, out string result);
                    widest = Mathf.Max(widest, Mathf.Max(NextLayer.Em(guess), NextLayer.Em(result)));
                }
            }

            return widest;
        }

        /// <summary>Where everything stands, for this shape of screen and with so much of a card beside it (0 to 1).</summary>
        void Arrange()
        {
            upright = ScreenLayout.IsPortrait;
            shaped = ScreenLayout.Version;
            float u = UiFactory.CanvasScale, text = LabelSystem.UiScale, w = Mathf.Max(1, ScreenLayout.Width), h = Mathf.Max(1, ScreenLayout.Height);
            Room r = new Room { Wide = w, High = h, Unit = u, Tiers = 3, Only = -1 };
            r.Name = NameSize * text;
            float right;
            if (upright)
            {
                // on a phone the names stand over their roads, one line each, and a card takes the lower half: then only its tier is shown
                r.Top = h - (236 + 28 * carded) * u;
                r.Foot = 104 * u;
                if (carded > 0.5f && picked != null)
                {
                    r.Foot = 0.53f * h;
                    r.Tiers = 1;
                    r.Only = picked.Tier;
                }

                r.Head = 10 * u + 24 * u;
                r.HeadHigh = 50 * u;
                r.Start = 66 * u;
                right = w - 6 * u;
            }
            else
            {
                r.Top = h - (146 + (walked ? 66 : 28 * carded)) * u;
                r.Foot = 116 * u;
                r.HeadHigh = 132 * u;
                r.Head = 48 * u + 0.5f * r.HeadHigh;
                r.Start = r.Head + 0.5f * r.HeadHigh + 30 * u;
                right = w - 14 * u - carded * CardWide * u;
                r.Names = Widest() * r.Name + 20 * u;
            }

            float lanes = 5 * r.Tiers;
            r.Lane = (r.Top - r.Foot) / (lanes + 0.4f * (r.Tiers - 1));
            r.Apart = 0.4f * r.Lane;
            r.HeadAt = 0.5f * (r.Top + r.Foot);
            // the gate is two thirds of a lane, and never smaller than the eye can read
            r.Frame = Mathf.Min(Mathf.Max(r.Lane * 2f / 3f, (upright ? 44f : 34f * u)), 0.86f * r.Lane);
            r.Plate = Mathf.Max(3f, r.Lane * (upright ? 0.075f : 0.10f));
            // the roads have two parts of the room, the gap, the runs and the gates one
            float free = right - r.Start - r.Names, zone = upright ? 0.40f * free : free / 3f;
            r.End = r.Start + free - zone;
            r.Slot = (r.End - r.Start) / Known;
            r.Blade = r.End + 8 * u;
            r.GateWide = Mathf.Min(r.Frame * (upright ? 1.25f : 1.7f), 0.3f * zone);
            r.Gate = r.End + (upright ? 0.44f : 0.55f) * zone;
            r.Past = r.Gate + r.GateWide;
            r.Names = upright ? r.Start : r.End + zone + 4 * u;
            // the roads use the lane and never leave it; a name on a phone takes the top of it
            float name = upright ? 1.2f * r.Name : 0;
            r.Travel = Mathf.Max(2, 0.5f * (r.Lane - name) - r.Plate - 2.5f * u);
            room = r;
        }

        /// <summary>The middle of a lane: tiers from the foot (matter) to the top (mind), five lanes each.</summary>
        float LaneY(Line l)
        {
            int tier = room.Only < 0 ? l.Tier : 0;
            return room.Foot + (5 * tier + l.Lane + 0.5f) * room.Lane + tier * room.Apart;
        }

        bool Shows(Line l) => room.Only < 0 || room.Only == l.Tier;

        /// <summary>Where a road runs in its lane: its middle.</summary>
        float RoadY(Line l) => LaneY(l) - (upright ? 0.6f * room.Name : 0);

        float SlotX(float slot) => room.Start + (slot + 0.5f) * room.Slot;

        // ------------------------------------------------------------------ made once

        public override void Upload(GraphContext ctx)
        {
            now = null;
            said = -1;
            if (lines == null || NextStage.Transform == null) return;
            labels = ctx.Labels;
            Shader shader = Shader.Find("Why/NxRoad");
            Material Glass(string name, int queue, UnityEngine.Rendering.BlendMode to, UnityEngine.Rendering.CullMode cull)
            {
                Material m = new Material(shader) { name = name, renderQueue = queue };
                m.SetFloat("_Dst", (float)to);
                m.SetFloat("_ZWrite", 0);
                m.SetFloat("_Cull", (float)cull);
                return m;
            }

            solid = new Material(shader) { name = "Next year", renderQueue = 2100 };
            glass = Glass("Next year glass", 3100, UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha, UnityEngine.Rendering.CullMode.Back);
            behind = Glass("Next year glass, far side", 3095, UnityEngine.Rendering.BlendMode.One, UnityEngine.Rendering.CullMode.Front);
            beam = Glass("Next year beam", 3090, UnityEngine.Rendering.BlendMode.One, UnityEngine.Rendering.CullMode.Off);

            picture = new GameObject("Year picture").transform;
            picture.SetParent(NextStage.Transform, false);
            picture.localPosition = Middle;
            picture.localRotation = Quaternion.Euler(Pitch, 0, 0);

            roads = new Mesh { name = "Year lanes" };
            roads.MarkDynamic();
            ray = new Mesh { name = "Year beam" };
            ray.MarkDynamic();
            roadsR = Under(AddMesh("Year lanes", roads, solid));
            rayR = Under(AddMesh("Year beam", ray, beam));
            headR = Under(AddMesh("Year head", HeadMesh(), glass));
            headR.sharedMaterials = new[] { glass, behind };
            gemR = Under(AddMesh("Year mind", StoneMesh(), solid));
            head = headR.transform;
            gem = gemR.transform;
            gem.SetParent(head, false);

            names = new LabelSpec[lines.Length];
            picks = new Pick[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                Line l = lines[i];
                int k = i;
                specs.Add(names[i] = new LabelSpec
                {
                    Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = NameSize, Align = TextAlignmentOptions.Left, Candidates = false, Priority = 220 - i,
                    OnClick = () => FrontierState.Picked = picks[k]
                });
                picks[i] = new Pick { Kind = Kind, Id = l.id, Name = l.name, Data = l, Stand = () => Near(k), Reach = () => 0.4f * room.Lane * Px };
                FrontierPicks.Add(this, picks[i], 20, 0, float.PositiveInfinity, () => Open && NextStage.Alone && Shows(lines[k]), Mode.Next);
            }

            specs.Add(known = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = HeaderSize, Align = TextAlignmentOptions.Right, Candidates = false, Priority = 400, Color = new Color(0.74f, 0.77f, 0.84f) });
            specs.Add(guessed = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = HeaderSize, Align = TextAlignmentOptions.Left, Candidates = false, Priority = 401, Color = new Color(0.86f, 0.88f, 0.94f) });

            labels.Replace(this, specs);
            FrontierCards.Register(Kind, p => p.Data is Line l ? Card(l) : null);
            FrontierState.PickedChanged += Picked;
            FrontierMode.Changed += Turned;
            FrontierShots.Setting("tab", v =>
            {
                if (v == "year") NextState.OpenYear();
                else NextState.Choose(NextState.Chosen ?? NextState.Group);
            });
            FrontierShots.Setting("line", v =>
            {
                int k = Array.FindIndex(lines, x => x.id == v);
                if (v != "none" && k < 0) Debug.LogError($"[Why] frontier shots: nobody knows a line '{v}'");
                else FrontierState.Picked = k < 0 ? null : picks[k];
            });

            Allocate();
            now = this;
            built = true;
            first = Mathf.Min(first, next - 1);
            NextState.OpenYear();
            FrontierMode.Opening[(int)Mode.Next] = () => NextState.Yearly ? Pose() : NextStage.Opening();
            beamAt = Mathf.Max(0, Array.FindIndex(lines, l => l.id == file.first));
            Show(false);
        }

        MeshRenderer Under(MeshRenderer r)
        {
            r.transform.SetParent(picture, false);
            return r;
        }

        Line picked;

        void Picked(Pick p)
        {
            Line was = picked;
            picked = p?.Data as Line;
            if (picked != null) BeamTo(picked.Index);
            if (picked == was) return;
            cardTo = picked != null ? 1 : 0;
            // a phone does not slide its lanes about: it takes the other layout at once
            if (upright) shaped = -1;
            changed = true;
        }

        void Turned(Mode mode)
        {
            // a road has no place in the other ways of seeing
            if (mode != Mode.Next && FrontierState.Picked?.Data is Line) FrontierState.Picked = null;
        }

        /// <summary>The place of a lane nearest the pointer, so that its road and its gate can be pointed at.</summary>
        Vector3 Near(int index)
        {
            Camera cam = GraphRoot.Instance != null ? GraphRoot.Instance.Rig.Cam : null;
            UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
            Line l = lines[index];
            Road r = road15[index];
            Vector3 best = World(room.Gate + 0.5f * room.GateWide, LaneY(l));
            if (cam == null || mouse == null) return best;
            Vector2 at = mouse.position.ReadValue();
            float least = ((Vector2)cam.WorldToScreenPoint(best) - at).sqrMagnitude;
            for (int k = 0; k < Known; k++)
            {
                if (r.There[k] < 0.5f) continue;
                Vector3 world = World(SlotX(k), r.Y[k]);
                float d = ((Vector2)cam.WorldToScreenPoint(world) - at).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = world;
            }

            return best;
        }

        // ------------------------------------------------------------------ what a lane is at a year

        /// <summary>What a gate holds. All places are counted in ranges: 0 the lower post, 1 the upper one.</summary>
        struct Gated
        {
            public bool Told, Came, Inside;
            public float Guess, Low50, High50, Came01; // where the middle guess lies, half the time (NaN: not told), where it came
        }

        /// <summary>One lane as it is drawn: a height in pixels for every plate of its road, and its gate.</summary>
        sealed class Road
        {
            public readonly float[] Y = new float[Known], There = new float[Known];
            public readonly float[] WasY = new float[Known], WasThere = new float[Known];
            public Gated Gate, Was;
            public string Guess = "", Result = "";
        }

        readonly Road[] road15 = new Road[15];
        int year = int.MinValue;
        float since = 9;
        bool changed = true, landed, stepped;

        /// <summary>Seconds: the old gate closes into a plate and drops onto the road; the new one opens; what came flies in.</summary>
        const float Closes = 0.28f, Opens = 0.20f, Open0 = 0.14f, Fly0 = 0.28f, Flies = 0.30f, Settled = 1.1f;

        float Opening0 => stepped ? Open0 + 0.06f : 0;
        float Flight0 => stepped ? Fly0 + 0.04f : 0.14f;

        /// <summary>How high a value of a line stands in its lane: between the lowest and the highest of the years shown.</summary>
        static void Window(Line l, int to, out double low, out double high)
        {
            low = double.MaxValue;
            high = double.MinValue;
            for (int y = to - Known + 1; y <= to; y++)
            {
                if (!l.Value.TryGetValue(y, out double v)) continue;
                double f = l.F(v);
                low = Math.Min(low, f);
                high = Math.Max(high, f);
            }
        }

        /// <summary>The heights of every road for the years up to one.</summary>
        void Heights()
        {
            foreach (Line l in lines)
            {
                Road r = road15[l.Index];
                Window(l, year, out double low, out double high);
                float middle = RoadY(l), last = middle;
                for (int k = 0; k < Known; k++)
                {
                    bool has = l.Value.TryGetValue(year - Known + 1 + k, out double v);
                    r.There[k] = has ? 1 : 0;
                    if (has) last = high - low > 1e-9 ? middle + (float)((l.F(v) - low) / (high - low) * 2 - 1) * room.Travel : middle;
                    r.Y[k] = last;
                }
            }
        }

        void Turn(int to, bool at)
        {
            // one year on, the gate that stood closes into the newest plate of the road
            stepped = !at && year != int.MinValue && to == year + 1;
            foreach (Road r in road15)
            {
                Array.Copy(r.Y, r.WasY, Known);
                Array.Copy(r.There, r.WasThere, Known);
                r.Was = r.Gate;
            }

            year = to;
            since = at ? 9 : 0;
            landed = false;
            Heights();
            foreach (Line l in lines)
            {
                Road r = road15[l.Index];
                Gated g = new Gated { Low50 = float.NaN, High50 = float.NaN };
                if (l.Guess.TryGetValue(to + 1, out double[] guess))
                {
                    double low = l.F(guess[1]), wide = l.F(guess[2]) - low;
                    float In(double v) => wide > 1e-12 ? (float)((l.F(v) - low) / wide) : 0.5f;
                    g.Told = true;
                    g.Guess = In(guess[0]);
                    // half the time is told only for the year to come: year.json has no more
                    if (to + 1 >= next && l.fifty != null)
                    {
                        g.Low50 = In(l.fifty[0]);
                        g.High50 = In(l.fifty[1]);
                    }

                    if (to + 1 < next && l.Value.TryGetValue(to + 1, out double real))
                    {
                        g.Came = true;
                        g.Came01 = In(real);
                        g.Inside = real >= guess[1] && real <= guess[2];
                    }
                }

                r.Gate = g;
                Say(l, to, out r.Guess, out r.Result);
            }

            changed = true;
        }

        /// <summary>What stands at a lane's end when the roads end at a year: what was guessed for the next, and, once it is there, what came.</summary>
        void Say(Line l, int to, out string guess, out string result)
        {
            double prior = l.Value.TryGetValue(to, out double p) ? p : double.NaN;
            bool told = l.Guess.TryGetValue(to + 1, out double[] g);
            if (to + 1 >= next) guess = l.name + ": " + l.say;
            else if (!told) guess = l.name;
            else guess = l.name + ": \u2248 " + Words(l, g[0], prior) + ", " + Range(l, g[1], g[2], prior);
            result = guess;
            if (!told || to + 1 >= next || !l.Value.TryGetValue(to + 1, out double real)) return;
            result = real >= g[1] && real <= g[2] ? l.name + ": came " + Words(l, real, prior) + ", inside" : l.name + ": came " + Words(l, real, prior) + ", not " + Range(l, g[1], g[2], prior);
        }

        // ------------------------------------------------------------------ numbers

        static readonly CultureInfo plain = CultureInfo.InvariantCulture;

        /// <summary>A value as one says it: what it is, or for what is told by its change, how far up or down from the year before.</summary>
        static string Words(Line l, double v, double prior)
        {
            if (l.Change && !double.IsNaN(prior) && prior != 0)
            {
                double share = 100 * (v / prior - 1);
                string n = Math.Abs(share).ToString(Math.Abs(share) < 9.95 ? "0.0" : "0", plain);
                return n == "0.0" ? "no change" : (share > 0 ? "up " : "down ") + n + "%";
            }

            return Head(l) + Bare(l, v) + Tail(l, v);
        }

        static string Range(Line l, double low, double high, double prior)
        {
            if (l.Change && !double.IsNaN(prior) && prior != 0) return Signed(low, prior) + " to " + Signed(high, prior) + "%";
            return Head(l) + Bare(l, low) + " to " + Head(l) + Bare(l, high);
        }

        static string Signed(double v, double prior)
        {
            double share = 100 * (v / prior - 1);
            string n = Math.Abs(share).ToString(Math.Abs(share) < 9.95 ? "0.0" : "0", plain);
            return (n == "0.0" ? "" : share > 0 ? "+" : "\u2212") + n;
        }

        static string Head(Line l) => (l.unit ?? "").Contains("$") || (l.unit ?? "").Contains("dollar") && !l.Change ? "$" : "";

        static string Bare(Line l, double v)
        {
            string u = l.unit ?? "";
            if (u == "million") return (v / 1000).ToString("0.00", plain);
            if (u.Contains("Celsius")) return (v >= 0 ? "+" : "\u2212") + Math.Abs(v).ToString("0.00", plain);
            if (u == "children") return v.ToString("0.00", plain);
            if (u == "years" || u.StartsWith("percent", StringComparison.Ordinal)) return v.ToString("0.0", plain);
            return v.ToString(Math.Abs(v) >= 100 ? "#,0" : "0.#", plain);
        }

        /// <summary>What it is counted in, where that is short.</summary>
        static string Tail(Line l, double v)
        {
            string u = l.unit ?? "";
            if (u == "million") return " billion";
            if (u.Contains("Celsius")) return " \u00B0C";
            if (u.StartsWith("percent", StringComparison.Ordinal)) return "%";
            if (u == "years") return " years";
            if (u == "parts per million") return " ppm";
            return "";
        }

        /// <summary>A value with all it is counted in, for the card.</summary>
        static string Full(Line l, double v)
        {
            string u = l.unit ?? "", t = Tail(l, v);
            if (t.Length > 0) return Bare(l, v) + t;
            if (Head(l).Length > 0) return "$" + Bare(l, v) + (u.StartsWith("billions", StringComparison.Ordinal) ? " bn" : "");
            return Bare(l, v) + (u.StartsWith("terawatt", StringComparison.Ordinal) ? " TWh" : "");
        }

        Card Card(Line l)
        {
            int at = Asked, then = at + 1;
            Card card = new Card { Title = l.name, Subtitle = l.full + ", " + l.unit, Accent = l.Color };
            if (l.Value.TryGetValue(at, out double known)) card.Row(at.ToString(plain) + ", measured", Full(l, known));
            else if (l.before.HasValue) card.Row(l.beforeYear.ToString(plain) + ", newest", Full(l, l.before.Value));
            if (l.Guess.TryGetValue(then, out double[] g))
            {
                card.Row(then.ToString(plain) + ", middle guess", "\u2248 " + Full(l, g[0]));
                if (then == next && l.fifty != null) card.Row("Half the time", "\u2248 " + Bare(l, l.fifty[0]) + " to " + Full(l, l.fifty[1]));
                card.Row("8 times in 10", "\u2248 " + Bare(l, g[1]) + " to " + Full(l, g[2]));
                if (then < next && l.Value.TryGetValue(then, out double real)) card.Row(then.ToString(plain) + ", came", "<color=#FFFFFF>" + Full(l, real) + "</color>");
            }

            if (l.Tried > 0)
            {
                card.Row("Outside its range", l.Outside.ToString(plain) + " of " + l.Tried.ToString(plain) + " years");
                if (!double.IsNaN(l.Off))
                {
                    string off = l.Log || l.Change ? l.Off.ToString(l.Off < 9.95 ? "0.0" : "0", plain) + "%" : Bare(l, l.Off).TrimStart('+') + Tail(l, l.Off);
                    card.Row("Middle off by", off);
                }
            }

            string host = Uri.TryCreate(l.url, UriKind.Absolute, out Uri link) ? " (" + link.Host + ")" : "";
            card.Source = l.source + host;
            return card;
        }

        // ------------------------------------------------------------------ plates

        /// <summary>What a corner is part of, as the shader knows it.</summary>
        const int Plate = 1, Loose = 2, Run = 3, Real = 4, Missed = 5, HeadGlass = 6, Gem = 7, Beam = 8, Frame = 9, Blade = 10, Tie = 11;

        /// <summary>The tier of what belongs to none: the blade.</summary>
        const int Pale = 3;

        Vector3[] places;
        Vector4[] corners, turns, more;
        int[] order;
        int count;

        void Allocate()
        {
            for (int i = 0; i < road15.Length; i++) road15[i] = new Road();
            const int most = 30000;
            places = new Vector3[most];
            corners = new Vector4[most];
            turns = new Vector4[most];
            more = new Vector4[most];
            order = new int[most];
            for (int i = 0; i < most; i++) order[i] = i;
        }

        /// <summary>When the loose plate that is being cut breathes, 0 to 1.</summary>
        float breath;

        /// <summary>One facet. lit: 1 for each side (opposite corner a, b, c) that is lit.</summary>
        void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 lit, int kind, int road, float tier, float bright)
        {
            if (count + 3 > places.Length) return;
            float chance = Mathf.Repeat(0.6180339f * (count / 3) + 0.13f * road, 1), along = (a.x + b.x + c.x) / 3;
            // all facets of a loose plate breathe as one
            if (kind == Loose) chance = breath;
            places[count] = a;
            places[count + 1] = b;
            places[count + 2] = c;
            for (int k = 0; k < 3; k++)
            {
                corners[count + k] = new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, kind);
                turns[count + k] = new Vector4(lit.x, lit.y, lit.z, road);
                more[count + k] = new Vector4(chance, along, tier + 0.008f, bright);
            }

            count += 3;
        }

        /// <summary>
        /// A cut plate, an arrowhead toward the years: a notch behind, a point ahead, and along its middle a ridge that stands toward
        /// the eye, so that its upper faces catch the light and the lower ones do not. x its middle, half its half length, thick its half
        /// height; y0, y and y1 how high its two ends and its middle stand. All in pixels.
        /// </summary>
        void Cut(float x, float y0, float y, float y1, float half, float thick, int kind, int road, float tier, float bright, float outline = 1)
        {
            float point = Mathf.Min(1.3f * thick, 0.45f * half), rise = 0.9f * thick;
            Vector3 tail = At(x - half + point, y0), tl = At(x - half, y0 + thick), bl = At(x - half, y0 - thick), nose = At(x + half, y1),
                tr = At(x + half - point, y1 + thick), br = At(x + half - point, y1 - thick), a = At(x - 0.45f * half, 0.6f * y0 + 0.4f * y, rise),
                b = At(x + 0.45f * half, 0.6f * y1 + 0.4f * y, rise);
            float e = outline;
            Facet(tl, tr, b, new Vector3(0, 0, e), kind, road, tier, bright);
            Facet(tl, b, a, Vector3.zero, kind, road, tier, bright * 0.90f);
            Facet(bl, a, b, Vector3.zero, kind, road, tier, bright * 0.92f);
            Facet(bl, b, br, new Vector3(0, e * 0.7f, 0), kind, road, tier, bright);
            Facet(tl, a, tail, new Vector3(0, e * 0.6f, 0), kind, road, tier, bright * 1.05f);
            Facet(tail, a, bl, new Vector3(0, e * 0.6f, 0), kind, road, tier, bright * 0.80f);
            Facet(tr, nose, b, new Vector3(0, 0, e), kind, road, tier, bright * 1.12f);
            Facet(b, nose, br, new Vector3(e * 0.7f, 0, 0), kind, road, tier, bright * 0.86f);
        }

        /// <summary>A short cut bar: four faces round a ridge.</summary>
        void Bar(float x0, float y0, float x1, float y1, int kind, int road, float tier, float bright, float near = 0)
        {
            float thin = Mathf.Min(x1 - x0, y1 - y0);
            Vector3 a = At(x0, y0, near), b = At(x1, y0, near), c = At(x1, y1, near), d = At(x0, y1, near), m = At(0.5f * (x0 + x1), 0.5f * (y0 + y1), near + 0.6f * thin);
            Facet(m, a, b, new Vector3(1, 0, 0), kind, road, tier, bright * 0.80f);
            Facet(m, b, c, new Vector3(1, 0, 0), kind, road, tier, bright * 0.92f);
            Facet(m, c, d, new Vector3(1, 0, 0), kind, road, tier, bright * 1.12f);
            Facet(m, d, a, new Vector3(1, 0, 0), kind, road, tier, bright);
        }

        /// <summary>A thread from one place to another.</summary>
        void Thread(float x0, float y0, float x1, float y1, float wide, int road, float tier, float bright)
        {
            Vector2 way = new Vector2(x1 - x0, y1 - y0).normalized;
            float ax = -way.y * 0.5f * wide, ay = way.x * 0.5f * wide;
            Vector3 a = At(x0 + ax, y0 + ay), b = At(x1 + ax, y1 + ay), c = At(x1 - ax, y1 - ay), d = At(x0 - ax, y0 - ay);
            Facet(a, b, c, Vector3.zero, Tie, road, tier, bright);
            Facet(a, c, d, Vector3.zero, Tie, road, tier, bright);
        }

        static float Smooth(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3 - 2 * t);
        }

        // ------------------------------------------------------------------ the gate

        /// <summary>A sill of a gate: cut to a point at both ends, so that it stands out past its jambs; four faces round a ridge.</summary>
        void Sill(float x0, float x1, float y, float thick, int road, float tier, float bright)
        {
            float over = 1.3f * thick, h = 0.5f * thick;
            Vector3 l = At(x0 - over, y), r = At(x1 + over, y), a = At(x0, y + h), b = At(x1, y + h), c = At(x1, y - h), d = At(x0, y - h),
                m = At(x0 + 0.35f * (x1 - x0), y, 0.7f * thick), n = At(x0 + 0.65f * (x1 - x0), y, 0.7f * thick);
            Vector3 along = new Vector3(0, 0, 1);
            Facet(a, b, n, along, Frame, road, tier, bright * 1.10f);
            Facet(a, n, m, Vector3.zero, Frame, road, tier, bright * 1.18f);
            Facet(d, m, n, Vector3.zero, Frame, road, tier, bright * 0.85f);
            Facet(d, n, c, new Vector3(0, 1, 0), Frame, road, tier, bright * 0.80f);
            Facet(l, a, m, new Vector3(0, 0, 1), Frame, road, tier, bright * 1.05f);
            Facet(l, m, d, new Vector3(1, 0, 0), Frame, road, tier, bright * 0.75f);
            Facet(b, r, n, new Vector3(0, 0, 1), Frame, road, tier, bright * 1.25f);
            Facet(n, r, c, new Vector3(1, 0, 0), Frame, road, tier, bright * 0.90f);
        }

        /// <summary>
        /// The frame: as high as eight of ten, a sill for the lower post and one for the upper. The middle guess is a notch in both
        /// jambs; where half the time is told, the jambs are stronger along it.
        /// </summary>
        void Gates(Line l, in Gated g, float y, float high, float wide, float shade, bool full)
        {
            float u = room.Unit, x0 = room.Gate + 0.5f * (room.GateWide - wide), x1 = x0 + wide, low = y - 0.5f * high, top = y + 0.5f * high,
                thick = Mathf.Max(2.6f * u, 0.11f * room.Frame);
            int i = l.Index;
            // the sills lie inside the height: their outer faces are the posts
            Sill(x0 + 0.3f * thick, x1 - 0.3f * thick, low + 0.5f * thick, thick, i, l.Tier, shade);
            Sill(x0 + 0.3f * thick, x1 - 0.3f * thick, top - 0.5f * thick, thick, i, l.Tier, shade * 1.1f);
            if (high < 2.5f * thick) return;
            Bar(x0, low + 0.8f * thick, x0 + 0.75f * thick, top - 0.8f * thick, Frame, i, l.Tier, shade * 0.60f);
            Bar(x1 - 0.75f * thick, low + 0.8f * thick, x1, top - 0.8f * thick, Frame, i, l.Tier, shade * 0.60f);
            if (!full) return;
            if (!float.IsNaN(g.Low50))
            {
                // half the time: the jambs twice as strong along it
                float a = low + Mathf.Clamp01(g.Low50) * high, b = low + Mathf.Clamp01(g.High50) * high;
                Bar(x0 - 0.5f * thick, a, x0 + 1.15f * thick, b, Frame, i, l.Tier, shade * 1.2f, 0.3f * thick);
                Bar(x1 - 1.15f * thick, a, x1 + 0.5f * thick, b, Frame, i, l.Tier, shade * 1.2f, 0.3f * thick);
                return;
            }

            // where the middle guess lay: a thin line across the gate
            float at = low + Mathf.Clamp(g.Guess, 0.06f, 0.94f) * high;
            Thread(x0 + 0.75f * thick, at, x1 - 0.75f * thick, at, 1.2f * u, i, l.Tier, shade * 0.62f);
        }

        /// <summary>For the year to come the gate is open: a few loose plates breathe in it, thickest at the middle guess.</summary>
        void Breathing(Line l, in Gated g, float y, float shade, float grow)
        {
            float high = room.Frame * grow, low = y - 0.5f * high, x = room.Gate + 0.5f * room.GateWide, w = room.GateWide, thick = room.Plate;
            void One(float at, float aside, float half, float thin, float bright, float lean)
            {
                float middle = low + at * high;
                breath = Mathf.Repeat(0.6180339f * l.Index + at, 1);
                Cut(x + aside * w, middle - lean * thick, middle, middle + lean * thick, half * w * grow, thin * thick * grow, Loose, l.Index, l.Tier, shade * bright);
            }

            float m = Mathf.Clamp(g.Guess, 0.30f, 0.70f), turn = (Mathf.Repeat(l.Index * 0.618f, 1) - 0.5f) * 0.45f;
            One(m, -0.03f, 0.30f, 0.95f, 1.35f, turn);
            One(0.16f, 0.18f, 0.12f, 0.46f, 0.80f, -turn);
            One(0.84f, -0.17f, 0.12f, 0.46f, 0.80f, -0.6f * turn);
        }

        /// <summary>Where a lane's road stops: its last plate, the right end of it. False: it has none.</summary>
        bool RoadEnd(Road r, out float x, out float y)
        {
            for (int k = Known - 1; k >= 0; k--)
            {
                if (r.There[k] < 0.5f) continue;
                x = SlotX(k) + 0.47f * room.Slot;
                y = r.Y[k];
                return true;
            }

            x = y = 0;
            return false;
        }

        /// <summary>The heights the three runs arrive at: the lower post, the middle guess, the upper post.</summary>
        float Arrives(in Gated g, float y, int run) => y + ((run == 0 ? 0 : run == 2 ? 1 : Mathf.Clamp01(g.Guess)) - 0.5f) * room.Frame;

        static int Nearest(in Gated g)
        {
            float low = Mathf.Abs(g.Came01), middle = Mathf.Abs(g.Came01 - Mathf.Clamp01(g.Guess)), top = Mathf.Abs(g.Came01 - 1);
            return low < middle && low < top ? 0 : top < middle ? 2 : 1;
        }

        /// <summary>The road opens: three loose, thin runs of plates from its end to the gate.</summary>
        void Runs3(Line l, in Gated g, float x, float y, float gateY, float shade, float grow, int lit)
        {
            const int Pieces = 5;
            float from = Mathf.Max(x, room.Blade + 2 * room.Unit), to = room.Gate - 6 * room.Unit, span = to - from;
            for (int run = 0; run < 3; run++)
            {
                float end = Arrives(g, gateY, run), bright = lit < 0 ? run == 1 ? 0.95f : 0.70f : run == lit ? 1.45f : 0.26f;
                for (int k = 0; k < Pieces; k++)
                {
                    float t = (k + 0.55f) / Pieces;
                    if (t > grow) break;
                    // shorter and thinner the farther they are: the gaps widen
                    float half = 0.5f * span / Pieces * (0.84f - 0.36f * t), thin = room.Plate * (0.60f - 0.22f * t), at = from + span * t;
                    float H(float s) => Mathf.Lerp(y, end, Smooth(s));
                    float d = half / span;
                    Cut(at, H(t - d), H(t), H(t + d), half, thin, Run, l.Index, l.Tier, shade * bright, lit == run ? 1 : 0.35f);
                }
            }
        }

        /// <summary>Where what came lies when it has flown in: in the gate where it came inside, else beside it and past it.</summary>
        void Spot(in Gated g, float gateY, out float x, out float y, out float half, out float thick)
        {
            float u = room.Unit, high = room.Frame, low = gateY - 0.5f * high;
            if (g.Inside)
            {
                x = room.Gate + 0.5f * room.GateWide;
                y = low + Mathf.Clamp01(g.Came01) * high;
                half = 0.36f * room.GateWide;
                thick = 1.15f * room.Plate;
                return;
            }

            bool over = g.Came01 > 0.5f;
            float far = over ? g.Came01 - 1 : -g.Came01;
            thick = 0.85f * room.Plate;
            half = 0.40f * room.GateWide;
            float off = thick + 2.5f * u + Mathf.Clamp01(far) * Mathf.Max(3 * u, 0.5f * (room.Lane - high));
            y = gateY + (over ? 1 : -1) * (0.5f * high + off);
            // what came above lies nearer the gate than what came below, so that neighbours do not meet
            x = room.Past + (upright ? 3 * u : 7 * u) + half + (over ? 0 : upright ? 0.35f * half : 1.9f * half);
        }

        /// <summary>What came: a plate, whole in the gate; outside it dark with a white edge, tied to its gate; far outside broken in two.</summary>
        void Arrived(Line l, in Gated g, float gateY, float shade, float tied)
        {
            Spot(g, gateY, out float x, out float y, out float half, out float thick);
            if (g.Inside)
            {
                Cut(x, y, y, y, half, thick, Real, l.Index, l.Tier, shade * 1.75f);
                return;
            }

            bool over = g.Came01 > 0.5f;
            float post = gateY + (over ? 0.5f : -0.5f) * room.Frame;
            if (tied > 0) Thread(room.Past, post, Mathf.Lerp(room.Past, x - half, tied), Mathf.Lerp(post, y, tied), 2.0f * room.Unit, l.Index, l.Tier, shade * 1.15f);
            if ((over ? g.Came01 - 1 : -g.Came01) <= 1)
            {
                Dark(x, y, y, half, thick, l, shade);
                return;
            }

            // more than one range outside: at the edge of the lane, broken in two
            float piece = 0.43f * half, step = 0.8f * thick * (over ? 1 : -1);
            Dark(x - half + piece, y - step, y - 0.3f * step, piece, thick, l, shade);
            Dark(x + half - piece + 2 * room.Unit, y + 0.3f * step, y + step, piece, thick, l, shade);
        }

        /// <summary>A plate that was missed: dark in its own colour, and round it a thin edge of white.</summary>
        void Dark(float x, float y0, float y1, float half, float thick, Line l, float shade)
        {
            float point = Mathf.Min(1.3f * thick, 0.45f * half), wide = 1.3f * room.Unit;
            Cut(x, y0, 0.5f * (y0 + y1), y1, half, thick, Missed, l.Index, l.Tier, shade, 0);
            void Rim(float ax, float ay, float bx, float by) => Thread(ax, ay, bx, by, wide, l.Index, Pale, shade * 0.95f);
            Rim(x - half, y0 + thick, x + half - point, y1 + thick);
            Rim(x + half - point, y1 + thick, x + half, y1);
            Rim(x + half, y1, x + half - point, y1 - thick);
            Rim(x + half - point, y1 - thick, x - half, y0 - thick);
            Rim(x - half, y0 - thick, x - half + point, y0);
            Rim(x - half + point, y0, x - half, y0 + thick);
        }

        /// <summary>What came on its way: along the nearest run to the gate, and through it or past it.</summary>
        void Flying(Line l, in Gated g, float x, float y, float gateY, float shade, float t)
        {
            Spot(g, gateY, out float tx, out float ty, out float half, out float thick);
            float end = Arrives(g, gateY, Nearest(g)), gate = room.Gate - 3 * room.Unit;
            const float There = 0.6f;
            float px, py;
            if (t < There)
            {
                float s = t / There;
                px = Mathf.Lerp(x, gate, s);
                py = Mathf.Lerp(y, end, Smooth(s));
            }
            else
            {
                float s = Smooth((t - There) / (1 - There));
                px = Mathf.Lerp(gate, tx, s);
                py = Mathf.Lerp(end, ty, s);
            }

            float size = 0.45f + 0.55f * Smooth(t);
            Cut(px, py, py, py, half * size, thick * size, Real, l.Index, l.Tier, shade * 1.7f);
        }

        /// <summary>A piece of the blade: long and pointed at both ends, a ridge toward the eye, so that one side of it is lit.</summary>
        void Edge(float x, float foot, float top, float half)
        {
            float mid = Mathf.Lerp(foot, top, 0.38f), inset = 0.10f * (top - foot);
            Vector3 a = At(x, top + 1), b = At(x + half, top - inset), c = At(x + half, foot + inset), d = At(x, foot - 1), e = At(x - half, foot + inset), f = At(x - half, top - inset),
                m = At(x, mid, 1.6f * half);
            Vector3 rim = new Vector3(1, 0, 0);
            Facet(m, f, a, rim, Blade, 15, Pale, 1.05f);
            Facet(m, e, f, rim, Blade, 15, Pale, 1.0f);
            Facet(m, d, e, rim, Blade, 15, Pale, 0.9f);
            Facet(m, a, b, rim, Blade, 15, Pale, 0.62f);
            Facet(m, b, c, rim, Blade, 15, Pale, 0.55f);
            Facet(m, c, d, rim, Blade, 15, Pale, 0.5f);
        }

        // ------------------------------------------------------------------ all of it

        void Build()
        {
            changed = false;
            count = 0;
            float u = room.Unit, slot = room.Slot;
            bool closing = stepped && since < Closes;
            float closed = Smooth(since / Closes);
            float open = Smooth((since - Opening0) / Opens), fly = Mathf.Clamp01((since - Flight0) / Flies);
            foreach (Line l in lines)
            {
                if (!Shows(l)) continue;
                Road r = road15[l.Index];
                float shade = picked == null || picked == l ? 1 : 0.42f, gateY = LaneY(l);

                // ---- what is known: closed, edge to edge
                Array.Copy(r.Y, shownY, Known);
                Array.Copy(r.There, shownThere, Known);
                float slide = 0;
                if (closing)
                {
                    slide = slot * (1 - closed);
                    for (int k = 0; k < Known - 1; k++)
                    {
                        if (r.WasThere[k + 1] > 0.5f && r.There[k] > 0.5f) shownY[k] = Mathf.Lerp(r.WasY[k + 1], r.Y[k], closed);
                    }
                }

                for (int k = 0; k < Known; k++)
                {
                    // the newest plate is the gate that closed, and still on its way
                    if (shownThere[k] < 0.5f || closing && k == Known - 1 && r.Was.Came) continue;
                    float y = shownY[k], y0 = k > 0 && shownThere[k - 1] > 0.5f ? 0.5f * (y + shownY[k - 1]) : y, y1 = k < Known - 1 && shownThere[k + 1] > 0.5f ? 0.5f * (y + shownY[k + 1]) : y;
                    // the newest year is the brightest: what stands on firm ground now
                    Cut(SlotX(k) + slide, y0, y, y1, 0.47f * slot, room.Plate, Plate, l.Index, l.Tier, shade * (0.76f + 0.36f * Mathf.Pow(k / (Known - 1f), 2)));
                }

                if (closing && r.WasThere[0] > 0.5f && closed < 0.9f)
                {
                    // the oldest year leaves
                    Cut(SlotX(-closed), r.WasY[0], r.WasY[0], r.WasY[0], 0.47f * slot * (1 - closed), room.Plate * (1 - closed), Plate, l.Index, l.Tier, shade * 0.5f);
                }

                if (closing && r.Was.Told)
                {
                    // the gate that stood closes to a plate, and that drops onto the end of the road
                    float shut = Smooth(since / (0.55f * Closes)), drop = Smooth((since - 0.3f * Closes) / (0.7f * Closes));
                    float fx = room.Gate + 0.5f * room.GateWide, fy = gateY, fh = 0.4f * room.GateWide, ft = 0.9f * room.Plate;
                    if (r.Was.Came) Spot(r.Was, gateY, out fx, out fy, out fh, out ft);
                    if (shut < 1) Gates(l, r.Was, Mathf.Lerp(gateY, fy, shut), room.Frame * (1 - shut), room.GateWide * (1 - 0.25f * shut), shade * (1 - 0.3f * shut), false);
                    if (r.Was.Came && r.There[Known - 1] > 0.5f)
                    {
                        float x = Mathf.Lerp(fx, SlotX(Known - 1), drop), y = Mathf.Lerp(fy, r.Y[Known - 1], drop);
                        Cut(x, y, y, y, Mathf.Lerp(fh, 0.47f * slot, drop), Mathf.Lerp(ft, room.Plate, drop), Real, l.Index, l.Tier, shade * 1.6f);
                    }
                }

                // ---- what is guessed: the runs, the gate, and what came
                Gated g = r.Gate;
                if (!g.Told || open <= 0) continue;
                bool there = RoadEnd(r, out float ex, out float ey);
                bool down = g.Came && fly >= 1;
                if (there && !closing) Runs3(l, g, ex, ey, gateY, shade, open, down ? Nearest(g) : -1);
                Gates(l, g, gateY, room.Frame * open, room.GateWide, shade * (down && !g.Inside ? 0.85f : 0.95f), open >= 1);
                if (!g.Came && year + 1 >= next) Breathing(l, g, gateY, shade, open);
                if (!g.Came || since < Flight0) continue;
                if (fly < 1) Flying(l, g, there ? ex : room.End, there ? ey : gateY, gateY, shade, fly);
                else Arrived(l, g, gateY, shade, Smooth((since - Flight0 - Flies) / 0.2f));
            }

            // ---- the edge: this side is known, that side is guessed
            for (int tier = 0; tier < room.Tiers; tier++)
            {
                for (int i = 0; i < 5; i++)
                {
                    float foot = room.Foot + (5 * tier + i) * room.Lane + tier * room.Apart, top = foot + room.Lane;
                    if (i == 4 && tier < room.Tiers - 1) top += room.Apart;
                    // on a phone the names run across it
                    if (upright) top = foot + room.Lane - 1.25f * room.Name;
                    Edge(room.Blade, foot, top, 3.2f * u);
                }
            }

            roads.Clear(true);
            roads.SetVertices(places, 0, count);
            roads.SetUVs(0, corners, 0, count);
            roads.SetUVs(1, turns, 0, count);
            roads.SetUVs(2, more, 0, count);
            roads.SetTriangles(order, 0, count, 0, false);
            roads.bounds = new Bounds(Vector3.zero, new Vector3(60, 30, 20));
        }

        readonly float[] shownY = new float[Known], shownThere = new float[Known];

        // ------------------------------------------------------------------ the head

        /// <summary>The middle of the skull of "Why" and where its mind sits, metres of a body that stands.</summary>
        static readonly Vector3 Pivot = new Vector3(0, 1.634f, 0.064f), Within = new Vector3(0, 1.634f, 0.054f);

        /// <summary>How long that head is from the back of the skull to the tip of the nose.</summary>
        const float SkullLong = 0.246f;

        Vector3[] skull, skullLit;

        /// <summary>
        /// The head of "Why": the panes of glass of the fine body that stands (Tools/frontier/person_bodies.py), brow, nose and chin. Lit
        /// are the ridges the tool names, and where the form turns seen from where one sees it here. Runs while loading.
        /// </summary>
        void Skull(byte[] file)
        {
            if (file == null) return;
            int length = BitConverter.ToInt32(file, 0), start = 4 + length;
            JObject header = JObject.Parse(Encoding.UTF8.GetString(file, 4, length));
            int At(string name) => start + (int)header["arrays"][name]["at"];
            int Many(string name, int axis) => (int)header["arrays"][name]["shape"][axis];
            string[] poses = header["poses"].ToObject<string[]>();
            float[][] box = header["box"].ToObject<float[][]>();
            Vector3 low = new Vector3(box[0][0], box[0][1], box[0][2]), size = (new Vector3(box[1][0], box[1][1], box[1][2]) - low) / 65535f;
            int pose = Mathf.Max(0, Array.IndexOf(poses, "stand")), points = Many("cutPos0", 1), facets = Many("cutTri0", 0);
            int pos = At("cutPos0"), tri = At("cutTri0"), what = At("cutFacet0"), ridge = At("cutRidge0");
            int Corner(int t, int k) => BitConverter.ToUInt16(file, tri + 2 * (3 * t + k));
            Vector3 Point(int i)
            {
                int a = pos + 6 * (pose * points + i);
                return new Vector3(low.x + size.x * BitConverter.ToUInt16(file, a), low.y + size.y * BitConverter.ToUInt16(file, a + 2), low.z + size.z * BitConverter.ToUInt16(file, a + 4)) - Pivot;
            }

            // the glass of the skull, and the neck it stands on; not one of the shards that stand off
            List<int> own = new List<int>();
            for (int t = 0; t < facets; t++)
            {
                if ((file[what + 2 * t] & 8) != 0) continue;
                bool neck = true;
                for (int k = 0; k < 3; k++)
                {
                    Vector3 p = Point(Corner(t, k)) + Pivot;
                    neck &= p.y > 1.43f && Mathf.Abs(p.x) < 0.1f;
                }

                // (not the collar, which lies flat round its foot)
                if (neck)
                {
                    float low1 = Point(Corner(t, 0)).y, high1 = low1;
                    for (int k = 1; k < 3; k++)
                    {
                        low1 = Mathf.Min(low1, Point(Corner(t, k)).y);
                        high1 = Mathf.Max(high1, Point(Corner(t, k)).y);
                    }

                    neck = high1 - low1 > 0.02f;
                }

                if (neck || (file[what + 2 * t] & 4) != 0) own.Add(t);
            }

            Vector3 eye = Quaternion.Inverse(Quaternion.Euler(0, Turned3, 0)) * Vector3.forward;
            Dictionary<int, bool> faces = new Dictionary<int, bool>();
            foreach (int t in own)
            {
                Vector3 a = Point(Corner(t, 0));
                bool toward = Vector3.Dot(Vector3.Cross(Point(Corner(t, 1)) - a, Point(Corner(t, 2)) - a), eye) < 0;
                for (int k = 0; k < 3; k++) faces[Corner(t, (k + 1) % 3) * 65536 + Corner(t, (k + 2) % 3)] = toward;
            }

            skull = new Vector3[3 * own.Count];
            skullLit = new Vector3[3 * own.Count];
            for (int i = 0; i < own.Count; i++)
            {
                int t = own[i];
                Vector3 lit = Vector3.zero;
                for (int k = 0; k < 3; k++)
                {
                    skull[3 * i + k] = Point(Corner(t, k));
                    int one = Corner(t, (k + 1) % 3), two = Corner(t, (k + 2) % 3);
                    bool outline = !faces.TryGetValue(two * 65536 + one, out bool across) || across != faces[one * 65536 + two];
                    // the line where the form turns is bright; the ridges of the face are there, but quieter
                    lit[k] = Mathf.Max(0.5f * file[ridge + 3 * t + k] / 255f, outline ? 1 : 0);
                }

                skullLit[3 * i] = skullLit[3 * i + 1] = skullLit[3 * i + 2] = lit;
            }
        }

        static Mesh Facets(Vector3[] v, Vector3[] lit, int kind, string name)
        {
            int count = v.Length;
            Vector4[] corner = new Vector4[count], turn = new Vector4[count], about = new Vector4[count];
            int[] order = new int[count];
            for (int t = 0; t < count; t += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    corner[t + k] = new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, kind);
                    turn[t + k] = new Vector4(lit[t].x, lit[t].y, lit[t].z, 15);
                    about[t + k] = new Vector4(Mathf.Repeat(t / 3 * 0.618034f, 1), 0, 2.008f, 1);
                    order[t + k] = t + k;
                }
            }

            Mesh mesh = new Mesh { name = name };
            mesh.SetVertices(v);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, turn);
            mesh.SetUVs(2, about);
            mesh.SetTriangles(order, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(3, 3, 3));
            return mesh;
        }

        Mesh HeadMesh() => Facets(skull ?? Array.Empty<Vector3>(), skullLit ?? Array.Empty<Vector3>(), HeadGlass, "Year head");

        /// <summary>
        /// The mind, the long stone of "Why" (PersonMind.cs): pointed to where the head looks, twenty-eight shards that stop short of one
        /// another, seven round the blunt end behind, fourteen round its middle, seven that meet in the point. Parts of its radius.
        /// </summary>
        static Mesh StoneMesh()
        {
            const int Round = 7;
            Vector3 Corner(float along, float around, float broad, float high, int which)
            {
                float a = 2 * Mathf.PI * around / Round, rough = 0.90f + 0.20f * PersonLaw.Chance(which, 61);
                return new Vector3(broad * rough * Mathf.Sin(a), high * rough * Mathf.Cos(a), along + 0.16f * (PersonLaw.Chance(which, 62) - 0.5f));
            }

            Vector3 rear = new Vector3(0, -0.03f, -1.22f), point = new Vector3(0, 0.10f, 1.40f);
            Vector3[] back = new Vector3[Round], front = new Vector3[Round];
            for (int i = 0; i < Round; i++)
            {
                back[i] = Corner(-0.72f, i, 0.52f, 0.58f, i);
                front[i] = Corner(-0.08f, i + 0.5f, 0.64f, 0.72f, Round + i);
            }

            List<Vector3> v = new List<Vector3>(), lit = new List<Vector3>();
            void Wedge(Vector3 x, Vector3 y, Vector3 z)
            {
                Vector3 middle = (x + y + z) / 3;
                for (int k = 0; k < 3; k++) v.Add(Vector3.Lerp(k == 0 ? x : k == 1 ? y : z, middle, 0.07f));
                for (int k = 0; k < 3; k++) lit.Add(Vector3.one);
            }

            for (int i = 0; i < Round; i++)
            {
                int j = (i + 1) % Round;
                Wedge(rear, back[j], back[i]);
                Wedge(back[i], back[j], front[i]);
                Wedge(front[i], back[j], front[j]);
                Wedge(front[i], front[j], point);
            }

            return Facets(v.ToArray(), lit.ToArray(), Gem, "Year mind");
        }

        // ------------------------------------------------------------------ a frame

        /// <summary>Seconds the beam rests on a lane, and the light takes to run along it to the gate.</summary>
        const float Rests = 2.6f, Travels = 1.1f;

        /// <summary>The head looks along the lanes, turned a little to the viewer.</summary>
        const float Turned3 = 96;

        int beamAt;
        float rested, nod, shown = -1;
        readonly Vector4[] state = new Vector4[16];
        static readonly int RoadId = Shader.PropertyToID("_YearRoad"), ShowId = Shader.PropertyToID("_Show"), WaveId = Shader.PropertyToID("_YearWave"), PxId = Shader.PropertyToID("_YearPx");
        readonly Vector3[] rayAt = new Vector3[6];
        Vector4[] rayCorner, rayLit, rayMore;
        readonly int[] rayOrder = { 0, 1, 2, 3, 4, 5 };
        int cameraSeen = -1, textSeen = -1;
        float speaks = -1;

        void BeamTo(int index)
        {
            if (index == beamAt) return;
            beamAt = index;
            rested = 0;
        }

        void Show(bool on)
        {
            roadsR.enabled = headR.enabled = gemR.enabled = rayR.enabled = on;
            if (on || !shownLabels) return;
            shownLabels = false;
            foreach (LabelSpec l in specs) l.Hidden = true;
            labels.MarkDirty();
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!built || !NextStage.Ready) return;
            bool open = NextState.Yearly && NextStage.Shown > 0.002f;
            appear = open ? Mathf.MoveTowards(appear, 1, GraphTime.Delta / 0.6f) : 0;
            if (!open)
            {
                if (roadsR.enabled) Show(false);
                year = int.MinValue;
                wasOpen = false;
                return;
            }

            bool here = FrontierMode.Now == Mode.Next && FrontierRoot.Here;
            float dt = GraphTime.Delta;

            // one smooth move when the tab is opened again from a river
            if (!wasOpen)
            {
                wasOpen = true;
                if (here && !rig.Flying && everOpen) rig.FlyTo(Pose(), 1.1f);
                else if (here && !everOpen) rig.FlyTo(Pose(), 0);
                everOpen = true;
            }

            // the shape of the screen changed, or a card comes or goes
            bool anew = shaped != ScreenLayout.Version;
            if (walked != FrontierWalk.Running)
            {
                walked = FrontierWalk.Running;
                anew = true;
            }

            if (carded < 0) carded = cardTo;
            if (carded != cardTo)
            {
                carded = upright ? cardTo : Mathf.MoveTowards(carded, cardTo, dt / 0.35f);
                anew = true;
            }

            if (anew)
            {
                if (shaped != ScreenLayout.Version) widest = 0;
                Arrange();
                if (year != int.MinValue) Heights();
                changed = true;
                textSeen = -1;
            }

            if (!roadsR.enabled) Show(true);
            int asked = Asked;
            if (asked != year) Turn(asked, year == int.MinValue && asked >= next - 1);
            if (since < Settled)
            {
                since += dt;
                changed = true;
            }
            else since += dt;

            if (changed) Build();

            // the beam goes from one lane to the next, and stays where the pointer rests on a name
            int under = picked == null && labels.Hovered != null ? Array.IndexOf(names, labels.Hovered) : -1;
            if (under >= 0) BeamTo(under);
            rested += dt;
            if (under >= 0) rested = Mathf.Min(rested, Rests - 0.5f);
            if (picked == null && rested > Rests) BeamTo((beamAt + 1) % lines.Length);

            float land = Flight0 + Flies;
            bool down = since >= land;
            if (down != landed)
            {
                landed = down;
                textSeen = -1;
            }

            for (int i = 0; i < 16; i++) state[i] = default;
            for (int i = 0; i < lines.Length; i++)
            {
                Gated g = road15[i].Gate;
                if (g.Came && g.Inside && down) state[i] = new Vector4(Mathf.Exp(-(since - land) * 3.2f), 0, 0, 0);
            }

            solid.SetVectorArray(RoadId, state);
            float wave = rested / Travels;
            solid.SetVector(WaveId, new Vector4(beamAt, At(Mathf.Lerp(room.Start - 2 * room.Slot, room.Past + 2 * room.Slot, wave), 0).x, Mathf.Clamp01(rested * 2), 0));
            solid.SetFloat(PxId, Px);
            float show = appear * NextStage.Shown * NextStage.Shown;
            if (show != shown)
            {
                shown = show;
                solid.SetFloat(ShowId, show);
                glass.SetFloat(ShowId, show);
                behind.SetFloat(ShowId, show);
                beam.SetFloat(ShowId, show);
            }

            Look(dt);
            Name(rig, wave >= 0.7f || picked != null);
        }

        bool wasOpen, everOpen;

        /// <summary>The head turns toward the lane it looks at; the beam runs from its brow to where that road begins.</summary>
        void Look(float dt)
        {
            Line l = lines[beamAt];
            float px = Px, x = room.Head, y = room.HeadAt, gx = room.Start - 5 * room.Unit, gy = Shows(l) ? RoadY(l) : y;
            float size = room.HeadHigh * px / SkullLong, want = Mathf.Clamp(Mathf.Atan2(gy - y, gx - x + 2 * room.HeadHigh) * Mathf.Rad2Deg * 0.5f, -10, 10);
            nod = Mathf.Lerp(nod, want, 1 - Mathf.Exp(-4 * dt));
            Vector3 at = At(x, y);
            Quaternion look = Quaternion.Euler(0, 0, nod) * Quaternion.Euler(0, Turned3, 0);
            head.localPosition = at;
            head.localScale = new Vector3(size, size, size);
            head.localRotation = look;
            gem.localPosition = Within - Pivot;
            const float Stone = 0.8f * PersonMind.Radius;
            gem.localScale = new Vector3(Stone, Stone, Stone);
            // never quite still: it turns about its own length, so that the point stays where the head looks
            gem.localRotation = Quaternion.Euler(0, 0, FlowClock.Wrapped * (102f / 4096) * 360);

            Vector3 eye = at + look * (new Vector3(0, 0.022f, 0.105f) * size), goal = At(gx, gy);
            float grow = Mathf.Clamp01(rested / 0.45f);
            grow = 1 - (1 - grow) * (1 - grow);
            Vector3 tip = Vector3.Lerp(eye, goal, grow), wide = new Vector3(0, 0.16f * room.Lane * px, 0);
            rayAt[0] = eye;
            rayAt[1] = tip + wide;
            rayAt[2] = tip;
            rayAt[3] = eye;
            rayAt[4] = tip;
            rayAt[5] = tip - wide;
            if (rayCorner == null)
            {
                rayCorner = new Vector4[6];
                rayLit = new Vector4[6];
                rayMore = new Vector4[6];
                for (int i = 0; i < 6; i++)
                {
                    rayCorner[i] = new Vector4(i % 3 == 0 ? 1 : 0, i % 3 == 1 ? 1 : 0, i % 3 == 2 ? 1 : 0, Beam);
                    rayMore[i] = new Vector4(0, 0, 2.008f, i % 3 == 0 ? 1f : i == 2 || i == 4 ? 0.55f : 0.12f);
                }
            }

            ray.SetVertices(rayAt);
            ray.SetUVs(0, rayCorner);
            ray.SetUVs(1, rayLit);
            ray.SetUVs(2, rayMore);
            ray.SetTriangles(rayOrder, 0, false);
            ray.bounds = new Bounds(Vector3.zero, new Vector3(60, 30, 20));
        }

        // ------------------------------------------------------------------ words

        /// <summary>At most fifteen names, one line each; over the edge the two years. The one the head looks at speaks up.</summary>
        void Name(CameraRig rig, bool speaking)
        {
            bool there = FrontierMode.Now == Mode.Next && FrontierRoot.Here && NextStage.Alone && appear > 0.6f;
            if (!there)
            {
                if (!shownLabels) return;
                shownLabels = false;
                foreach (LabelSpec l in specs) l.Hidden = true;
                labels.MarkDirty();
                textSeen = -1;
                return;
            }

            float lit = speaking ? beamAt : -1;
            int text = year * 4 + (landed ? 1 : 0) + (upright ? 2 : 0);
            if (shownLabels && rig.Version == cameraSeen && text == textSeen && lit == speaks) return;
            bool words = text != textSeen || !shownLabels;
            cameraSeen = rig.Version;
            textSeen = text;
            speaks = lit;
            shownLabels = true;
            for (int i = 0; i < lines.Length; i++)
            {
                Line l = lines[i];
                Road r = road15[i];
                LabelSpec label = names[i];
                if (words) labels.SetText(label, landed ? r.Result : r.Guess);
                bool wrong = landed && r.Gate.Came && !r.Gate.Inside, me = i == beamAt && speaking || picked == l;
                label.Color = me || wrong ? Color.white : picked != null ? new Color(0.60f, 0.63f, 0.69f) : new Color(0.67f, 0.70f, 0.77f);
                label.Priority = 220 + (me ? 100 : 0) + (wrong ? 40 : 0) - i;
                label.Hidden = !Shows(l);
                // on a phone over its road, else right of its gate
                label.Data = World(room.Names, upright ? LaneY(l) + 0.5f * room.Lane - 0.6f * room.Name : LaneY(l));
                label.PixelOffset = Vector2.zero;
            }

            if (words)
            {
                labels.SetText(known, year.ToString(plain));
                labels.SetText(guessed, (year + 1).ToString(plain) + (year + 1 >= next ? ", guessed" : ", guessed and come"));
            }

            float head = room.Top + 13 * room.Unit;
            known.Data = World(room.Blade - 9 * room.Unit, head);
            guessed.Data = World(room.Blade + 9 * room.Unit, head);
            known.Hidden = guessed.Hidden = room.Only >= 0;
            labels.MarkDirty();
        }

        void OnDestroy()
        {
            if (now == this) now = null;
            FrontierState.PickedChanged -= Picked;
            FrontierMode.Changed -= Turned;
        }
    }
}
