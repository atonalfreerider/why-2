using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>What build_power.py wrote: the states, their fleets, the sea roads and the moves between states.</summary>
    internal sealed class PowerFacts
    {
        public const string Path = "Data/frontier/power";
        const string SharedKey = "frontier.power";

        public sealed class State
        {
            public string id;

            /// <summary>Dollars a person a year; its share of what people earn, in percent; whether the first is an estimate.</summary>
            public double spend;

            public float share;
            public bool rough;

            /// <summary>Billions of dollars a year for soldiers, and its place among the twenty lands.</summary>
            public float military;

            public int rank, countries;
            public float democracy, warheads;

            /// <summary>Its last three moves: date, what, given 1 or withheld 0, by whom, and not answered 0, answered in kind 1, made by both together 2.</summary>
            public List<object[]> moves;
        }

        /// <summary>A group of ships: the middle of its round in its state's tile, the round's turn and half axes, how many ships.</summary>
        public sealed class Fleet
        {
            public string zone;
            public int tile, ships;
            public float u, v, turn, a, b;
        }

        /// <summary>
        /// Goods between two lands on one way: billions of dollars a year there and back, and the roads it takes (1-based, negative:
        /// backwards, 0: over the map's edge). Where the way depends on the year: from when on, the share of its ships before and after.
        /// </summary>
        public sealed class Way
        {
            public string from, to;
            public float[] bn, then;
            public int[] way;
        }

        /// <summary>A narrow place on the sea: where it is, the road through it, and what its name says from which year on.</summary>
        public sealed class Strait
        {
            public string id, name, text;
            public int tile, road;
            public float u, v;
            public List<object[]> says;
            public List<Line> rows;

            /// <summary>From when on it is mostly shut, and the share of its ships that still pass.</summary>
            public float[] shut;
        }

        public sealed class Line
        {
            public string label, value;
            public float share;
            public Origin of;
        }

        public sealed class Origin
        {
            public string source, url, note, when;
        }

        /// <summary>The path of stones between two states.</summary>
        public sealed class Trail
        {
            public string from, to, name;
            public string[] sides;
            public float[] line;
            public List<Round> rounds;

            /// <summary>Year, average tariff of the first side on the second, and back, percent.</summary>
            public List<float[]> rates;

            /// <summary>Moves withheld and how many were answered in kind within two weeks; moves given and how many were returned.</summary>
            public int withheld, struckBack, given, returned;
        }

        /// <summary>A move by one side (0 or 1): given 1, withheld 0; with how many days the other took to answer in kind, null when it did not.</summary>
        public sealed class Round
        {
            public float t, given;
            public int by;
            public int? answer;
            public string text, date;
        }

        /// <summary>An alliance: its name on the map, a shorter one for cards, and for every land in it when its countries joined, earliest first.</summary>
        public sealed class Pact
        {
            public string name, brief;
            public Dictionary<string, float[]> joined;
        }

        public List<State> zones;
        public List<Fleet> fleets;

        /// <summary>Each road's points at the 2025 layout: x, z, half width, one after the other.</summary>
        public List<float[]> roads;

        public List<Way> ways;
        public List<Strait> straits;
        public List<Trail> paths;

        public List<Pact> pacts;

        /// <summary>The year shown stands for all of it: what has come to hold by its end holds.</summary>
        public static float Now => FrontierRoot.Year + 0.98f;

        /// <summary>What a land makes in a year against 2025, 0 to 1 before it: its force and its trade in years without numbers follow it (assumed).</summary>
        public static float Made(FrontierLand land, int zone, float year) =>
            Mathf.Min(1, (float)(land.Income(zone, year) * land.Population(zone, year) / land.Population(zone, FrontierLand.BaseYear)));

        static readonly object gate = new object();

        /// <summary>The facts, read once: layers of one tier prepare side by side.</summary>
        public static PowerFacts Of(GraphContext ctx)
        {
            lock (gate)
            {
                PowerFacts f = ctx.Shared<PowerFacts>(SharedKey);
                string text = f == null ? ctx.Text(Path) : null;
                if (text == null) return f;
                f = JsonConvert.DeserializeObject<PowerFacts>(text);
                ctx.Share(SharedKey, f);
                return f;
            }
        }
    }

    /// <summary>The outline of every land a little off its coast, as closed loops of evenly spaced points, traced once from the ground's stored field.</summary>
    internal sealed class Shoreline
    {
        /// <summary>World units outside the coast: clear of the cliffs, inside the narrowest strait between two lands.</summary>
        const float Off = 0.012f;

        public const string SharedKey = "frontier.shore";

        /// <summary>Outlines shorter than this are islets that would only read as noise.</summary>
        const float Shortest = 0.2f;

        public struct Loop
        {
            public int Tile, Start, Count;

            /// <summary>World units between two points, at the 2025 size.</summary>
            public float Step;

            public float Length => Step * Count;
        }

        public readonly List<Loop> Loops = new List<Loop>();
        public readonly List<Vector2> Points = new List<Vector2>(20_000);

        public static Shoreline Trace(FrontierLand land)
        {
            Shoreline shore = new Shoreline();
            int n = land.Size;
            float[] f = new float[n * n];
            int[] next = new int[2 * n * n];
            Vector2[] at = new Vector2[2 * n * n];
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                Smooth(land, t.Index, n, f);
                shore.Tile(t, n, f, next, at);
            }

            return shore;
        }

        /// <summary>The field as the shader reads it: its cubic spline at the texels' middles.</summary>
        static void Smooth(FrontierLand land, int tile, int n, float[] f)
        {
            int o = tile * n * n;
            for (int j = 0; j < n; j++)
            {
                for (int i = 0; i < n; i++)
                {
                    float sum = 0;
                    for (int y = -1; y <= 1; y++)
                    {
                        int r = o + Mathf.Clamp(j + y, 0, n - 1) * n;
                        float w = y == 0 ? 4 : 1;
                        sum += w * (land.Field[r + Mathf.Max(0, i - 1)].y + 4 * land.Field[r + i].y + land.Field[r + Mathf.Min(n - 1, i + 1)].y);
                    }

                    f[j * n + i] = sum / 36f + Off;
                }
            }
        }

        /// <summary>One tile's loops, land to the left of the way they run (marching squares).</summary>
        void Tile(FrontierLand.Tile t, int n, float[] f, int[] next, Vector2[] at)
        {
            for (int k = 0; k < next.Length; k++) next[k] = -1;
            float cell = 2 * t.half / n;

            // an edge's number: 2 per texel, first toward +u, then toward +v
            int Cross(int i, int j, bool up)
            {
                int k = 2 * (j * n + i) + (up ? 1 : 0);
                float a = f[j * n + i], b = up ? f[(j + 1) * n + i] : f[j * n + i + 1];
                float s = a / (a - b);
                at[k] = new Vector2((i + 0.5f + (up ? 0 : s)) * cell - t.half, (j + 0.5f + (up ? s : 0)) * cell - t.half);
                return k;
            }

            for (int j = 0; j < n - 1; j++)
            {
                for (int i = 0; i < n - 1; i++)
                {
                    int k = j * n + i;
                    int mask = (f[k] > 0 ? 1 : 0) | (f[k + 1] > 0 ? 2 : 0) | (f[k + n + 1] > 0 ? 4 : 0) | (f[k + n] > 0 ? 8 : 0);
                    if (mask == 0 || mask == 15) continue;
                    int bottom = 0, right = 1, top = 2, left = 3;
                    int Side(int s) => s == bottom ? Cross(i, j, false) : s == right ? Cross(i + 1, j, true) : s == top ? Cross(i, j + 1, false) : Cross(i, j, true);
                    void Join(int a, int b) => next[Side(a)] = Side(b);
                    switch (mask)
                    {
                        case 1: Join(bottom, left); break;
                        case 2: Join(right, bottom); break;
                        case 3: Join(right, left); break;
                        case 4: Join(top, right); break;
                        case 5: Join(bottom, left); Join(top, right); break;
                        case 6: Join(top, bottom); break;
                        case 7: Join(top, left); break;
                        case 8: Join(left, top); break;
                        case 9: Join(bottom, top); break;
                        case 10: Join(right, bottom); Join(left, top); break;
                        case 11: Join(right, top); break;
                        case 12: Join(left, right); break;
                        case 13: Join(bottom, right); break;
                        case 14: Join(left, bottom); break;
                    }
                }
            }

            List<Vector2> line = new List<Vector2>(4000);
            for (int k = 0; k < next.Length; k++)
            {
                if (next[k] < 0) continue;
                line.Clear();
                int e = k;
                while (next[e] >= 0)
                {
                    line.Add(at[e]);
                    int to = next[e];
                    next[e] = -1;
                    e = to;
                }

                if (e == k) Close(t, line);
            }
        }

        /// <summary>A loop of any points: rounded a little, spaced evenly and kept if it goes round land.</summary>
        void Close(FrontierLand.Tile t, List<Vector2> line)
        {
            int n = line.Count;
            if (n < 8) return;
            Vector2[] p = line.ToArray(), q = new Vector2[n];
            for (int round = 0; round < 3; round++)
            {
                for (int i = 0; i < n; i++) q[i] = 0.25f * p[(i + n - 1) % n] + 0.5f * p[i] + 0.25f * p[(i + 1) % n];
                (p, q) = (q, p);
            }

            float area = 0, length = 0;
            for (int i = 0; i < n; i++)
            {
                Vector2 a = p[i], b = p[(i + 1) % n];
                area += a.x * b.y - a.y * b.x;
                length += (b - a).magnitude;
            }

            // a lake's shore runs the other way round
            if (area <= 0 || length < Shortest) return;
            float step = Mathf.Clamp(1.6f * t.half / 320f, 0.0040f, 0.0085f);
            int count = Mathf.Max(12, Mathf.RoundToInt(length / step));
            step = length / count;
            Loops.Add(new Loop { Tile = t.Index, Start = Points.Count, Count = count, Step = step });
            float gone = 0;
            int at = 0;
            float side = (p[1 % n] - p[0]).magnitude;
            for (int i = 0; i < count; i++)
            {
                float want = i * step;
                while (gone + side < want && at < n - 1)
                {
                    gone += side;
                    at++;
                    side = (p[(at + 1) % n] - p[at]).magnitude;
                }

                Points.Add(Vector2.Lerp(p[at], p[(at + 1) % n], side > 1e-9f ? (want - gone) / side : 0));
            }
        }

        public Vector2 At(Loop l, float i)
        {
            i -= l.Count * Mathf.Floor(i / l.Count);
            int a = Mathf.Min((int)i, l.Count - 1);
            return Vector2.Lerp(Points[l.Start + a], Points[l.Start + (a + 1) % l.Count], i - a);
        }
    }

    /// <summary>
    /// States: round every land a wall as high on the ruler as what its state spends for a person a year, with gates that stand
    /// open where people vote, the wider the freer. On it and off its coasts its soldiers, one light for a billion dollars a year.
    /// A picked land shows its alliances: one after the other, the walls of all their members glow in one slow pulse. Under the
    /// other lenses, and from afar, there are no walls: the coast itself is the outline.
    /// </summary>
    public sealed class FrontierPowerLayer : GraphLayer
    {
        public override int Order => 62;
        public override string[] Needs => FrontierLand.Alone;

        public override IEnumerable<string> RequiredTexts => new[] { PowerFacts.Path };

        /// <summary>How bright the lands stay while their states are the question; the picked one, and the others then.</summary>
        const float LandLight = 0.60f, PickedLight = 0.80f, OtherLight = 0.16f;

        /// <summary>The same for walls and soldiers: those of the others while a land is picked, and its own soldiers.</summary>
        const float OtherWalls = 0.38f, OtherForce = 0.10f, OwnForce = 1.35f;

        /// <summary>The shade behind the names of this lens: other lights may cross them.</summary>
        internal static readonly Color Behind = new Color(0.01f, 0.015f, 0.025f, 0.6f);

        /// <summary>Under this index of democracy (0 to 1) a state's gates are shut; above it their doors swing out, at 1 by so many degrees.</summary>
        const float GatesFrom = 0.3f, WideOpen = 112f;

        /// <summary>World units: a gate, the towers beside it, two ships of a group side by side.</summary>
        const float GateWidth = 0.15f, TowerWidth = 0.021f, Apart = 0.030f;

        const int TowerSides = 20;

        /// <summary>Half the opening a road of ships needs in a wall, at least.</summary>
        const float SeaGate = 0.055f;

        /// <summary>Seconds the pulse of one alliance takes.</summary>
        const float PulseSeconds = 4.2f;

        /// <summary>Points of all outlines in a row of their texture.</summary>
        const int ShoreWidth = 1024;

        static readonly int ShowId = Shader.PropertyToID("_Show"), GhostId = Shader.PropertyToID("_Ghost"), ZTestId = Shader.PropertyToID("_ZTest"), ZWriteId = Shader.PropertyToID("_ZWrite"),
            ShoreId = Shader.PropertyToID("_Shore"), StateId = Shader.PropertyToID("_FrState"),
            ForceId = Shader.PropertyToID("_Force"), FleetId = Shader.PropertyToID("_Fleet");

        struct Gate
        {
            public Shoreline.Loop Loop;
            public int Zone;
            public Vector2 At, Out;

            /// <summary>Half its width, and how far its doors stand open, 0 to 1.</summary>
            public float Half, Open;
        }

        /// <summary>A group of ships on its round, and what to point at in its middle.</summary>
        struct Flock
        {
            public PowerFacts.Fleet Fleet;
            public float Phase;
            public Pick Pick;
        }

        FrontierLand land;
        PowerFacts facts;
        PowerFacts.State[] states;
        Shoreline shore;
        float[] high;                                         // the wall at every point of the outlines: 1, or 0 where a gate stands open
        readonly List<Gate> gates = new List<Gate>();
        readonly List<Flock> flocks = new List<Flock>();
        FrontierFleets fleets;                                // where they are while the lands are of another size
        readonly PowerMesh wall = new PowerMesh(), lights = new PowerMesh();
        Material wallMaterial, ghostMaterial, lightMaterial;
        MeshRenderer wallRenderer, ghostRenderer, lightRenderer;
        readonly Vector4[] shown = new Vector4[32], force = new Vector4[32];
        readonly float[] coast = new float[32], ships = new float[32], heads = new float[32], guards = new float[32];     // by tile the length of its walls, by land its ships today; by tile the lights its walls can bear
        float forceYear = float.NaN;
        readonly float[] bright = new float[32], lit = new float[32], pulse = new float[32];
        int spare = 1;                                        // a phone draws one light in three, and walls with a third of the points
        float own, ruled, whole, sincePick, walked, sailed;   // seconds, as those on foot and those at sea count them
        bool dimmed;

        int picked = -1;
        float[][][] joined;                                   // for each alliance and land, when its countries joined, or null
        float[,] part;                                        // the share of a land's countries in an alliance in the year shown
        int[] members, lands;                                 // an alliance's countries, and the lands they lie in
        readonly List<int> company = new List<int>(16);       // the picked land's alliances
        float joinedAt = float.NaN;
        LabelSpec pactLabel;
        int pactShown = -1, pactSaid = -1, pactVersion = -1;

        void Awake() => spare = SystemInfo.deviceType == DeviceType.Handheld ? 3 : 1;

        /// <summary>What a zone's state spends for a person in the year shown, dollars.</summary>
        double Spending(int zone) => states[zone].spend * land.Income(zone, FrontierRoot.Year);

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            facts = PowerFacts.Of(ctx);
            if (land == null || facts == null) return;
            states = new PowerFacts.State[land.Zones.Count];
            foreach (PowerFacts.State s in facts.zones) states[land.ZoneOf(s.id)] = s;
            joined = new float[facts.pacts.Count][][];
            for (int b = 0; b < joined.Length; b++)
            {
                joined[b] = new float[states.Length][];
                foreach (KeyValuePair<string, float[]> j in facts.pacts[b].joined) joined[b][land.ZoneOf(j.Key)] = j.Value;
            }

            part = new float[joined.Length, states.Length];
            members = new int[joined.Length];
            lands = new int[joined.Length];
            shore = Shoreline.Trace(land);
            ctx.Share(Shoreline.SharedKey, shore);
            high = new float[shore.Points.Count];
            for (int i = 0; i < high.Length; i++) high[i] = 1;
            foreach (Shoreline.Loop l in shore.Loops) BuildWall(l);
            BuildForce();
            BuildPassers();
        }

        // ---------------------------------------------------------------- the wall

        /// <summary>A place where a wall opens: a gate, or the water a road of ships needs.</summary>
        struct Opening
        {
            public float At, Half;
            public bool Sea;

            public float From => At - Half;
            public float To => At + Half;

            public static Opening Of(float from, float to) => new Opening { At = 0.5f * (from + to), Half = 0.5f * (to - from), Sea = true };
        }

        /// <summary>Where the sea roads run through a loop or touch it: ports, canals, and straits narrower than this map can draw them.</summary>
        List<Opening> Passages(Shoreline.Loop l)
        {
            List<Opening> at = new List<Opening>();
            Vector2 centre = land.Centre(l.Tile), low = Vector2.positiveInfinity, top = Vector2.negativeInfinity;
            for (int i = 0; i < l.Count; i++)
            {
                low = Vector2.Min(low, shore.Points[l.Start + i]);
                top = Vector2.Max(top, shore.Points[l.Start + i]);
            }

            bool[] wet = new bool[l.Count];
            foreach (float[] road in facts.roads)
            {
                for (int k = 3; k + 2 < road.Length; k += 3)
                {
                    Vector2 a = new Vector2(road[k - 3], road[k - 2]) - centre, b = new Vector2(road[k], road[k + 1]) - centre;
                    float near = FrontierTradeLayer.Spread * Mathf.Max(road[k - 1], road[k + 2]) + 0.7f * TowerWidth;
                    if (Mathf.Max(a.x, b.x) < low.x - near || Mathf.Min(a.x, b.x) > top.x + near || Mathf.Max(a.y, b.y) < low.y - near || Mathf.Min(a.y, b.y) > top.y + near) continue;
                    for (int i = 0; i < l.Count; i++)
                    {
                        Vector2 p = shore.Points[l.Start + i] - a;
                        float t = Mathf.Clamp01(Vector2.Dot(p, b - a) / Mathf.Max((b - a).sqrMagnitude, 1e-9f));
                        wet[i] |= (p - t * (b - a)).sqrMagnitude < near * near;
                    }
                }
            }

            // each stretch the ships touch is one opening; two with only a little wall between them are one as well
            int dry = Mathf.Max(0, System.Array.IndexOf(wet, false));
            float little = 4 * TowerWidth / l.Step;
            for (int i = 0; i < l.Count; i++)
            {
                if (!wet[(dry + i) % l.Count]) continue;
                int last = i;
                while (last + 1 < l.Count && wet[(dry + last + 1) % l.Count]) last++;
                float half = Mathf.Max(SeaGate / l.Step, 0.5f * (last - i + 1)), a = dry + 0.5f * (i + last) - half, b = a + 2 * half;
                if (at.Count > 0 && a - at[at.Count - 1].To < little) at[at.Count - 1] = Opening.Of(Mathf.Min(a, at[at.Count - 1].From), b);
                else at.Add(Opening.Of(a, b));
                i = last;
            }

            if (at.Count > 1 && at[0].From + l.Count - at[at.Count - 1].To < little)
            {
                at[0] = Opening.Of(at[at.Count - 1].From - l.Count, at[0].To);
                at.RemoveAt(at.Count - 1);
            }

            for (int i = 0; i < at.Count; i++) at[i] = new Opening { At = Mathf.Repeat(at[i].At, l.Count), Half = Mathf.Min(at[i].Half, 0.45f * l.Count), Sea = true };
            return at;
        }

        /// <summary>Points between two places of a loop, the short way round.</summary>
        static float Between(float a, float b, int count) => Mathf.Min(Mathf.Abs(a - b), count - Mathf.Abs(a - b));

        /// <summary>Where a wall opens, as points along its loop: for the roads, then gates by the largest cities near the coast, then wherever it is longest without one.</summary>
        List<Opening> Openings(Shoreline.Loop l, float width)
        {
            List<Opening> at = Passages(l);
            if (l.Length < 0.8f) return at;
            int want = at.Count + Mathf.Clamp(Mathf.RoundToInt(l.Length / 1.5f), 1, 7);
            float apart = Mathf.Max(0.42f, 3f * width) / l.Step, half = 0.5f * width / l.Step;
            int zone = land.Tiles[l.Tile].Zone;
            // how far a place is from an opening: from its middle, or from the shore of a road's
            float Far(Opening o, float i) => Between(o.At, i, l.Count) + (o.Sea ? 0.6f * apart - o.Half : 0);
            bool Free(float i) => !at.Exists(o => Far(o, i) < apart);

            foreach (FrontierLand.City c in land.Cities)
            {
                if (at.Count >= want) break;
                if (c.tile != l.Tile || land.ZoneOf(c.zone) != zone) continue;
                float best = 0.30f;
                int near = -1;
                for (int i = 0; i < l.Count; i++)
                {
                    float d = (shore.Points[l.Start + i] - new Vector2(c.u, c.v)).magnitude;
                    if (d >= best) continue;
                    best = d;
                    near = i;
                }

                if (near >= 0 && Free(near)) at.Add(new Opening { At = near, Half = half });
            }

            for (int tries = 0; at.Count < want && tries < 8; tries++)
            {
                float best = apart;
                int far = -1;
                for (int i = 0; i < l.Count; i += 4)
                {
                    float d = l.Count;
                    foreach (Opening o in at) d = Mathf.Min(d, Far(o, i));
                    if (d <= best) continue;
                    best = d;
                    far = i;
                }

                if (far < 0) break;
                at.Add(new Opening { At = far, Half = half });
            }

            at.Sort((a, b) => a.At.CompareTo(b.At));
            return at;
        }

        void BuildWall(Shoreline.Loop l)
        {
            int zone = land.Tiles[l.Tile].Zone;
            float open = Mathf.Pow(Mathf.InverseLerp(GatesFrom, 1, states[zone].democracy), 0.8f), width = Mathf.Min(GateWidth, 0.1f * l.Length);
            List<Opening> at = Openings(l, width);
            if (at.Count == 0) Stretch(l, zone, 0, l.Count);
            for (int g = 0; g < at.Count; g++)
            {
                float a = at[g].From, b = at[g].To, next = g + 1 < at.Count ? at[g + 1].From : at[0].From + l.Count;
                if (next > b) Stretch(l, zone, b, next);
                Vector2 from = shore.At(l, a), to = shore.At(l, b), along = (to - from).normalized, outside = new Vector2(along.y, -along.x);
                Tower(l.Tile, zone, from);
                Tower(l.Tile, zone, to);
                float turn = open * WideOpen * Mathf.Deg2Rad, reach = 0.5f * (to - from).magnitude;
                if (!at[g].Sea)
                {
                    Door(l.Tile, zone, from, along * Mathf.Cos(turn) + outside * Mathf.Sin(turn), reach);
                    Door(l.Tile, zone, to, -along * Mathf.Cos(turn) + outside * Mathf.Sin(turn), reach);
                    Stretch(l, zone, a, b, -1);
                    if (open > 0) gates.Add(new Gate { Loop = l, Zone = zone, At = 0.5f * (from + to), Out = outside, Half = reach, Open = Mathf.Min(1, 1 - Mathf.Cos(turn)) });
                }

                if (open <= 0 && !at[g].Sea) continue;
                for (int i = Mathf.CeilToInt(a); i <= b; i++) high[l.Start + (i % l.Count + l.Count) % l.Count] = 0;
            }
        }

        /// <summary>A door of a gate, from its hinge at a tower.</summary>
        void Door(int tile, int zone, Vector2 hinge, Vector2 way, float reach)
        {
            int k = wall.Count;
            for (int i = 0; i < 4; i++)
            {
                Vector2 p = hinge + way * (reach * (i / 2));
                wall.Add(new Vector4(tile, p.x, p.y, i % 2), new Vector4(reach * (i / 2), zone, -0.4f, 0.75f), new Vector4(way.y, -way.x, 0, 0), Vector4.zero);
            }

            wall.Quad(k, k + 1, k + 2, k + 3);
        }

        /// <summary>A round tower beside a gate, a little higher than the wall, with a dark roof inside its bright rim.</summary>
        void Tower(int tile, int zone, Vector2 at)
        {
            const float Radius = 0.5f * TowerWidth;
            int k = wall.Count;
            for (int i = 0; i <= TowerSides; i++)
            {
                float turn = 2 * Mathf.PI * i / TowerSides;
                Vector2 face = new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), p = at + Radius * face;
                Vector4 b = new Vector4(Radius * turn, zone, 1, 1);
                wall.Add(new Vector4(tile, p.x, p.y, 0), b, new Vector4(face.x, face.y, 1, 0), Vector4.zero);
                wall.Add(new Vector4(tile, p.x, p.y, 1), b, new Vector4(face.x, face.y, 1, 0), Vector4.zero);
                wall.Add(new Vector4(tile, p.x, p.y, 1), b, new Vector4(0, 0, 2, 0), Vector4.zero);
            }

            int middle = wall.Count;
            wall.Add(new Vector4(tile, at.x, at.y, 1), new Vector4(0, zone, 1, 1), new Vector4(0, 0, 2, Radius), Vector4.zero);
            for (int i = k; i < middle - 3; i += 3)
            {
                wall.Quad(i, i + 1, i + 3, i + 4);
                wall.Triangle(middle, i + 2, i + 5);
            }
        }

        /// <summary>A stretch of wall between two places along a loop; <paramref name="light"/> -1: across a gate, for the years in which nobody can say how it stands.</summary>
        void Stretch(Shoreline.Loop l, int zone, float from, float to, float light = 0)
        {
            int before = -1;
            for (float i = from;;)
            {
                Vector2 p = shore.At(l, i), way = (shore.At(l, i + 1) - shore.At(l, i - 1)).normalized;
                int k = wall.Count;
                for (int top = 0; top < 2; top++) wall.Add(new Vector4(l.Tile, p.x, p.y, top), new Vector4(i * l.Step, zone, 0, light), new Vector4(way.y, -way.x, 0, 0), Vector4.zero);
                if (before >= 0) wall.Quad(before, before + 1, k, k + 1);
                before = k;
                if (i >= to) break;
                i = Mathf.Min(to, Mathf.Floor(i + spare + 0.0001f));
            }
        }

        // ---------------------------------------------------------------- its force, and who passes

        /// <summary>The land whose walls these were in a year: until the end of the Soviet Union some more were Moscow's.</summary>
        int Holder(int tile, float year) => year < land.Shares.union.until && System.Array.IndexOf(land.Shares.union.tiles, land.Tiles[tile].id) >= 0 ? land.ZoneOf(land.Shares.union.land) : home[tile];

        int[] home;                                           // by tile: whose it is today

        /// <summary>How many of a land's ships there were in a year: of its force the same part is at sea as today.</summary>
        float Sails(int zone, float year) => Mathf.Min(1, land.Shares.Arms(zone, year) / Mathf.Max(1e-3f, land.Shares.Arms(zone, FrontierLand.BaseYear)));

        /// <summary>How many lights stand on a tile's walls in a year: its part, by the length of its coast, of what its land spends on soldiers who are not at sea; or of its warheads.</summary>
        float Guards(int tile, float year, bool cold)
        {
            int zone = Holder(tile, year);
            float all = 0;
            for (int t = 0; t < land.Tiles.Count; t++) if (Holder(t, year) == zone) all += coast[t];
            float whole = cold ? land.Shares.Warheads(zone, year) / 500 : land.Shares.Arms(zone, year) - ships[zone] * Sails(zone, year);
            return Mathf.Max(0, whole) * coast[tile] / Mathf.Max(all, 1e-3f);
        }

        /// <summary>
        /// One light for each billion dollars a year: on the wall by how much the state guards, the others at sea; and a cold point for every
        /// 500 warheads. As many as there were at the most in any year: which of them are seen follows the year.
        /// </summary>
        void BuildForce()
        {
            System.Random chance = new System.Random(62);
            float Next() => (float)chance.NextDouble();
            home = new int[land.Tiles.Count];
            for (int t = 0; t < home.Length; t++) home[t] = land.Tiles[t].Zone;
            foreach (Shoreline.Loop l in shore.Loops) coast[l.Tile] += l.Length;
            foreach (PowerFacts.Fleet f in facts.fleets)
            {
                int zone = land.ZoneOf(f.zone), left = Mathf.CeilToInt(f.ships / (float)spare);
                ships[zone] += f.ships;
                float turn = f.turn * Mathf.Deg2Rad, phase = Next();
                flocks.Add(new Flock { Fleet = f, Phase = phase, Pick = new Pick { Kind = "zone", Name = land.Zones[zone].name, Zone = zone, Tile = f.tile, U = f.u, V = f.v, Steps = 0, Data = land.Zones[zone] } });
                // a flock: ranks of a wide V, one behind the other, the flagship at its point
                int arm = Mathf.Clamp(Mathf.RoundToInt(0.8f * Mathf.Sqrt(left)), 1, 9), ranks = Mathf.CeilToInt(left / (2f * arm + 1));
                float middle = 0.5f * (1.75f * (ranks - 1) + 0.7f * arm);
                for (int i = 0; i < left; i++)
                {
                    int place = i % (2 * arm + 1), rank = i / (2 * arm + 1), back = (place + 1) / 2;
                    float along = Apart * (middle - 1.75f * rank - 0.7f * back + 0.8f * (Next() - 0.5f)), across = Apart * ((place % 2 == 0 ? 1 : -1) * back + 0.65f * (Next() - 0.5f));
                    lights.Light(new Vector4(1, f.tile, zone, i == 0 ? 1.5f : Next()), new Vector4(flocks.Count - 1, 0, turn, phase), new Vector4(f.a, f.b, along, across));
                }
            }

            for (int tile = 0; tile < home.Length; tile++)
            {
                int zone = home[tile];
                foreach (float y in land.Shares.years)
                {
                    foreach (float year in new[] { y, y - 0.01f })
                    {
                        guards[tile] = Mathf.Max(guards[tile], Guards(tile, year, false));
                        heads[tile] = Mathf.Max(heads[tile], Guards(tile, year, true));
                    }
                }

                foreach (Shoreline.Loop l in shore.Loops)
                {
                    if (l.Tile != tile) continue;
                    int here = Mathf.RoundToInt(guards[tile] / spare * l.Length / coast[tile]);
                    for (int i = 0; i < here; i++)
                    {
                        float walk = (0.004f + 0.006f * Next()) / l.Step * (Next() < 0.5f ? -1 : 1);
                        lights.Light(new Vector4(0, l.Tile, zone, Next()), new Vector4(l.Start, l.Count, (i + Next()) * l.Count / here, walk), Vector4.zero);
                    }

                    int cold = Mathf.RoundToInt(heads[tile] * l.Length / coast[tile]);
                    for (int i = 0; i < cold; i++) lights.Light(new Vector4(2, l.Tile, zone, Next()), new Vector4(l.Start, l.Count, (i + 0.5f) * l.Count / cold, 0.002f / l.Step), Vector4.zero);
                }
            }
        }

        /// <summary>People through the open gates, out and in, more where the gate is wider, each in the colour of the work they live from.</summary>
        void BuildPassers()
        {
            System.Random chance = new System.Random(65);
            float Next() => (float)chance.NextDouble();
            foreach (Gate g in gates)
            {
                int people = Mathf.RoundToInt((4 + 34 * g.Open) / spare);
                Vector3 live = FrontierTiers.Now.TiersOf(g.Zone, FrontierLand.BaseYear);
                float way = Mathf.Atan2(g.Out.y, g.Out.x);
                for (int i = 0; i < people; i++)
                {
                    lights.Light(new Vector4(3, g.Loop.Tile, g.Zone, Next()), new Vector4(g.At.x, g.At.y, way, g.Half * 0.85f * g.Open), new Vector4(Next(), (0.09f + 0.06f * Next()) * (i % 2 == 0 ? 1 : -1), 2 * Next() - 1, (int)MoneyRiver.What(live, Next())));
                }
            }
        }

        // ---------------------------------------------------------------- on the main thread

        public override void Upload(GraphContext ctx)
        {
            if (shore == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            Shader shader = Shader.Find("Why/FrWall");
            wallMaterial = new Material(shader) { name = "FrontierWall" };
            ghostMaterial = new Material(shader) { name = "FrontierWallBehind" };
            ghostMaterial.SetFloat(GhostId, 1);
            ghostMaterial.SetFloat(ZTestId, (float)CompareFunction.Greater);
            ghostMaterial.renderQueue = wallMaterial.renderQueue - 1;                // only what the land hides, not what walls do
            lightMaterial = new Material(shader) { name = "FrontierForce", renderQueue = wallMaterial.renderQueue + 2 };
            lightMaterial.EnableKeyword("FR_LIGHT");
            lightMaterial.SetTexture(ShoreId, ShoreTexture());
            int walls = wall.Count, points = lights.Count / 3;
            Mesh m = wall.Upload("FrontierWalls");
            ghostRenderer = AddMesh("WallsBehind", m, ghostMaterial);
            wallRenderer = AddMesh("Walls", m, wallMaterial);
            lightRenderer = AddMesh("Force", lights.Upload("FrontierForce"), lightMaterial);
            for (int z = 0; z < bright.Length; z++)
            {
                bright[z] = 1;
                lit[z] = LandLight;
                force[z] = Vector4.one;
            }

            pactLabel = new LabelSpec
            {
                Text = "NATO", Role = LabelRole.Name, Color = GraphStyle.Text, Fixed = true, OnTop = true, Hidden = true, Align = TMPro.TextAlignmentOptions.Center, PixelOffset = new Vector2(0, -22), Priority = 12,
                Plate = Behind
            };
            ctx.Labels.Replace(this, new[] { pactLabel });
            FrontierPicks.Clear(this);
            foreach (Flock f in flocks)
            {
                // whose ships these are
                float wide = Mathf.Clamp(0.09f * Mathf.Sqrt(f.Fleet.ships), 0.4f, 1);
                FrontierPicks.Add(this, f.Pick, 30 * wide, 6, 16, () => whole > 0.5f);
                FrontierPicks.Add(this, f.Pick, 55 * wide, 3, 6, () => whole > 0.5f);
                FrontierPicks.Add(this, f.Pick, 100 * wide, 1.2f, 3, () => whole > 0.5f);
            }

            FrontierCards.Register("zone", Lens.Power, PowerWords.Writer(StateCard));
            FrontierState.PickedChanged -= Picked;
            FrontierState.PickedChanged += Picked;
            Debug.Log($"[Why] FrontierPowerLayer: {shore.Loops.Count} outlines of {shore.Points.Count} points, {walls} wall points, {gates.Count} open gates, {points} lights");
        }

        void OnDestroy() => FrontierState.PickedChanged -= Picked;

        Texture2D ShoreTexture()
        {
            int rows = (shore.Points.Count + ShoreWidth - 1) / ShoreWidth;
            Vector4[] v = new Vector4[rows * ShoreWidth];
            for (int i = 0; i < shore.Points.Count; i++) v[i] = new Vector4(shore.Points[i].x, shore.Points[i].y, high[i], 0);
            Texture2D t = new Texture2D(ShoreWidth, rows, TextureFormat.RGBAFloat, false, true) { name = "FrontierShores", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            t.SetPixelData(v, 0);
            t.Apply(false, true);
            return t;
        }

        void Picked(Pick pick)
        {
            picked = pick != null && pick.Kind == "zone" ? pick.Zone : -1;
            sincePick = 0;
            pactShown = -1;
            joinedAt = float.NaN;
        }

        /// <summary>Who is in which alliance in the year shown, and in which ones the picked land has company.</summary>
        void Join()
        {
            float now = PowerFacts.Now;
            if (now == joinedAt) return;
            joinedAt = now;
            company.Clear();
            for (int b = 0; b < joined.Length; b++)
            {
                members[b] = lands[b] = 0;
                for (int z = 0; z < states.Length; z++)
                {
                    float[] since = joined[b][z];
                    int n = 0;
                    while (since != null && n < since.Length && since[n] <= now) n++;
                    part[b, z] = n / (float)states[z].countries;
                    members[b] += n;
                    if (n > 0) lands[b]++;
                }

                if (picked >= 0 && part[b, picked] > 0 && lands[b] > 1) company.Add(b);
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!FrontierRoot.Ready || wallRenderer == null || FrontierRoot.Away) return;
            // the walls are arms: by another lever alone the lands stand without them
            FrontierState.Ease(ref own, FrontierState.Lens == Lens.Power && FrontierRoot.Measure <= Measure.Fight && FrontierRoot.Measure != Measure.Make);
            FrontierState.Ease(ref ruled, PowerWords.Ruled);
            // from afar the lands' sizes are the answer: the walls rise as one comes closer, or asks how a land is ruled. What has not happened yet has none
            float here = (1 - FrontierRoot.True) * FrontierRoot.Firm, full = whole = Mathf.SmoothStep(0, 1, own) * here * Mathf.Max(FrontierRoot.Between, Mathf.SmoothStep(0, 1, ruled));
            // under the other lenses a rim out in the water would be one line more: there the coast itself is the outline
            wallRenderer.enabled = ghostRenderer.enabled = lightRenderer.enabled = full > 0.002f;
            Alliance(ctx.Labels, full);
            Lands();
            if (!wallRenderer.enabled) return;
            for (int z = 0; z < states.Length; z++)
            {
                shown[z] = new Vector4(FrontierLaw.Money(Spending(z)), Mathf.Max(bright[z], pulse[z]), pulse[z], 0);
            }

            if (forceYear != FrontierRoot.Year)
            {
                forceYear = FrontierRoot.Year;
                for (int z = 0; z < states.Length; z++) force[z].z = Sails(z, forceYear);
                for (int t = 0; t < land.Tiles.Count; t++)
                {
                    force[t].x = Guards(t, forceYear, false) / Mathf.Max(guards[t], 1e-3f);
                    force[t].w = Guards(t, forceYear, true) / Mathf.Max(heads[t], 1e-3f);
                }
            }

            Shader.SetGlobalVectorArray(StateId, shown);
            Shader.SetGlobalVectorArray(ForceId, force);
            // among people no wall shines through the ground
            float through = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.3f, 1.2f, FrontierRoot.Distance));
            ghostRenderer.enabled &= through > 0;
            // how its gates stand is known of today's states
            float known = FrontierRoot.Known;
            Vector4 show = new Vector4(full, 0, through, known);
            wallMaterial.SetVector(ShowId, show);
            wallMaterial.SetFloat(ZWriteId, full > 0.5f ? 1 : 0);
            ghostMaterial.SetVector(ShowId, show);
            walked += GraphTime.Delta * Pace(0.4f);
            sailed += GraphTime.Delta * Pace(1.6f);
            lightMaterial.SetVector(ShowId, new Vector4(full, known, walked, sailed));
            if (!lightRenderer.enabled) return;
            (fleets ??= new FrontierFleets(land, facts.fleets)).Tick(GraphTime.Delta);
            lightMaterial.SetVectorArray(FleetId, fleets.Shown);
            Follow();
        }

        /// <summary>What moves slows down as the view closes in: from nearer than this distance it crosses the screen no faster.</summary>
        internal static float Pace(float distance) => Mathf.Clamp(FrontierRoot.Distance / distance, 0.01f, 1);

        /// <summary>What one points at goes where its ships are, as FrWall.shader moves them.</summary>
        void Follow()
        {
            for (int i = 0; i < flocks.Count; i++)
            {
                Flock f = flocks[i];
                float round = sailed * (0.10f + 0.05f * f.Phase) + 2 * Mathf.PI * f.Phase, turn = f.Fleet.turn * Mathf.Deg2Rad;
                float x = f.Fleet.a * Mathf.Cos(round), y = f.Fleet.b * Mathf.Sin(round), c = Mathf.Cos(turn), s = Mathf.Sin(turn);
                f.Pick.U = fleets.Shown[i].x + x * c - y * s;
                f.Pick.V = fleets.Shown[i].y + x * s + y * c;
                f.Pick.Steps = FrontierRoot.Sea;
            }
        }

        /// <summary>The lands step back while their states are the question, and give their light back afterwards.</summary>
        void Lands()
        {
            bool mine = FrontierState.Lens == Lens.Power;
            if (!mine && !dimmed) return;

            float k = whole;
            for (int z = 0; z < states.Length; z++)
            {
                // its allies light up with their walls
                float want = picked < 0 ? LandLight : z == picked ? PickedLight : Mathf.Lerp(OtherLight, PickedLight, pulse[z]);
                FrontierState.Ease(ref bright[z], picked < 0 || z == picked, OtherWalls);
                force[z].y = Mathf.MoveTowards(force[z].y, picked < 0 ? 1 : z == picked ? OwnForce : Mathf.Lerp(OtherForce, 1, pulse[z]), 2 * GraphTime.Delta);
                lit[z] = Mathf.MoveTowards(lit[z], want, 1.5f * GraphTime.Delta);
                FrontierGroundLayer.Dim(this, z, Mathf.Lerp(1, lit[z], k));
            }

            dimmed = own > 0.001f;
        }

        /// <summary>The picked land's alliances, one after the other: all their members' walls glow together, and the alliance is named.</summary>
        void Alliance(LabelSystem labels, float full)
        {
            float beat = 0;
            int now = -1;
            bool asked = picked >= 0 && full > 0.1f && PowerWords.Ruled;
            if (asked) Join();
            if (asked && company.Count > 0)
            {
                sincePick += GraphTime.Delta;
                float t = sincePick / PulseSeconds;
                now = company[(int)t % company.Count];
                beat = Mathf.Sin(Mathf.PI * (t - Mathf.Floor(t)));
                beat *= beat;
            }

            // where only some of a land's countries are in it, its wall glows less
            for (int z = 0; z < states.Length; z++) pulse[z] = now >= 0 && part[now, z] > 0 ? beat * Mathf.Max(0.45f, Mathf.Pow(part[now, z], 0.6f)) : 0;
            bool show = now >= 0 && beat > 0.12f;
            if (pactLabel.Hidden == show)
            {
                pactLabel.Hidden = !show;
                labels.MarkDirty();
            }

            if (now < 0 || now == pactShown && pactVersion == FrontierRoot.Version) return;
            // how many there will be, nobody knows
            int count = FrontierRoot.Year < FrontierState.Today + 1 ? members[now] : 0;
            if (now != pactShown || count != pactSaid) labels.SetText(pactLabel, count > 0 ? $"{facts.pacts[now].name}, {count} countries" : facts.pacts[now].name);
            pactShown = now;
            pactSaid = count;
            pactVersion = FrontierRoot.Version;
            pactLabel.Data = Foot(picked);
            labels.MarkDirty();
        }

        /// <summary>The point of a land's largest wall nearest the foot of the picture, where its name has room, in the world.</summary>
        Vector3 Foot(int zone)
        {
            Shoreline.Loop best = default;
            foreach (Shoreline.Loop l in shore.Loops) if (land.Tiles[l.Tile].Zone == zone && l.Count > best.Count) best = l;
            float yaw = FrontierView.Yaw * Mathf.Deg2Rad, least = float.PositiveInfinity;
            Vector2 up = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)), low = Vector2.zero;
            for (int i = 0; i < best.Count; i++)
            {
                Vector2 p = shore.Points[best.Start + i];
                if (Vector2.Dot(p, up) >= least) continue;
                least = Vector2.Dot(p, up);
                low = p;
            }

            return FrontierRoot.WorldAt(best.Tile, low.x, low.y, 0);
        }

        // ---------------------------------------------------------------- the card

        /// <summary>No card says more words than this.</summary>
        const int MostWords = 60;

        /// <summary>The words of a text as the card's panel counts them: a number is none.</summary>
        static int Words(string text)
        {
            int n = 0;
            bool known = false;
            foreach (char c in text ?? "")
            {
                if (char.IsWhiteSpace(c)) known = false;
                else if (!known && char.IsLetterOrDigit(c))
                {
                    known = true;
                    if (char.IsLetter(c)) n++;
                }
            }

            return n;
        }

        static string Place(int n) => n + (n % 10 == 1 && n != 11 ? "st" : n % 10 == 2 && n != 12 ? "nd" : n % 10 == 3 && n != 13 ? "rd" : "th");

        /// <summary>
        /// Adds a move to a card, "2026: truce extended", "given, returned"; false when it would say too much. The answer is 1 when
        /// it came in kind, 2 when both sides made the move together, 0 when none came, -1 when that is not known.
        /// </summary>
        internal static bool Tell(Card card, string date, string text, float given, int answer)
        {
            string what = $"{date.Substring(0, 4)}: {text}";
            string how = given > 0.75f ? answer == 2 ? "given together" : answer == 1 ? "given, returned" : answer == 0 ? "given, no reply" : "given"
                : given > 0.25f ? "partly given" : answer == 1 ? "withheld, hit back" : answer == 0 ? "withheld, no reply" : "withheld";
            // of the sources the panel shows the first sentence
            int words = Words(card.Title) + Words(card.Subtitle) + Words(card.Text) + Words(card.Source.Split('.')[0]) + Words(what) + Words(how);
            foreach (CardRow r in card.Rows) words += Words(r.Label) + Words(r.Value);
            if (words > MostWords) return false;
            card.Row(what, how);
            return true;
        }

        Card StateCard(Pick pick)
        {
            if (pick.Zone < 0) return null;
            FrontierLand.ZoneFacts z = land.Zones[pick.Zone];
            PowerFacts.State s = states[pick.Zone];
            string temper = Temper.From(z.state.temper).Words;
            Card card = new Card
            {
                Title = z.name, Subtitle = Sentence(z.state.kind), Text = Sentence(temper.Length > 0 ? temper : "an even temper", "."), Accent = FrontierLaw.State,
                Source = "Temper, moves, and what is fear or desire: judged by AI (Jev). The rest: IMF, OECD, SIPRI, V-Dem, 2025."
            };
            bool rough = s.rough || Mathf.Abs(FrontierRoot.Year - FrontierLand.BaseYear) > 0.5f;
            float world = 0;
            foreach (PowerFacts.State o in states) world += o.military;
            card.Row("Spends per person", $"{(rough ? "≈" : "")}{FrontierLaw.Money(Spending(pick.Zone), 2)} a year, {s.share:0}% of income", s.share / 100, FrontierLaw.State);
            StateRivers.Read?.Tell(pick.Zone, card);
            card.Row($"Soldiers, {Place(s.rank)} of {states.Length}", $"{FrontierLaw.Money(s.military * 1e9, 3)} in 2025", s.military / world, FrontierLaw.State);
            card.Row("Democracy, 0 to 1", s.democracy.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), s.democracy, FrontierLaw.State);
            if (s.warheads > 0) card.Row("Nuclear warheads", "≈" + s.warheads.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture));
            Join();
            string with = "";
            float least = 1;
            // one member in ten does not speak for a land, unless there is no better
            for (float from = 0.15f; from >= 0 && with.Length == 0; from -= 0.15f)
            {
                for (int b = 0, n = 0; b < joined.Length && n < 3; b++)
                {
                    float share = part[b, pick.Zone];
                    if (share <= from || lands[b] < 2) continue;
                    with += (n++ > 0 ? ", " : "") + facts.pacts[b].brief;
                    least = Mathf.Min(least, share);
                }
            }

            if (with.Length > 0) card.Row(least > 0.9f || s.countries < 3 ? "Is in" : least > 0.5f ? "Most in" : "Some in", with);
            foreach (object[] m in s.moves)
            {
                if (int.Parse(((string)m[0]).Substring(0, 4)) > PowerFacts.Now) continue;
                if (!Tell(card, (string)m[0], (string)m[1], System.Convert.ToSingle(m[2]), System.Convert.ToInt32(m[4]))) break;
            }

            return card;
        }

        internal static string Sentence(string text, string end = "") => string.IsNullOrEmpty(text) ? null : char.ToUpperInvariant(text[0]) + text.Substring(1) + end;
    }

    /// <summary>Fills one mesh of Why/FrWall: four float4 a point (what they mean is the shader's part), as triangles or lights of one triangle each.</summary>
    internal sealed class PowerMesh
    {
        struct Point
        {
            public Vector4 A, B, C, D;
        }

        readonly List<Point> points = new List<Point>(4096);
        readonly List<int> indices = new List<int>(8192);

        public int Count => points.Count;

        public void Add(Vector4 a, Vector4 b, Vector4 c, Vector4 d) => points.Add(new Point { A = a, B = b, C = c, D = d });

        public void Quad(int a, int b, int c, int d)
        {
            indices.Add(a); indices.Add(b); indices.Add(d);
            indices.Add(a); indices.Add(d); indices.Add(c);
        }

        public void Triangle(int a, int b, int c)
        {
            indices.Add(a); indices.Add(b); indices.Add(c);
        }

        /// <summary>A light: a triangle that holds the square of a mark (corners in D).</summary>
        public void Light(Vector4 a, Vector4 b, Vector4 c)
        {
            for (int i = 0; i < 3; i++)
            {
                indices.Add(points.Count);
                Add(a, b, c, i == 0 ? new Vector4(-1, -1) : i == 1 ? new Vector4(-1, 3) : new Vector4(3, -1));
            }
        }

        public Mesh Upload(string name)
        {
            Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
            Point[] v = points.ToArray();
            m.SetVertexBufferParams(v.Length, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4), new VertexAttributeDescriptor(VertexAttribute.TexCoord1, VertexAttributeFormat.Float32, 4),
                new VertexAttributeDescriptor(VertexAttribute.TexCoord2, VertexAttributeFormat.Float32, 4));
            m.SetVertexBufferData(v, 0, 0, v.Length);
            m.SetIndices(indices, MeshTopology.Triangles, 0, false);
            m.bounds = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9));
            points.Clear();
            indices.Clear();
            return m;
        }
    }
}
