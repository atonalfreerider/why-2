using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Newtonsoft.Json;
using TMPro;
using UnityEngine;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The tab "Next year", the first of "What next": three terraces, matter below, life in the middle, mind above, on each five roads
    /// of cut plates, one plate a year. A plate stands as high as its line stands against the first year shown, in steps of the line's
    /// own usual yearly change. What is known is closed and lies edge to edge; the year after stands apart, loose, with thin plates up
    /// and down as far as eight of ten should fall. Turned to a year of the past, the loose plate is what was forecast then, and what
    /// came falls into its place: with a flash where it fell inside, dark and beside it where not. At the left a cut head looks along
    /// the roads. Every number is read from year.json (Tools/frontier/predict/year); what was worked out carries its sign.
    /// </summary>
    public sealed class NextYear : GraphLayer
    {
        public const string Path = "Data/frontier/year";

        /// <summary>Plates of what is known on a road; the loose one comes after them.</summary>
        const int Known = 15;

        /// <summary>Kind of a pick made here.</summary>
        public const string Kind = "yearline";

        /// <summary>After the river, whose stage this stands on.</summary>
        public override int Order => 57;

        public override IEnumerable<string> RequiredTexts => new[] { Path };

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

        // ------------------------------------------------------------------ the stage

        /// <summary>Lengths are counted in the room between two lanes (d): a step of usual change, a lane's depth, a plate.</summary>
        const float StepHigh = 0.22f, Deep = 0.3f, Thick = 0.15f, Bank = 0.17f, Gutter = 1.1f;

        // seen straight from the side, or a road would seem to rise that does not
        const float Pitch = 11f, Yaw = 0f, PitchUpright = 8f, YawUpright = 0f;

        /// <summary>Metres of the stage for one d; how long all the roads are and where they begin, in d; how high all stands.</summary>
        float unit = 0.3f, length = 30, west, height = 22, broad = 0.62f, headHigh = 4.6f, headRoom = 4.6f;

        readonly float[] laneY = new float[15], slabY = new float[3], below = new float[3], above = new float[3];
        readonly float[,] down = new float[3, 5], up = new float[3, 5];

        bool built, upright;
        float shaped = -1;
        Material solid, glass, beam;
        Mesh roads, ray, stone;
        Transform head, gem;
        MeshRenderer roadsR, headR, gemR, rayR;
        LabelSystem labels;
        readonly List<LabelSpec> specs = new List<LabelSpec>();
        LabelSpec[] names;
        Pick[] picks;
        float appear;
        bool shownLabels;

        void Reach()
        {
            for (int t = 0; t < 3; t++)
            {
                for (int i = 0; i < 5; i++)
                {
                    down[t, i] = up[t, i] = 0.6f;
                    for (int k = 0; k <= Known; k++)
                    {
                        under[t, i, k] = float.MaxValue;
                        over[t, i, k] = float.MinValue;
                    }
                }
            }

            // the roads of today set the room; a year of the past may reach a little into the gap
            int year = next - 1;
            foreach (Line l in lines)
            {
                double from = Base(l, year);
                void Take(int k, double v)
                {
                    float h = (float)((l.F(v) - from) / l.Step) * StepHigh;
                    down[l.Tier, l.Lane] = Mathf.Max(down[l.Tier, l.Lane], -h);
                    up[l.Tier, l.Lane] = Mathf.Max(up[l.Tier, l.Lane], h);
                    under[l.Tier, l.Lane, k] = Mathf.Min(under[l.Tier, l.Lane, k], h);
                    over[l.Tier, l.Lane, k] = Mathf.Max(over[l.Tier, l.Lane, k], h);
                }

                for (int k = 0; k < Known; k++)
                {
                    if (l.Value.TryGetValue(year - Known + 1 + k, out double v)) Take(k, v);
                }

                if (l.Guess.TryGetValue(year + 1, out double[] g))
                {
                    Take(Known, g[1]);
                    Take(Known, g[2]);
                }
            }
        }

        readonly float[,,] under = new float[3, 5, Known + 1], over = new float[3, 5, Known + 1];

        /// <summary>Where the lanes stand, one over the other, for this shape of screen.</summary>
        void Arrange()
        {
            upright = ScreenLayout.IsPortrait;
            shaped = ScreenLayout.Version;
            // on a phone there is height to spare: the lanes stand further apart and the names go over the roads
            float apart = upright ? 2.0f : 1.1f, gap = 1.05f, y = 0;
            float[] off = new float[5];
            for (int t = 0; t < 3; t++)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = 0; i < 5; i++)
                {
                    if (i > 0)
                    {
                        float far = apart;
                        for (int k = 0; k <= Known; k++)
                        {
                            if (over[t, i - 1, k] > float.MinValue && under[t, i, k] < float.MaxValue) far = Mathf.Max(far, over[t, i - 1, k] - under[t, i, k] + 0.45f);
                        }

                        off[i] = off[i - 1] + far;
                    }

                    lo = Mathf.Min(lo, off[i] - down[t, i]);
                    hi = Mathf.Max(hi, off[i] + up[t, i] + 0.2f);
                }

                slabY[t] = y;
                float foot = y + 0.45f - lo;
                for (int i = 0; i < 5; i++) laneY[5 * t + i] = foot + off[i];
                y = foot + hi + gap;
            }

            height = y - gap;
            broad = upright ? 0.55f : 0.66f;
            headHigh = upright ? 4.6f : 7.0f;
            headRoom = upright ? 4.0f : 7.6f;
            // the roads are as long as the room the screen leaves them
            widest = 0;
            Rect r = Room(false);
            float aspect = r.width / Mathf.Max(1, r.height);
            length = Mathf.Clamp(height * aspect * 1.02f - headRoom, 9f, 46f);
            west = -0.5f * (length + headRoom) + headRoom;
            unit = 6.6f / height;
        }

        /// <summary>The part of the screen the terraces have, in pixels from its foot.</summary>
        Rect Room(bool asked)
        {
            float u = UiFactory.CanvasScale, w = ScreenLayout.Width, h = ScreenLayout.Height;
            if (ScreenLayout.IsPortrait)
            {
                float foot = asked ? 0.52f * h : 130 * u;
                return Rect.MinMaxRect(10 * u, foot, w - Column() - 8 * u, h - (asked ? 245 : 180) * u);
            }

            float right = w - Column() - 16 * u - (asked ? CardWide * u : 0);
            return Rect.MinMaxRect(20 * u, 106 * u, Mathf.Max(0.4f * w, right), h - 126 * u);
        }

        const float CardWide = 392, NameSize = 15;

        float widest;

        /// <summary>How much room the names take right of the roads, in pixels.</summary>
        float Column()
        {
            if (widest <= 0)
            {
                foreach (Line l in lines)
                {
                    for (int y = first; y < next; y++)
                    {
                        Say(l, y, out string guess, out string result);
                        widest = Mathf.Max(widest, Mathf.Max(NextLayer.Em(Lines(guess)), NextLayer.Em(Lines(result))));
                    }
                }
            }

            float most = widest;
            // (a phone's names stand on two lines: narrower)
            return (most * NameSize + 30) * LabelSystem.UiScale;
        }

        /// <summary>A plate's year stands so far along the road; the loose one after a gap.</summary>
        float X(int slot) => west + (slot + 0.5f + (slot == Known ? Gutter : 0)) * Slot;

        float Slot => length / (Known + 1 + Gutter);

        Vector3 Stage(float x, float y, float z) => new Vector3(x * unit, 0.35f + y * unit, z * unit);

        /// <summary>The first view of the tab: all of it in the room the words leave.</summary>
        public static CameraPose Pose() => now != null && now.built ? now.Fit() : NextStage.Opening();

        CameraPose Fit()
        {
            if (shaped != ScreenLayout.Version) Arrange();
            bool asked = picked != null;
            Rect r = Room(asked);
            float w = ScreenLayout.Width, h = ScreenLayout.Height, half = Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f), aspect = w / Mathf.Max(1f, h);
            float pitch = upright ? PitchUpright : Pitch, yaw = upright ? YawUpright : Yaw;
            Quaternion turn = Quaternion.Euler(pitch, yaw, 0), back = Quaternion.Inverse(turn);
            Vector3 target = NextStage.ToWorld(Stage(0, 0.5f * height, 1.8f));
            float distance = 12, left = 2 * r.xMin / w - 1, right = 2 * r.xMax / w - 1, low = 2 * r.yMin / h - 1, high = 2 * r.yMax / h - 1;
            for (int pass = 0; pass < 16; pass++)
            {
                Vector2 min = new Vector2(9e9f, 9e9f), max = -min;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 corner = Stage((k & 1) == 0 ? west - headRoom : west + length, (k & 2) == 0 ? 0 : height, (k & 4) == 0 ? 0 : 4 * Deep);
                    Vector3 v = back * (NextStage.ToWorld(corner) - target) + Vector3.forward * distance;
                    Vector2 s = new Vector2(v.x / (v.z * half * aspect), v.y / (v.z * half));
                    min = Vector2.Min(min, s);
                    max = Vector2.Max(max, s);
                }

                float scale = Mathf.Max((max.x - min.x) / (right - left), (max.y - min.y) / (high - low));
                Vector2 off = 0.5f * (min + max) - new Vector2(0.5f * (left + right), 0.5f * (low + high));
                target += turn * new Vector3(off.x * distance * half * aspect, off.y * distance * half, 0);
                distance *= Mathf.Lerp(1, scale, 0.9f);
            }

            return new CameraPose { Target = target, Yaw = yaw, Pitch = pitch, Distance = distance };
        }

        // ------------------------------------------------------------------ made once

        public override void Upload(GraphContext ctx)
        {
            now = null;
            said = -1;
            if (lines == null || NextStage.Transform == null) return;
            labels = ctx.Labels;
            Shader shader = Shader.Find("Why/NxRoad");
            solid = new Material(shader) { name = "Next year", renderQueue = 2100 };
            glass = new Material(shader) { name = "Next year glass", renderQueue = 3100 };
            glass.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            glass.SetFloat("_ZWrite", 0);
            glass.SetFloat("_Cull", (float)UnityEngine.Rendering.CullMode.Back);
            beam = new Material(shader) { name = "Next year beam", renderQueue = 3090 };
            beam.SetFloat("_Dst", (float)UnityEngine.Rendering.BlendMode.One);
            beam.SetFloat("_ZWrite", 0);

            roads = new Mesh { name = "Year roads" };
            roads.MarkDynamic();
            ray = new Mesh { name = "Year beam" };
            ray.MarkDynamic();
            roadsR = Under(AddMesh("Year roads", roads, solid));
            rayR = Under(AddMesh("Year beam", ray, beam));
            headR = Under(AddMesh("Year head", HeadMesh(), glass));
            stone = StoneMesh();
            gemR = Under(AddMesh("Year mind", stone, solid));
            head = headR.transform;
            gem = gemR.transform;
            gem.SetParent(head, false);
            gem.localPosition = new Vector3(-0.04f, 0.68f - 0.5f, 0);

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
                picks[i] = new Pick { Kind = Kind, Id = l.id, Name = l.name, Data = l, Stand = () => Near(k), Reach = () => 0.5f * broad * unit };
                FrontierPicks.Add(this, picks[i], 20, 0, float.PositiveInfinity, () => Open && NextStage.Alone, Mode.Next);
            }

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

            Reach();
            Arrange();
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
            r.transform.SetParent(NextStage.Transform, false);
            return r;
        }

        Line picked;

        void Picked(Pick p)
        {
            Line was = picked;
            picked = p?.Data as Line;
            if (picked != null) beamTo(picked.Index);
            if (picked == was) return;
            refit = true;
            changed = true;
        }

        void Turned(Mode mode)
        {
            // a road has no place in the other ways of seeing
            if (mode != Mode.Next && FrontierState.Picked?.Data is Line) FrontierState.Picked = null;
        }

        /// <summary>The place of a road nearest the pointer, so that all of it can be pointed at.</summary>
        Vector3 Near(int index)
        {
            Camera cam = GraphRoot.Instance != null ? GraphRoot.Instance.Rig.Cam : null;
            UnityEngine.InputSystem.Mouse mouse = UnityEngine.InputSystem.Mouse.current;
            Road road = road15[index];
            Vector3 best = NextStage.ToWorld(Stage(X(Known), road.Loose, Z(lines[index])));
            if (cam == null || mouse == null) return best;
            Vector2 at = mouse.position.ReadValue();
            float least = float.MaxValue;
            for (int k = 0; k <= Known; k++)
            {
                if (road.There[k] < 0.5f) continue;
                Vector3 world = NextStage.ToWorld(Stage(X(k), road.High[k], Z(lines[index])));
                float d = ((Vector2)cam.WorldToScreenPoint(world) - at).sqrMagnitude;
                if (d >= least) continue;
                least = d;
                best = world;
            }

            return best;
        }

        float Z(Line l) => l.Lane * Deep;

        // ------------------------------------------------------------------ what a road is at a year

        /// <summary>One road as it is drawn: a height for every plate (in d, from the stage's foot), how much of it is there, the year after.</summary>
        sealed class Road
        {
            public readonly float[] High = new float[Known + 1], There = new float[Known + 1];
            public readonly float[] WasHigh = new float[Known + 1], WasThere = new float[Known + 1];
            public float Loose, Low, Top, WasLoose, WasLow, WasTop, Real;
            public float LooseThere, WasLooseThere, ToLooseThere;
            public readonly float[] ToHigh = new float[Known + 1], ToThere = new float[Known + 1];
            public float ToLoose, ToLow, ToTop;
            public bool Came, Inside;
            public string Guess = "", Result = "";
        }

        readonly Road[] road15 = new Road[15];
        int year = int.MinValue;
        float since = 9;
        bool changed = true, refit, landed;

        /// <summary>A year of the past: glide there, then what came falls in.</summary>
        const float Glide = 0.35f, Wait = 0.38f, Falls = 0.42f;

        void Turn(int to, bool at)
        {
            year = to;
            since = at ? 9 : 0;
            landed = false;
            foreach (Line l in lines)
            {
                Road r = road15[l.Index];
                double from = Base(l, to);
                float foot = laneY[5 * l.Tier + l.Lane];
                float H(double v) => foot + (float)((l.F(v) - from) / l.Step) * StepHigh;
                Array.Copy(r.High, r.WasHigh, Known + 1);
                Array.Copy(r.There, r.WasThere, Known + 1);
                r.WasLoose = r.Loose;
                r.WasLow = r.Low;
                r.WasTop = r.Top;
                r.WasLooseThere = r.LooseThere;
                float last = foot;
                for (int k = 0; k < Known; k++)
                {
                    bool has = l.Value.TryGetValue(to - Known + 1 + k, out double v);
                    r.ToThere[k] = has ? 1 : 0;
                    r.ToHigh[k] = has ? last = H(v) : last;
                    // a plate that was not there appears where it belongs
                    if (r.WasThere[k] <= 0) r.WasHigh[k] = r.ToHigh[k];
                }

                bool told = l.Guess.TryGetValue(to + 1, out double[] g);
                r.ToLooseThere = told ? 1 : 0;
                r.ToLoose = told ? H(g[0]) : last;
                r.ToLow = told ? H(g[1]) : last;
                r.ToTop = told ? H(g[2]) : last;
                if (r.WasLooseThere <= 0)
                {
                    r.WasLoose = r.ToLoose;
                    r.WasLow = r.ToLow;
                    r.WasTop = r.ToTop;
                }

                double real = 0;
                r.Came = told && to + 1 < next && l.Value.TryGetValue(to + 1, out real);
                r.Inside = r.Came && real >= g[1] && real <= g[2];
                r.Real = r.Came ? H(real) : 0;
                Say(l, to, out r.Guess, out r.Result);
            }

            if (at)
            {
                Settle(1);
                landed = true;
            }

            changed = true;
        }

        /// <summary>What stands at a road's end when the roads end at a year: what was guessed for the next, and, once it is there, what came.</summary>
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

        void Settle(float e)
        {
            foreach (Road r in road15)
            {
                if (r == null) continue;
                for (int k = 0; k < Known; k++)
                {
                    r.High[k] = Mathf.Lerp(r.WasHigh[k], r.ToHigh[k], e);
                    r.There[k] = Mathf.Lerp(r.WasThere[k], r.ToThere[k], e);
                }

                r.Loose = Mathf.Lerp(r.WasLoose, r.ToLoose, e);
                r.Low = Mathf.Lerp(r.WasLow, r.ToLow, e);
                r.Top = Mathf.Lerp(r.WasTop, r.ToTop, e);
                r.LooseThere = Mathf.Lerp(r.WasLooseThere, r.ToLooseThere, e);
                r.High[Known] = r.Loose;
                r.There[Known] = r.LooseThere;
            }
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
        const int Plate = 1, Loose = 2, Sliver = 3, Real = 4, Slab = 5, HeadGlass = 6, Gem = 7, Beam = 8;

        Vector3[] places;
        Vector4[] corners, turns, more;
        int[] order;
        int count;

        void Allocate()
        {
            for (int i = 0; i < road15.Length; i++) road15[i] = new Road();
            const int most = 24000;
            places = new Vector3[most];
            corners = new Vector4[most];
            turns = new Vector4[most];
            more = new Vector4[most];
            order = new int[most];
            for (int i = 0; i < most; i++) order[i] = i;
        }

        /// <summary>One facet. turns: 1 for each side (opposite corner a, b, c) that is lit.</summary>
        void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 lit, int kind, int road, float tier, float bright, float along, float quiet = 0.08f)
        {
            if (count + 3 > places.Length) return;
            float chance = Mathf.Repeat(0.6180339f * (count / 3) + 0.13f * road, 1);
            places[count] = a;
            places[count + 1] = b;
            places[count + 2] = c;
            for (int k = 0; k < 3; k++)
            {
                corners[count + k] = new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, kind);
                turns[count + k] = new Vector4(lit.x, lit.y, lit.z, road);
                more[count + k] = new Vector4(chance, along, tier + quiet * 0.1f, bright);
            }

            count += 3;
        }

        /// <summary>
        /// A cut plate: six corners and a ridge, an arrowhead toward the years, leaned toward the eye, with its front and far side.
        /// y0 and y1: how high its two ends stand (d).
        /// </summary>
        void Cut(int slot, Line l, float y0, float y, float y1, float size, int kind, float bright, float thick, float shift = 0, float tilt = 0, float roll = 0)
        {
            float half = 0.5f * Slot * 0.93f * size, wide = 0.5f * broad * Mathf.Min(1, size + 0.15f), z = Z(l), x = X(slot) + shift, point = Mathf.Min(0.22f, 0.35f * half);
            Quaternion lean = Quaternion.Euler(tilt, 0, roll);
            Vector3 middle = new Vector3(x, y, z);
            Vector3 P(float dx, float h, float dz)
            {
                Vector3 p = middle + lean * new Vector3(dx, h - y + Bank * (dz / Mathf.Max(0.01f, wide)) * size, dz);
                return Stage(p.x, p.y, p.z);
            }

            Vector3 lf = P(-half, y0, -wide), cf = P(0, y, -wide), rf = P(half - point, y1, -wide), rm = P(half + point, y1, 0), rb = P(half - point, y1, wide),
                cb = P(0, y, wide), lb = P(-half, y0, wide), lm = P(-half + point, y0, 0), top = P(0, y + 0.07f, 0);
            float tier = l.Tier, along = x;
            int r = l.Index;
            // the top: eight facets round the ridge; light only on the rim toward the eye and the point
            Facet(top, lf, cf, new Vector3(1, 0, 0), kind, r, tier, bright, along);
            Facet(top, cf, rf, new Vector3(1, 0, 0), kind, r, tier, bright * 0.92f, along);
            Facet(top, rf, rm, new Vector3(1, 0, 0), kind, r, tier, bright * 1.06f, along);
            Facet(top, rm, rb, new Vector3(0.6f, 0, 0), kind, r, tier, bright * 0.8f, along);
            Facet(top, rb, cb, new Vector3(0.2f, 0, 0), kind, r, tier, bright * 0.72f, along);
            Facet(top, cb, lb, new Vector3(0.2f, 0, 0), kind, r, tier, bright * 0.84f, along);
            Facet(top, lb, lm, Vector3.zero, kind, r, tier, bright * 0.76f, along);
            Facet(top, lm, lf, Vector3.zero, kind, r, tier, bright * 0.95f, along);
            if (thick <= 0) return;
            Vector3 down = Stage(0, -thick * size, 0) - Stage(0, 0, 0), inward = Stage(0, 0, 0.06f) - Stage(0, 0, 0);
            Vector3 lf2 = lf + down + inward, cf2 = cf + down + inward, rf2 = rf + down + inward, rm2 = rm + down, lm2 = lm + down;
            float side = bright * 0.42f;
            Facet(lf, lf2, cf, Vector3.zero, kind, r, tier, side, along);
            Facet(cf, lf2, cf2, Vector3.zero, kind, r, tier, side, along);
            Facet(cf, cf2, rf, Vector3.zero, kind, r, tier, side * 0.85f, along);
            Facet(rf, cf2, rf2, Vector3.zero, kind, r, tier, side * 0.85f, along);
            Facet(rf, rf2, rm, Vector3.zero, kind, r, tier, side * 1.25f, along);
            Facet(rm, rf2, rm2, Vector3.zero, kind, r, tier, side * 1.25f, along);
            Facet(lf, lm, lf2, Vector3.zero, kind, r, tier, side * 0.8f, along);
            Facet(lm, lm2, lf2, Vector3.zero, kind, r, tier, side * 0.8f, along);
        }

        /// <summary>Light the sides that only divide, too: what lies dark is still seen.</summary>
        void Outline(int from, float quiet)
        {
            for (int k = from; k < count; k++)
            {
                Vector4 m = more[k];
                m.z = Mathf.Floor(m.z + 0.001f) + 0.1f * quiet;
                more[k] = m;
            }
        }

        void Build()
        {
            changed = false;
            count = 0;
            Slabs();
            foreach (Line l in lines)
            {
                Road r = road15[l.Index];
                bool alone = picked == null || picked == l;
                float shade = alone ? 1 : 0.45f;
                for (int k = 0; k < Known; k++)
                {
                    float there = r.There[k];
                    if (there < 0.02f) continue;
                    float y = r.High[k], y0 = k > 0 && r.There[k - 1] > 0.5f ? 0.5f * (y + r.High[k - 1]) : y, y1 = k < Known - 1 && r.There[k + 1] > 0.5f ? 0.5f * (y + r.High[k + 1]) : y;
                    // the newest year is the brightest: what stands on firm ground now
                    Cut(k, l, y0, y, y1, there, Plate, shade * (0.70f + 0.30f * k / (Known - 1f)), Thick);
                }

                float loose = r.LooseThere;
                if (loose < 0.02f) continue;
                float lean = (Mathf.Repeat(l.Index * 0.618f, 1) - 0.5f) * 2;
                // as far as eight of ten should fall: a faint pane, a thin plate at each end of it and fainter ones half way
                Pane(l, r.Low, r.Top, shade * loose);
                for (int side = -1; side <= 1; side += 2)
                {
                    float reach = side > 0 ? r.Top - r.Loose : r.Loose - r.Low;
                    if (reach > 0.6f) Rail(l, r.Loose + side * reach * 0.55f, 0.58f * loose, shade * 0.40f, 0.022f, false);
                    Rail(l, r.Loose + side * reach, 1.02f * loose, shade * 1.0f, 0.040f, true);
                }

                Cut(Known, l, r.Loose, r.Loose, r.Loose, 0.78f * loose, Loose, shade * 1.5f, 0.07f, 0, -7 + 4 * lean, 2.2f * lean);
                if (!r.Came) continue;
                // where it came: in its place, or beside the window and dark, only its edges left
                float shift = r.Inside ? 0 : 0.5f * Slot;
                int made = count;
                Cut(Known, l, r.Real, r.Real, r.Real, 0.9f, Real, shade * (r.Inside ? 1.6f : 0.24f), Thick * 1.2f, shift);
                if (!r.Inside) Outline(made, 1f);
            }

            roads.Clear(true);
            roads.SetVertices(places, 0, count);
            roads.SetUVs(0, corners, 0, count);
            roads.SetUVs(1, turns, 0, count);
            roads.SetUVs(2, more, 0, count);
            roads.SetTriangles(order, 0, count, 0, false);
            roads.bounds = new Bounds(Vector3.zero, new Vector3(60, 30, 20));
        }

        /// <summary>A thin plate of the range, pointed as the plates are; lit where it is the last.</summary>
        void Rail(Line l, float y, float size, float bright, float thin, bool last)
        {
            float half = 0.5f * Slot * size, z = Z(l) - 0.1f, x = X(Known), point = 0.16f;
            Vector3 a = Stage(x - half, y - thin, z), b = Stage(x + half - point, y - thin, z), c = Stage(x + half - point, y + thin, z), d = Stage(x - half, y + thin, z),
                e = Stage(x + half, y, z), f = Stage(x - half + point, y, z);
            Vector3 lit = new Vector3(last ? 1 : 0, 0, 0);
            Facet(f, a, b, Vector3.zero, Sliver, l.Index, l.Tier, bright * 0.8f, x, 0);
            Facet(f, b, c, Vector3.zero, Sliver, l.Index, l.Tier, bright, x, 0);
            Facet(f, c, d, lit, Sliver, l.Index, l.Tier, bright * 1.35f, x, 0);
            Facet(b, e, c, Vector3.zero, Sliver, l.Index, l.Tier, bright * 1.15f, x, 0);
        }

        /// <summary>The faint pane from the one end of the range to the other.</summary>
        void Pane(Line l, float low, float top, float bright)
        {
            if (top - low < 0.05f) return;
            float half = 0.42f * Slot, z = Z(l) + 0.12f, x = X(Known), mid = 0.5f * (low + top);
            void Half(float y0, float y1, float shade)
            {
                Vector3 a = Stage(x - half, y0, z), b = Stage(x + half, y0, z), c = Stage(x + half, y1, z), d = Stage(x - half, y1, z);
                Facet(a, b, c, Vector3.zero, Sliver, l.Index, l.Tier, shade * bright, x, 0);
                Facet(a, c, d, Vector3.zero, Sliver, l.Index, l.Tier, shade * bright * 1.12f, x, 0);
            }

            Half(low, mid, 0.20f);
            Half(mid, top, 0.33f);
        }

        /// <summary>The three terraces: a cut ledge under each, its face in facets that catch the light in turn, its front edge lit.</summary>
        void Slabs()
        {
            const int Pieces = 11;
            float left = west - 0.55f, right = west + length + 0.3f, front = -0.7f, back = 0.3f, thick = 0.5f;
            for (int t = 0; t < 3; t++)
            {
                float y = slabY[t];
                for (int i = 0; i < Pieces; i++)
                {
                    float a = Mathf.Lerp(left, right, i / (float)Pieces), b = Mathf.Lerp(left, right, (i + 1f) / Pieces), m = 0.5f * (a + b) + 0.5f * Mathf.Sin(5.3f * i + 2.1f * t);
                    Vector3 f0 = Stage(a, y, front), f1 = Stage(b, y, front), k0 = Stage(a + 0.4f, y, back), k1 = Stage(b + 0.4f, y, back);
                    Vector3 low = Stage(m, y - thick * (0.75f + 0.25f * Mathf.Sin(3.7f * i + t)), front + 0.35f);
                    Vector3 next = Stage(b + 0.3f, y - thick * 0.45f, front + 0.15f), prior = Stage(a + 0.3f, y - thick * 0.45f, front + 0.15f);
                    Facet(f0, f1, k1, new Vector3(0, 0, 0.5f), Slab, 0, t, 0.20f, a, 0);
                    Facet(f0, k1, k0, Vector3.zero, Slab, 0, t, 0.14f, a, 0);
                    Facet(f0, low, f1, new Vector3(0, 0.9f, 0), Slab, 0, t, 0.36f, a, 0);
                    Facet(f0, prior, low, Vector3.zero, Slab, 0, t, 0.20f, a, 0);
                    Facet(f1, low, next, Vector3.zero, Slab, 0, t, 0.13f, a, 0);
                }
            }
        }

        // ------------------------------------------------------------------ the head

        /// <summary>A head cut in few facets, seen from its right side, looking east. Height 1, its middle at .5.</summary>
        static Mesh HeadMesh()
        {
            // the middle line from the foot of the throat over the face and the crown to the nape
            Vector2[] m =
            {
                new Vector2(0.02f, 0.00f), new Vector2(0.05f, 0.12f), new Vector2(0.29f, 0.18f), new Vector2(0.325f, 0.29f), new Vector2(0.305f, 0.385f), new Vector2(0.405f, 0.43f),
                new Vector2(0.29f, 0.565f), new Vector2(0.345f, 0.625f), new Vector2(0.32f, 0.81f), new Vector2(0.14f, 0.96f), new Vector2(-0.08f, 1.00f), new Vector2(-0.30f, 0.92f),
                new Vector2(-0.41f, 0.68f), new Vector2(-0.33f, 0.43f), new Vector2(-0.18f, 0.29f), new Vector2(-0.23f, 0.00f)
            };
            // the side: neck, jaw, cheek, eye, temple, skull, ear, back, chin
            Vector3[] s =
            {
                new Vector3(-0.10f, 0.00f, 0.15f), new Vector3(-0.08f, 0.21f, 0.12f), new Vector3(-0.03f, 0.30f, 0.23f), new Vector3(0.18f, 0.44f, 0.22f), new Vector3(0.21f, 0.55f, 0.15f),
                new Vector3(0.09f, 0.70f, 0.29f), new Vector3(-0.10f, 0.82f, 0.29f), new Vector3(-0.09f, 0.49f, 0.30f), new Vector3(-0.28f, 0.62f, 0.25f), new Vector3(0.18f, 0.19f, 0.11f)
            };
            int[] f =
            {
                0, 1, -1, 1, -2, -1, 1, 2, -10, 1, -10, -2, -10, -3, -2,
                2, 3, -10, 3, 4, -10, 4, -4, -10, -10, -4, -3,
                4, 5, -4, 5, 6, -4, 6, -5, -4, 6, 7, -5, 7, 8, -6, 7, -6, -5,
                8, 9, -7, 8, -7, -6, 9, 10, -7, 10, 11, -7, 11, -9, -7, 11, 12, -9,
                12, 13, -9, 13, 14, -9, -9, 14, -8, 14, -3, -8, 14, -2, -3, 14, 15, -2, 15, -1, -2,
                -5, -6, -8, -4, -5, -8, -3, -4, -8, -6, -7, -8, -7, -9, -8
            };
            List<Vector3> v = new List<Vector3>();
            for (int i = 0; i < f.Length; i += 3)
            {
                for (int side = -1; side <= 1; side += 2)
                {
                    for (int k = 0; k < 3; k++)
                    {
                        // negative: a point of the side, -1 the first
                        int n = f[i + (side < 0 ? k : k == 0 ? 0 : 3 - k)];
                        Vector3 p = n >= 0 ? new Vector3(m[n].x, m[n].y, 0) : s[-n - 1];
                        if (n < 0) p.z *= side;
                        v.Add(p - new Vector3(0, 0.5f, 0));
                    }
                }
            }

            // light where the form turns: the line of the profile, and where two facets meet at a sharp angle
            Vector3 Normal(int t) => Vector3.Cross(v[t + 1] - v[t], v[t + 2] - v[t]).normalized;
            Dictionary<(Vector3, Vector3), int> met = new Dictionary<(Vector3, Vector3), int>();
            Vector3 middle = new Vector3(-0.02f, 0.08f, 0);
            Vector3 Out(int t)
            {
                Vector3 n = Normal(t);
                return Vector3.Dot(n, (v[t] + v[t + 1] + v[t + 2]) / 3 - middle) < 0 ? -n : n;
            }

            // every facet turned outward, so that the far side of the glass is not drawn
            for (int t = 0; t < v.Count; t += 3)
            {
                if (Vector3.Dot(Normal(t), (v[t] + v[t + 1] + v[t + 2]) / 3 - middle) < 0) (v[t + 1], v[t + 2]) = (v[t + 2], v[t + 1]);
            }

            float[] turn = new float[v.Count];
            for (int t = 0; t < v.Count; t += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    Vector3 a = v[t + (k + 1) % 3], b = v[t + (k + 2) % 3];
                    bool profile = Mathf.Abs(a.z) < 1e-4f && Mathf.Abs(b.z) < 1e-4f;
                    if (profile) turn[t + k] = 1;
                    var key = Less(a, b) ? (a, b) : (b, a);
                    if (met.TryGetValue(key, out int other))
                    {
                        float bend = Vector3.Angle(Out(t), Out(other / 3 * 3));
                        float much = Mathf.Max(turn[t + k], Mathf.Clamp01((bend - 62) / 30) * 0.3f);
                        turn[t + k] = turn[other] = much;
                    }
                    else met[key] = t + k;
                }
            }

            int count = v.Count;
            Vector4[] corner = new Vector4[count], lit = new Vector4[count], about = new Vector4[count];
            int[] order = new int[count];
            for (int t = 0; t < count; t += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    corner[t + k] = new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, HeadGlass);
                    lit[t + k] = new Vector4(turn[t], turn[t + 1], turn[t + 2], 0);
                    about[t + k] = new Vector4(Mathf.Repeat(t * 0.2060113f, 1), v[t].x, 2, 1);
                    order[t + k] = t + k;
                }
            }

            Mesh mesh = new Mesh { name = "Year head" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, lit);
            mesh.SetUVs(2, about);
            mesh.SetTriangles(order, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(3, 3, 3));
            return mesh;
        }

        static bool Less(Vector3 a, Vector3 b) => a.x != b.x ? a.x < b.x : a.y != b.y ? a.y < b.y : a.z < b.z;

        /// <summary>The mind: a cut stone of twenty-eight shards, longer toward where the head looks.</summary>
        static Mesh StoneMesh()
        {
            const int Round = 7;
            Vector3 front = new Vector3(0.25f, 0, 0), rear = new Vector3(-0.19f, 0, 0);
            Vector3[] a = new Vector3[Round], b = new Vector3[Round];
            for (int i = 0; i < Round; i++)
            {
                float u = 2 * Mathf.PI * i / Round, w = u + Mathf.PI / Round;
                a[i] = new Vector3(0.05f, Mathf.Cos(u) * 0.15f, Mathf.Sin(u) * 0.15f) * (1 + 0.10f * Mathf.Sin(5.1f * i));
                b[i] = new Vector3(-0.08f, Mathf.Cos(w) * 0.15f, Mathf.Sin(w) * 0.15f) * (1 + 0.10f * Mathf.Cos(3.7f * i));
            }

            List<Vector3> v = new List<Vector3>();
            for (int i = 0; i < Round; i++)
            {
                int j = (i + 1) % Round;
                v.AddRange(new[] { front, a[i], a[j], a[i], b[i], a[j], a[j], b[i], b[j], b[i], rear, b[j] });
            }

            int count = v.Count;
            Vector4[] corner = new Vector4[count], lit = new Vector4[count], about = new Vector4[count];
            int[] order = new int[count];
            for (int t = 0; t < count; t += 3)
            {
                for (int k = 0; k < 3; k++)
                {
                    corner[t + k] = new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, Gem);
                    lit[t + k] = new Vector4(0.25f, 0.25f, 0.25f, 0);
                    about[t + k] = new Vector4(Mathf.Repeat(t / 3 * 0.618034f, 1), 0, 2 + 0.01f, 1);
                    order[t + k] = t + k;
                }
            }

            Mesh mesh = new Mesh { name = "Year mind" };
            mesh.SetVertices(v);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, lit);
            mesh.SetUVs(2, about);
            mesh.SetTriangles(order, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(3, 3, 3));
            return mesh;
        }

        // ------------------------------------------------------------------ a frame

        /// <summary>Seconds the beam rests on a road, and the light takes to run along it.</summary>
        const float Rests = 2.6f, Runs = 1.3f;

        int beamAt, beamWas;
        float rested, nod, headTurn, shown = -1;
        readonly Vector4[] state = new Vector4[16];
        static readonly int RoadId = Shader.PropertyToID("_YearRoad"), ShowId = Shader.PropertyToID("_Show"), WaveId = Shader.PropertyToID("_YearWave");
        readonly Vector3[] rayAt = new Vector3[6];
        Vector4[] rayCorner, rayLit, rayMore;
        readonly int[] rayOrder = { 0, 1, 2, 3, 4, 5 };
        int cameraSeen = -1, textSeen = -1;
        float speaks = -1;

        void beamTo(int index)
        {
            if (index == beamAt) return;
            beamWas = beamAt;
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

            // the shape of the screen changed, or a card came or went
            bool here = FrontierMode.Now == Mode.Next && FrontierRoot.Here;
            if (shaped != ScreenLayout.Version)
            {
                Arrange();
                year = int.MinValue;
                refit = true;
            }

            // one smooth move when the tab is opened again from a river
            if (!wasOpen)
            {
                wasOpen = true;
                if (here && !rig.Flying && everOpen) rig.FlyTo(Fit(), 1.1f);
                else if (here && !everOpen) refit = true;
                everOpen = true;
            }

            if (refit && here)
            {
                refit = false;
                rig.FlyTo(Fit(), 0.8f);
            }

            if (!roadsR.enabled) Show(true);
            float dt = GraphTime.Delta;
            int asked = Asked;
            if (asked != year) Turn(asked, year == int.MinValue && !(asked < next - 1));
            since += dt;
            if (since < Glide + dt)
            {
                float e = Mathf.Clamp01(since / Glide);
                Settle(e * e * (3 - 2 * e));
                changed = true;
            }

            if (changed) Build();

            // the beam goes from one road to the next
            rested += dt;
            if (picked == null && rested > Rests) beamTo((beamAt + 1) % lines.Length);

            float fall = Mathf.Clamp01((since - Wait) / Falls);
            bool down = fall >= 1;
            if (down != landed)
            {
                landed = down;
                textSeen = -1;
            }

            for (int i = 0; i < 16; i++) state[i] = default;
            for (int i = 0; i < lines.Length; i++)
            {
                Road r = road15[i];
                float drop = (1 - fall * fall) * (Mathf.Max(r.Top, r.Real) + 1.6f - r.Real) * unit;
                float flash = r.Came && r.Inside && down ? Mathf.Exp(-(since - Wait - Falls) * 3.2f) : 0;
                // x: how high over its place what came still is; y: whether it is there; z: the flash; w: the forecast steps back once it was proven right
                state[i] = new Vector4(drop, r.Came && since > Wait ? 1 : 0, flash, r.Came && r.Inside ? Mathf.Clamp01((since - Wait - Falls) * 3) : 0);
            }

            solid.SetVectorArray(RoadId, state);
            float wave = rested / Runs;
            Vector4 w = new Vector4(beamAt, X(0) - 1.5f + wave * (length + 3), Mathf.Clamp01(rested * 2), 0);
            solid.SetVector(WaveId, w);
            float show = appear * NextStage.Shown * NextStage.Shown;
            if (show != shown)
            {
                shown = show;
                solid.SetFloat(ShowId, show);
                glass.SetFloat(ShowId, show);
                beam.SetFloat(ShowId, show);
            }

            Look(dt);
            Name(rig, wave >= 0.85f || picked != null);
        }

        bool wasOpen, everOpen;

        /// <summary>The head turns toward the road it looks at; the beam runs from its eye to where that road begins.</summary>
        void Look(float dt)
        {
            Line l = lines[beamAt];
            Road r = road15[beamAt];
            Vector3 at = Stage(west - headRoom * 0.66f, 0.5f * height, 1.2f);
            int start = 0;
            while (start < Known && r.There[start] < 0.5f) start++;
            Vector3 goal = Stage(X(start) - 0.5f * Slot, r.High[start], Z(l));
            float size = headHigh * unit, want = Mathf.Clamp(Mathf.Atan2(goal.y - at.y, goal.x - at.x) * Mathf.Rad2Deg * 0.6f, -20, 20);
            float ease = 1 - Mathf.Exp(-4 * dt);
            nod = Mathf.Lerp(nod, want, ease);
            head.localPosition = at;
            head.localScale = new Vector3(size, size, size);
            head.localRotation = Quaternion.Euler(0, 8, nod);
            // never quite still
            gem.localRotation = Quaternion.Euler(FlowClock.Wrapped * 9 % 360, 0, 0);

            Vector3 eye = at + head.localRotation * new Vector3(0.27f, 0.555f - 0.5f, -0.1f) * size;
            float grow = Mathf.Clamp01(rested / 0.45f);
            grow = 1 - (1 - grow) * (1 - grow);
            Vector3 tip = Vector3.Lerp(eye, goal, grow), wide = new Vector3(0, 0.45f * unit, 0);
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
                for (int i = 0; i < 6; i++) rayCorner[i] = new Vector4(i % 3 == 0 ? 1 : 0, i % 3 == 1 ? 1 : 0, i % 3 == 2 ? 1 : 0, Beam);
            }

            for (int i = 0; i < 6; i++) rayMore[i] = new Vector4(0, 0, 2, i % 3 == 0 ? 1f : i == 2 || i == 4 ? 0.55f : 0.12f);
            ray.SetVertices(rayAt);
            ray.SetUVs(0, rayCorner);
            ray.SetUVs(1, rayLit);
            ray.SetUVs(2, rayMore);
            ray.SetTriangles(rayOrder, 0, false);
            ray.bounds = new Bounds(Vector3.zero, new Vector3(60, 30, 20));
        }

        // ------------------------------------------------------------------ words

        /// <summary>On a phone a name stands on lines of its own: the name, what is said, what had been guessed.</summary>
        string Lines(string text)
        {
            if (!upright) return text;
            int at = text.IndexOf(": ", StringComparison.Ordinal);
            if (at < 0) return text;
            text = text.Substring(0, at) + "\n" + text.Substring(at + 2);
            foreach (string cut in new[] { ", not ", ", fewer", ", likely" })
            {
                int k = text.IndexOf(cut, StringComparison.Ordinal);
                if (k > 0) return text.Substring(0, k) + ",\n" + text.Substring(k + 2);
            }

            // a guess that was made then: the number, and how far it could be off
            int comma = text.IndexOf(", ", text.IndexOf('\n'), StringComparison.Ordinal);
            return comma > 0 && text.Length - text.IndexOf('\n') > 20 ? text.Substring(0, comma + 1) + "\n" + text.Substring(comma + 2) : text;
        }

        struct Row
        {
            public int Line;
            public Vector2 At;
            public float Y, High;
        }

        readonly List<Row> column = new List<Row>();

        /// <summary>At most fifteen names, at the right end of each road; the one the head looks at speaks up.</summary>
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
            bool moving = since < Glide + 0.1f;
            int text = year * 4 + (landed ? 1 : 0) + (upright ? 2 : 0);
            if (shownLabels && !moving && rig.Version == cameraSeen && text == textSeen && lit == speaks) return;
            bool words = text != textSeen || !shownLabels;
            cameraSeen = rig.Version;
            textSeen = text;
            speaks = lit;
            shownLabels = true;
            Camera cam = rig.Cam;
            float u = LabelSystem.UiScale, size = NameSize;
            column.Clear();
            for (int i = 0; i < lines.Length; i++)
            {
                Line l = lines[i];
                Road r = road15[i];
                LabelSpec label = names[i];
                if (words) labels.SetText(label, Lines(landed ? r.Result : r.Guess));
                label.SizePx = size;
                label.Width = label.WidthEm * size;
                bool wrong = landed && r.Came && !r.Inside, me = i == beamAt && speaking || picked == l;
                label.Color = me || wrong ? Color.white : picked != null ? new Color(0.44f, 0.46f, 0.50f) : new Color(0.70f, 0.72f, 0.77f);
                label.Priority = 220 + (me ? 100 : 0) + (wrong ? 40 : 0) - i;
                label.Hidden = upright && picked != null && !me;
                float y = r.LooseThere > 0.5f ? r.Loose : r.High[Known - 1];
                if (r.Came && !r.Inside && landed) y = r.Real;
                Vector3 end = NextStage.ToWorld(Stage(X(Known) + 0.6f * Slot + (r.Came && !r.Inside ? 0.42f * Slot : 0), y, Z(l)));
                label.Data = end;
                Vector2 seen = cam.WorldToScreenPoint(end);
                if (label.Hidden) continue;
                column.Add(new Row { Line = i, At = seen, Y = seen.y, High = (1.15f * size * Mathf.Max(1, label.Lines) + 1) * u + 2 * labels.Padding });
            }

            // one column: each as near its road's end as the others leave room
            column.Sort((a, b) => a.Y.CompareTo(b.Y));
            for (int pass = 0; pass < 40; pass++)
            {
                for (int i = 0; i + 1 < column.Count; i++)
                {
                    float gap = 0.5f * (column[i].High + column[i + 1].High) - (column[i + 1].Y - column[i].Y);
                    if (gap <= 0) continue;
                    Row a = column[i], b = column[i + 1];
                    a.Y -= 0.5f * gap;
                    b.Y += 0.5f * gap;
                    column[i] = a;
                    column[i + 1] = b;
                }
            }

            float line = 0;
            foreach (Row row in column) line = Mathf.Max(line, row.At.x);
            foreach (Row row in column)
            {
                LabelSpec label = names[row.Line];
                label.Align = TextAlignmentOptions.Left;
                float x = Mathf.Lerp(row.At.x, line, 0.6f) + (upright ? 4 : 10) * u;
                label.PixelOffset = new Vector2((x - row.At.x) / u, (row.Y - row.At.y) / u);
            }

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
