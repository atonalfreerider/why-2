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
    /// The tab "Next year", the first of "What next": fifteen lines, each in a lane of its own, five to a tier. On the left a road of cut
    /// plates, one a year, drawn between the lowest and the highest of the years shown: what is known. Then a thin blade across all lanes,
    /// past which everything is guessed. From the last known plate three loose runs open to a gate, a cut frame that has the same height for
    /// every line, fills its lane and stands for "eight of ten". A road whose publisher has no newer figure ends in a small cut piece, and
    /// dots lead on from there. In a year of the past what came flies in: through the gate, or past it, and then it lies
    /// outside, dark, beside the post it passed, tied to its gate. For the year to come the gates stand open and empty, and loose plates
    /// breathe in them. At the left a head in profile, the mind lying lengthwise in it, looks along the lanes. Every number is read from
    /// year.json (Tools/frontier/predict/year); what was worked out carries its sign.
    /// </summary>
    public sealed partial class NextYear : GraphLayer
    {
        public const string Path = "Data/frontier/year";

        /// <summary>Plates of what is known on a road: one for each year shown.</summary>
        const int Known = 15;

        /// <summary>Kind of a pick made here.</summary>
        public const string Kind = "yearline";

        /// <summary>After the river, whose stage this stands on.</summary>
        public override int Order => 57;

        public override IEnumerable<string> RequiredTexts => new[] { Path };

        // ------------------------------------------------------------------ the file

        sealed class File
        {
            public string score = "", missed = "", first = "";
            public Line[] lines;

            /// <summary>For some years, what nobody could have known from the numbers: its words, its source, its page.</summary>
            public Dictionary<string, string[]> events;
        }

        /// <summary>What was not foreseen in a year.</summary>
        sealed class Happening
        {
            public int Year;
            public string Text, Source, Url;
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

            /// <summary>The year of which only a part has been measured: its newest value, not yet one of its years.</summary>
            [JsonIgnore] public int Partial;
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

        static string score = "", unforeseen = "";
        static int scored = -1;
        static Pick noted;

        /// <summary>The grey words under the heading: for a year of the past what it was reckoned from and how much came inside; for the year
        /// to come how the whole test came out, and under that how much nearer it came than the plain guesses.</summary>
        public static string Score
        {
            get
            {
                Tell();
                return score;
            }
        }

        /// <summary>For a year of the past in which something came that no rule could know: that, in one line. Else nothing.</summary>
        public static string NotForeseen
        {
            get
            {
                Tell();
                return unforeseen;
            }
        }

        /// <summary>A press on that line: its card, with where it comes from.</summary>
        public static void OpenSource()
        {
            if (noted != null) FrontierState.Picked = FrontierState.Picked == noted ? null : noted;
        }

        static Vector3 BehindTheEye()
        {
            Camera cam = GraphRoot.Instance != null ? GraphRoot.Instance.Rig.Cam : null;
            return cam != null ? cam.transform.position - cam.transform.forward : Vector3.zero;
        }

        /// <summary>The two lines of the year asked for, put together once for each year.</summary>
        static void Tell()
        {
            if (now == null)
            {
                score = unforeseen = "";
                return;
            }

            int at = now.Asked, then = at + 1;
            if (at == scored) return;
            scored = at;
            score = now.file.score ?? "";
            unforeseen = "";
            noted = null;
            if (now.file.events != null && now.file.events.TryGetValue(then.ToString(plain), out string[] e) && e.Length > 0)
            {
                Happening h = new Happening { Year = then, Text = e[0], Source = e.Length > 1 ? e[1] : "", Url = e.Length > 2 ? e[2] : "" };
                unforeseen = "Not foreseen: " + h.Text + ".";
                // it stands nowhere in the picture, so no ring and no thread go from the card: behind the eye
                noted = new Pick { Kind = Kind, Name = "Not foreseen", Data = h, Stand = BehindTheEye };
            }

            if (then >= now.next)
            {
                // "is 81 of 100 good?": against what one could say without any rule
                if (!string.IsNullOrEmpty(now.file.missed)) score += "\n" + now.file.missed;
                return;
            }

            int came = 0, inside = 0;
            bool part = false;
            foreach (Line l in now.lines)
            {
                if (!l.Guess.TryGetValue(then, out double[] g) || !l.Value.TryGetValue(then, out double real)) continue;
                came++;
                if (real >= g[1] && real <= g[2]) inside++;
                part |= l.Partial == then;
            }

            if (came == 0) return;
            score = $"Reckoned from the numbers up to {at.ToString(plain)}, as they stand today. " +
                    (part ? $"From part of {then.ToString(plain)}: {inside.ToString(plain)} of {came.ToString(plain)} are inside."
                        : $"{inside.ToString(plain)} of {came.ToString(plain)} came inside.");
        }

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
                if (l.before.HasValue)
                {
                    if (!l.Value.ContainsKey(l.beforeYear)) l.Partial = l.beforeYear;
                    l.Value[l.beforeYear] = l.before.Value;
                }
                foreach (double[] p in l.past ?? Array.Empty<double[]>())
                {
                    l.Guess[(int)p[0]] = p.Length > 5 ? new[] { p[1], p[2], p[3], p[4], p[5] } : new[] { p[1], p[2], p[3] };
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
                if (l.middle.HasValue && l.eighty != null) l.Guess[next] = l.fifty != null ? new[] { l.middle.Value, l.eighty[0], l.eighty[1], l.fifty[0], l.fifty[1] } : new[] { l.middle.Value, l.eighty[0], l.eighty[1] };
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
            public float Blade, Gate, GateWide, Past, Names, Close; // names: where they begin; where none lies past its gate they stand closer
            public float Foot, Top, Lane, Apart, Frame, Plate, Travel, Name; // lanes: their foot and top, height, the wider gap between tiers, the gate's height, a plate's half height
            public int Tiers;                    // how many tiers are shown
            public int Only;                     // the one tier that is shown, -1 all
        }

        bool built;
        Material solid, glass, behind, beam;
        Mesh roads, ray, skin;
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
                // on a phone the names stand over their roads, one line each, and a card takes the lower half: then only its tier is shown.
                // Above them the two lines under the heading, each of which may take two here
                r.Top = h - (286 + 28 * carded) * u;
                r.Foot = 104 * u;
                if (carded > 0.5f)
                {
                    r.Foot = 0.53f * h;
                    r.Tiers = picked != null ? 1 : 3;
                    r.Only = picked != null ? picked.Tier : -1;
                }

                r.Head = 10 * u + 24 * u;
                r.HeadHigh = 50 * u;
                r.Start = 66 * u;
                right = w - 6 * u;
            }
            else
            {
                // two lines stand under the heading: what it was reckoned from, and what nobody foresaw
                r.Top = h - (178 + (walked ? 66 : 28 * carded)) * u;
                r.Foot = 116 * u;
                r.HeadHigh = 264 * u;
                r.Head = 28 * u + 0.5f * r.HeadHigh;
                r.Start = r.Head + 0.5f * r.HeadHigh + 56 * u;
                right = w - 14 * u - carded * CardWide * u;
                r.Names = Widest() * r.Name + 12 * u;
            }

            float lanes = 5 * r.Tiers;
            r.Lane = (r.Top - r.Foot) / (lanes + 0.4f * (r.Tiers - 1));
            r.Apart = 0.4f * r.Lane;
            // the head with its neck reaches further down than up from the mind
            r.HeadAt = 0.5f * (r.Top + r.Foot) + (upright ? 0 : 0.12f * r.HeadHigh);
            r.Plate = Mathf.Max(3f, r.Lane * (upright ? 0.075f : 0.10f));
            if (upright)
            {
                // the gate is two thirds of a lane, and never smaller than the eye can read
                r.Frame = Mathf.Min(Mathf.Max(r.Lane * 2f / 3f, 44f), 0.86f * r.Lane);
                // the roads have the larger part of the room, the gap, the runs and the gates the rest
                float free = right - r.Start, zone = 0.40f * free;
                r.End = r.Start + free - zone;
                r.GateWide = Mathf.Min(r.Frame * 1.25f, 0.3f * zone);
                r.Gate = r.End + 0.44f * zone;
                r.Past = r.Gate + r.GateWide;
                r.Names = r.Close = r.Start;
            }
            else
            {
                // the gate fills its lane, with dark enough left that no two read as one; its name stands close behind it, and behind what
                // flew past it where something did
                r.Frame = 0.85f * r.Lane;
                r.GateWide = 2.1f * r.Frame;
                float past = 8 * u + 2.9f * MissHalf * r.GateWide + 10 * u;
                r.Past = right - r.Names - past;
                r.Gate = r.Past - r.GateWide;
                r.End = r.Gate - Mathf.Max(190 * u, 0.17f * (r.Gate - r.Start));
                r.Names = r.Past + past;
                r.Close = r.Past + 16 * u;
            }

            r.Slot = (r.End - r.Start) / Known;
            r.Blade = r.End + 8 * u;
            // the roads use the lane and never leave it; a name on a phone takes the top of it
            float name = upright ? 1.2f * r.Name : 0;
            r.Travel = Mathf.Max(2, 0.5f * (r.Lane - name) - r.Plate - 2.5f * u);
            room = r;
            Head();
        }

        /// <summary>Half the length of what lies past a gate on a wide screen, a part of the gate's breadth.</summary>
        const float MissHalf = 0.26f;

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
            said = scored = -1;
            noted = null;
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
            skin = new Mesh { name = "Year head" };
            headR = Under(AddMesh("Year head", skin, glass));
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
                picks[i].AtName = () => AtName(k);
                FrontierPicks.Add(this, picks[i], 20, 0, float.PositiveInfinity, () => Open && NextStage.Alone && Shows(lines[k]), Mode.Next);
            }

            specs.Add(known = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = HeaderSize, Align = TextAlignmentOptions.Right, Candidates = false, Priority = 400, Color = new Color(0.74f, 0.77f, 0.84f) });
            specs.Add(guessed = new LabelSpec { Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = HeaderSize, Align = TextAlignmentOptions.Left, Candidates = false, Priority = 401, Color = new Color(0.86f, 0.88f, 0.94f) });

            labels.Replace(this, specs);
            FrontierCards.Register(Kind, p => p.Data is Line l ? Card(l) : p.Data is Happening h ? Card(h) : null);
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
            // on a phone the year's card lies over the lower lanes: it is of no one road, and fifteen do not fit above it
            float card = p?.Kind == Kind && !(upright && p.Data is Happening) ? 1 : 0;
            if (picked == was && card == cardTo) return;
            cardTo = card;
            // a phone does not slide its lanes about: it takes the other layout at once
            if (upright) shaped = -1;
            changed = true;
        }

        void Turned(Mode mode)
        {
            // a road has no place in the other ways of seeing
            if (mode != Mode.Next && FrontierState.Picked?.Kind == Kind) FrontierState.Picked = null;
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

        // ------------------------------------------------------------------ where a name stands

        /// <summary>Where a lane's name begins: on a phone over its road, else right of its gate, closer where nothing lies past it.</summary>
        float NameX => year + 1 >= next ? room.Close : room.Names;

        float NameY(Line l) => upright ? LaneY(l) + 0.5f * room.Lane - 0.6f * room.Name : LaneY(l);

        float NameEnd(int index) => NameX + NextLayer.Em(names[index].Text) * room.Name + 7 * room.Unit;

        /// <summary>The end of a lane's name, for the card's line; and on a phone, where the line comes from below, a place to the right of
        /// every name under it.</summary>
        (Vector3 end, Vector3 clear) AtName(int index)
        {
            Line l = lines[index];
            float end = NameEnd(index), clear = end;
            for (int i = 0; upright && i < lines.Length; i++)
            {
                if (Shows(lines[i]) && LaneY(lines[i]) < LaneY(l)) clear = Mathf.Max(clear, NameEnd(i));
            }

            return (World(end, NameY(l)), World(clear + 5 * room.Unit, NameY(l)));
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

        /// <summary>Seconds: the old gate closes into a plate and drops onto the road; the new one opens; what came flies in. While the years
        /// play, one a second, what came stands for more than six tenths of each.</summary>
        const float Closes = 0.22f, Opens = 0.14f, Flies = 0.22f, Tied = 0.10f, Settled = 1.1f;

        float Opening0 => stepped ? 0.12f : 0;
        float Flight0 => stepped ? 0.16f : 0.14f;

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
                    if (guess.Length > 4)
                    {
                        g.Low50 = In(guess[3]);
                        g.High50 = In(guess[4]);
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
            string came = l.name + (l.Partial == to + 1 ? ": so far " : ": came ") + Words(l, real, prior); // a year that is not over has not come yet
            if (real >= g[1] && real <= g[2])
            {
                result = came + ", inside";
                return;
            }

            // a near miss may read like the end of the range it missed: "came 69.8, not 69.2 to 69.8" would be nonsense
            double end = real < g[1] ? g[1] : g[2];
            bool same = l.Change && !double.IsNaN(prior) && prior != 0 ? Signed(real, prior) == Signed(end, prior) : Bare(l, real) == Bare(l, end);
            result = came + (same ? ", just outside " : ", not ") + Range(l, g[1], g[2], prior);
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

        static Card Card(Happening h)
        {
            string host = Uri.TryCreate(h.Url, UriKind.Absolute, out Uri link) ? " (" + link.Host + ")" : "";
            return new Card
            {
                Title = "Not foreseen", Subtitle = "What came in " + h.Year.ToString(plain) + " and no rule could know", Text = h.Text + ".",
                Source = h.Source + host, Accent = Color.white
            };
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
                if (g.Length > 4) card.Row("Half the time", "\u2248 " + Bare(l, g[3]) + " to " + Full(l, g[4]));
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
            float high = room.Frame * grow, low = y - 0.5f * high, x = room.Gate + 0.5f * room.GateWide, w = room.GateWide, thick = room.Plate * (upright ? 1 : 1.3f);
            void One(float at, float aside, float half, float thin, float bright, float lean)
            {
                float middle = low + at * high;
                breath = Mathf.Repeat(0.6180339f * l.Index + at, 1);
                Cut(x + aside * w, middle - lean * thick, middle, middle + lean * thick, half * w * grow, thin * thick * grow, Loose, l.Index, l.Tier, shade * bright);
            }

            if (upright)
            {
                float mid = Mathf.Clamp(g.Guess, 0.30f, 0.70f), tip = (Mathf.Repeat(l.Index * 0.618f, 1) - 0.5f) * 0.45f;
                One(mid, -0.03f, 0.30f, 0.95f, 1.35f, tip);
                One(0.16f, 0.18f, 0.12f, 0.46f, 0.80f, -tip);
                One(0.84f, -0.17f, 0.12f, 0.46f, 0.80f, -0.6f * tip);
                return;
            }

            // small, a little tilted and apart, so that none is taken for what came: most of them about the middle guess
            float m = Mathf.Clamp(g.Guess, 0.30f, 0.70f), turn = (Mathf.Repeat(l.Index * 0.618f, 1) - 0.5f) * 0.3f + 0.3f;
            One(m, -0.16f, 0.130f, 0.62f, 1.25f, turn);
            One(m + 0.13f, 0.12f, 0.095f, 0.48f, 1.00f, -0.7f * turn);
            One(m - 0.14f, 0.13f, 0.075f, 0.40f, 0.85f, 0.5f * turn);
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

        /// <summary>A road whose publisher has no newer figure: a small cut piece closes it, and dots lead on to where the guess begins.</summary>
        void Ended(Line l, float x, float y, float shade)
        {
            float u = room.Unit, thick = room.Plate, wide = Mathf.Max(4 * u, 0.16f * room.Slot), from = x + wide + 2.5f * u;
            Bar(x, y - 1.9f * thick, x + wide, y + 1.9f * thick, Plate, l.Index, l.Tier, shade * 1.35f);
            float dot = Mathf.Max(2.2f * u, 0.55f * thick), step = 3.6f * dot;
            for (float at = from + dot; at < room.Blade - 5 * u; at += step) Cut(at, y, y, y, dot, 0.7f * dot, Run, l.Index, l.Tier, shade * 0.95f, 0.6f);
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
            if (upright)
            {
                half = 0.40f * room.GateWide;
                float off = thick + 2.5f * u + Mathf.Clamp01(far) * Mathf.Max(3 * u, 0.5f * (room.Lane - high));
                y = gateY + (over ? 1 : -1) * (0.5f * high + off);
            }
            else
            {
                // the gate fills the lane: what passed it lies beside it, at the post it passed, and stays in its lane
                half = MissHalf * room.GateWide;
                y = gateY + (over ? 1 : -1) * (0.5f * high - 0.15f * thick + Mathf.Clamp01(far) * 0.5f * (room.Lane - high));
            }

            // what came above lies nearer the gate than what came below, so that neighbours do not meet
            x = room.Past + (upright ? 3 * u : 8 * u) + half + (over ? 0 : upright ? 0.35f * half : 0.9f * half);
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

                for (int k = Known - 2; k >= 0 && shownThere[Known - 1] < 0.5f && !closing; k--)
                {
                    if (shownThere[k] < 0.5f) continue;
                    Ended(l, SlotX(k) + 0.47f * slot + 1.5f * u, shownY[k], shade);
                    break;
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
                else Arrived(l, g, gateY, shade, Smooth((since - Flight0 - Flies) / Tied));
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

        /// <summary>
        /// The head in profile, few panes of glass, looking to the right: the places of its corners, z ahead (to the right), y up, x
        /// toward the viewer, the crown about one over the chin. First its outline, from the nape over the crown, down the brow, the nose,
        /// the lips and the chin and round the neck; then what lies within and gives the panes their lean.
        /// </summary>
        static readonly Dictionary<string, Vector3> Profile = new Dictionary<string, Vector3>
        {
            { "nape", P(-0.215f, 0.235f) }, { "low", P(-0.355f, 0.375f) }, { "occ", P(-0.455f, 0.565f) }, { "back", P(-0.430f, 0.775f) }, { "topb", P(-0.270f, 0.945f) },
            { "crown", P(0.020f, 1.020f) }, { "fore1", P(0.275f, 0.935f) }, { "fore", P(0.385f, 0.800f) }, { "brow", P(0.430f, 0.655f) }, { "nasion", P(0.388f, 0.588f) },
            { "bridge", P(0.462f, 0.500f) }, { "tip", P(0.555f, 0.392f) }, { "under", P(0.432f, 0.345f) }, { "phil", P(0.422f, 0.308f) }, { "ulip", P(0.466f, 0.264f) },
            { "mouth", P(0.400f, 0.224f) }, { "llip", P(0.450f, 0.182f) }, { "fold", P(0.385f, 0.128f) }, { "chin", P(0.432f, 0.062f) }, { "chinb", P(0.362f, -0.012f) },
            { "uchin", P(0.205f, -0.005f) }, { "throat", P(0.075f, -0.035f) }, { "neckf", P(0.165f, -0.320f) }, { "neckb", P(-0.335f, -0.285f) },
            { "eye", P(0.265f, 0.580f, 0.10f) }, { "wing", P(0.355f, 0.378f, 0.07f) }, { "lips", P(0.295f, 0.224f, 0.09f) }, { "cheek", P(0.165f, 0.415f, 0.30f) },
            { "jaw", P(-0.045f, 0.165f, 0.24f) }, { "side", P(0.180f, 0.070f, 0.17f) }, { "ear", P(-0.075f, 0.470f, 0.40f) }, { "temple", P(0.135f, 0.745f, 0.32f) },
            { "skull", P(-0.200f, 0.720f, 0.32f) }, { "neck", P(-0.085f, -0.070f, 0.20f) }
        };

        static Vector3 P(float ahead, float up, float near = 0) => new Vector3(near, up, ahead);

        /// <summary>The panes of the side one sees; the far side is its mirror.</summary>
        const string Panes =
            "crown fore1 temple,fore1 fore temple,fore brow temple,brow eye temple,brow nasion eye,nasion bridge eye,bridge wing eye,bridge tip wing,tip under wing," +
            "under phil wing,phil lips wing,phil ulip lips,ulip mouth lips,mouth llip lips,llip fold lips,fold side lips,fold chin side,chin chinb side,chinb uchin side," +
            "uchin throat side,throat jaw side,side jaw lips,lips jaw cheek,lips cheek wing,wing cheek eye,eye cheek ear,eye ear temple,temple ear skull,crown temple skull," +
            "crown skull topb,topb skull back,back skull occ,occ skull ear,occ ear low,low ear jaw,low jaw nape,cheek jaw ear,nape jaw neck,jaw throat neck," +
            "throat neckf neck,neckf neckb neck,neckb nape neck";

        const string Outline = "nape low occ back topb crown fore1 fore brow nasion bridge tip under phil ulip mouth llip fold chin chinb uchin throat neckf neckb nape";

        /// <summary>The ridges within that catch light: the brow, the line of the lips, the wing of the nose, the jaw.</summary>
        static readonly (string a, string b, float light)[] Ridges =
            { ("brow", "eye", 0.8f), ("mouth", "lips", 1f), ("under", "wing", 0.6f), ("chinb", "side", 0.55f), ("side", "jaw", 0.7f), ("jaw", "low", 0.35f) };

        /// <summary>From the back of the skull to the tip of the nose; the middle of that, and the height the head turns about.</summary>
        const float SkullLong = 1.01f, Middling = 0.05f, TurnsAt = 0.47f;

        /// <summary>How far the panes come toward the viewer, against how broad they are.</summary>
        const float Deep = 0.55f;

        /// <summary>Where the mind lies, how long it is, where the look starts: at the brow.</summary>
        static readonly Vector3 Within = P(-0.015f, 0.665f), Brow = P(0.445f, 0.652f, 0.05f);

        /// <summary>A place of the head from the point it turns about, in the picture's own measure.</summary>
        Vector3 OnHead(Vector3 p, float near)
        {
            float s = room.HeadHigh / SkullLong, x = room.Head + (p.z - Middling) * s, y = room.HeadAt + (p.y - TurnsAt) * s;
            // the eye would push what stands out of the picture away from its middle: it is drawn in by as much, so that the profile keeps its lines
            float eye = 0.5f * room.High / Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f), far = (eye - near) / eye;
            x = 0.5f * room.Wide + (x - 0.5f * room.Wide) * far;
            y = 0.5f * room.High + (y - 0.5f * room.High) * far;
            return At(x, y, near) - At(room.Head, room.HeadAt);
        }

        /// <summary>Which edges of the panes are lit, and how much.</summary>
        static Dictionary<string, float> Edges()
        {
            Dictionary<string, float> light = new Dictionary<string, float>(StringComparer.Ordinal);
            void Light(string a, string b, float how) => light[string.CompareOrdinal(a, b) < 0 ? a + " " + b : b + " " + a] = how;
            string[] round = Outline.Split(' ');
            for (int i = 1; i < round.Length; i++) Light(round[i - 1], round[i], 1);
            Light("neckf", "neckb", 0.3f);
            foreach ((string a, string b, float how) in Ridges) Light(a, b, how);
            return light;
        }

        static (Vector3 a, Vector3 b, Vector3 c, Vector3 lit)[] near;

        /// <summary>
        /// The near side of the same head for others who need one (the other mind that helpers bargain with): the corners of each pane, z ahead,
        /// y up, x toward the viewer, round the point it turns about, one from crown to chin; and how much the edge opposite each corner is lit.
        /// </summary>
        internal static (Vector3 a, Vector3 b, Vector3 c, Vector3 lit)[] NearSide
        {
            get
            {
                if (near != null) return near;
                Dictionary<string, float> light = Edges();
                float Lit(string a, string b) => light.TryGetValue(string.CompareOrdinal(a, b) < 0 ? a + " " + b : b + " " + a, out float how) ? how : 0;
                Vector3 Place(string n) => new Vector3(Deep * Profile[n].x, Profile[n].y - TurnsAt, Profile[n].z - Middling);
                string[] panes = Panes.Split(',');
                near = new (Vector3, Vector3, Vector3, Vector3)[panes.Length];
                for (int i = 0; i < panes.Length; i++)
                {
                    string[] n = panes[i].Split(' ');
                    near[i] = (Place(n[0]), Place(n[1]), Place(n[2]), new Vector3(Lit(n[1], n[2]), Lit(n[2], n[0]), Lit(n[0], n[1])));
                }

                return near;
            }
        }

        /// <summary>The head for this shape of screen.</summary>
        void Head()
        {
            if (skin == null) return;
            Dictionary<string, float> light = Edges();

            float s = room.HeadHigh / SkullLong;
            List<Vector3> v = new List<Vector3>(), lit = new List<Vector3>();
            foreach (string pane in Panes.Split(','))
            {
                string[] n = pane.Split(' ');
                for (int side = 1; side >= -1; side -= 2)
                {
                    // clockwise as one sees it on this side, the other way round on the far one
                    string[] c = side > 0 ? n : new[] { n[0], n[2], n[1] };
                    Vector3 l = Vector3.zero;
                    for (int k = 0; k < 3; k++)
                    {
                        v.Add(OnHead(Profile[c[k]], side * Deep * Profile[c[k]].x * s));
                        string a = c[(k + 1) % 3], b = c[(k + 2) % 3];
                        light.TryGetValue(string.CompareOrdinal(a, b) < 0 ? a + " " + b : b + " " + a, out float how);
                        l[k] = how;
                    }

                    for (int k = 0; k < 3; k++) lit.Add(l);
                }
            }

            skin.Clear();
            Facets(v.ToArray(), lit.ToArray(), HeadGlass, skin);
        }

        static Mesh Facets(Vector3[] v, Vector3[] lit, int kind, Mesh mesh)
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
                    // (the head's inner sides are all but dark: with all edges lit it would be a net of wires)
                    about[t + k] = new Vector4(Mathf.Repeat(t / 3 * 0.618034f, 1), 0, kind == HeadGlass ? 2.002f : 2.008f, 1);
                    order[t + k] = t + k;
                }
            }

            mesh.SetVertices(v);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, turn);
            mesh.SetUVs(2, about);
            mesh.SetTriangles(order, 0);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(6, 6, 6));
            return mesh;
        }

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

            return Facets(v.ToArray(), lit.ToArray(), Gem, new Mesh { name = "Year mind" });
        }

        // ------------------------------------------------------------------ a frame

        /// <summary>Seconds the beam rests on a lane, and the light takes to run along it to the gate.</summary>
        const float Rests = 2.6f, Travels = 1.1f;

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
                // under another tab a road's card, or the year's, would stand beside things it says nothing of
                if (!NextState.Yearly && FrontierState.Picked?.Kind == Kind) FrontierState.Picked = null;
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
            if (FrontierState.Picked?.Data is Happening told && told.Year != asked + 1) FrontierState.Picked = null;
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
            float want = Mathf.Clamp(Mathf.Atan2(gy - y, gx - x + room.HeadHigh) * Mathf.Rad2Deg * 0.4f, -8, 8);
            nod = Mathf.Lerp(nod, want, 1 - Mathf.Exp(-4 * dt));
            Vector3 at = At(x, y);
            Quaternion look = Quaternion.Euler(0, 0, nod);
            head.localPosition = at;
            head.localRotation = look;
            float s = room.HeadHigh / SkullLong;
            gem.localPosition = OnHead(Within, 0);
            // long ahead, as the head looks: its length is 2.62 of its radius
            float stone = 0.60f / 2.62f * s * px;
            gem.localScale = new Vector3(stone, stone, stone);
            // never quite still: it turns about its own length, so that the point stays where the head looks
            gem.localRotation = Quaternion.Euler(0, 90, 0) * Quaternion.Euler(0, 0, FlowClock.Wrapped * (102f / 4096) * 360);

            Vector3 eye = at + look * OnHead(Brow, Deep * Brow.x * s), goal = At(gx, gy);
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
                label.Data = World(NameX, NameY(l));
                label.PixelOffset = Vector2.zero;
            }

            if (words)
            {
                labels.SetText(known, year.ToString(plain));
                labels.SetText(guessed, (year + 1).ToString(plain) + (year + 1 >= next ? ", guessed" : year + 2 == next ? ", guessed and so far" : ", guessed and come"));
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
