using System;
using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>What a blade is made of, as Why/ChLawBlade reads it.</summary>
    enum LawInk { Matter, Life, Mind, Gold, Steel, Withered, White }

    /// <summary>A plant on the stage of a law at one moment.</summary>
    struct LawPlant
    {
        public Vector3 Foot, Bend, Top;

        /// <summary>Half the breadth of its stem below and above; how much of it there is, how bright it is, how much falls in it, how far it has withered, how far it is thrown to the side.</summary>
        public float R0, R1, There, Light, Sap, Dry, Shake;

        /// <summary>Matter, life, knowledge: of what its wood is.</summary>
        public Vector3 Works;

        /// <summary>How far its bark has run down.</summary>
        public float Slide;

        /// <summary>
        /// How much broader the stem is at its top, where it carries something broad; units from one knot in its bark to the next (0: none); how far
        /// the light comes into its crown (1: no leaf stands in the shade of another, as long as it is young).
        /// </summary>
        public float Flare, Knots, Open;

        /// <summary>Half the breadth and half the height of its crown, how high the middle of it lies over the top of the stem, how large its leaves are.</summary>
        public float Wide, High, Lift, Leaf;

        /// <summary>A stem from the foot to the top that leans as far as the top lies aside, and leaves the ground upright.</summary>
        public void Stand(Vector3 foot, Vector3 top, float r0, float r1)
        {
            Foot = foot;
            Top = top;
            Bend = new Vector3(Mathf.Lerp(foot.x, top.x, 0.12f), Mathf.Lerp(foot.y, top.y, 0.55f), Mathf.Lerp(foot.z, top.z, 0.2f));
            R0 = r0;
            R1 = r1;
        }
    }

    /// <summary>A leaf, a scale or a thorn, and what becomes of it: all moments are parts of one play, 0 to 1.</summary>
    struct LawBlade
    {
        /// <summary>Where it is: in the crown of its plant (within 1 of its middle), or for a scale and a thorn in units from the top of the stem.</summary>
        public Vector3 At, Way;

        public int Plant;

        /// <summary>How much of the light reaches it; how high it hangs in its crown, -1 to 1; its own chance.</summary>
        public float Sun, High, Chance;

        public LawInk Is, Turns;

        /// <summary>When it turns into the other; when it opens (below 0: it is there from the beginning), comes loose (2: never), arrives, and is gone (0: never).</summary>
        public float When, Opens, Loose, Lands, Ends;

        /// <summary>Where it goes: a place on the stage, or one in the crown of the plant <see cref="Into"/> (-1: the ground).</summary>
        public Vector3 To;

        public int Into;

        /// <summary>Its length; 0 a leaf, 1 a scale, 2 a thorn, 3 a coin, 4 a leaf that lies in a heap; how high it is thrown, or how broad a scale is, of its length.</summary>
        public float Long;

        public int Shape;
        public float Arc;
    }

    /// <summary>A bough from the top of the stem into the crown, a branch that leaves a bough on its way, or a twig that leaves a branch.</summary>
    struct LawTwig
    {
        /// <summary>Where it ends in the crown of its plant.</summary>
        public Vector3 End;

        public int Plant;

        /// <summary>How thick it is where it begins and where it ends, of the top of the stem.</summary>
        public float Thick, Thin;

        /// <summary>What it grows on (-1: the stem, <see cref="Own"/>: a place of its own in the crown), and the part of the way at which it leaves that.</summary>
        public int On;

        public float From;

        /// <summary>That place, and the moment at which it grows out of it.</summary>
        public Vector3 Start;

        public float Grows;

        public const int Own = -2;
    }

    /// <summary>Something that falls through the air without end: money, rain, sap at a foot.</summary>
    struct LawFall
    {
        public Vector3 From, To, Bow;
        public float Wide0, Wide1;
        public LawInk Is;

        /// <summary>
        /// How much of it there is, 0 to 1; how often a second it falls; how long a streak is, of the way; how broad, in pixels; over how
        /// much of the way it comes out of the dark.
        /// </summary>
        public float Amount, Speed, Long, Broad, Dawn;
    }

    struct LawGlow
    {
        public Vector3 At;
        public float Radius, Light;
        public LawInk Is;
    }

    /// <summary>A word at something on the stage.</summary>
    struct LawWord
    {
        public string Text;
        public Vector3 At;

        /// <summary>How much of it is there, 0 to 1; larger than the others; quiet.</summary>
        public float Shown;

        public bool Large, Quiet;

        /// <summary>-1: it ends there, 0: it stands over it in the middle, 1: it begins there.</summary>
        public int Side;

        /// <summary>Not 0: it stands on one line with others, as high as this at the edge of the ground.</summary>
        public float Level;

        /// <summary>Where others stand too close it may move up or down by a line or two.</summary>
        public bool Moves;
    }

    /// <summary>
    /// A law of competition as something one sees happen, in six to ten seconds. A play builds its plants and all that becomes of
    /// their leaves once (on a worker thread), for a wide stage or a tall one; after that everything follows from the moment. The
    /// stage: x from -<see cref="W"/> to <see cref="W"/>, y from the ground up to <see cref="H"/>, z away from the viewer.
    /// </summary>
    abstract class LawPlay
    {
        public const int MostPlants = 128, MostFalls = 12, MostGlows = 6, MostWords = 16;

        /// <summary>Half the breadth and the height of the stage, and which of the two shapes it has.</summary>
        public float W { get; private set; }

        public float H { get; private set; }
        public bool Tall { get; private set; }

        /// <summary>How long it takes; the moment that says most when it stands still (<c>lawtime=best</c>).</summary>
        public virtual float Seconds => 9;

        public virtual float Best => 0.6f;

        public readonly List<LawBlade> Blades = new List<LawBlade>();
        public readonly List<LawTwig> Twigs = new List<LawTwig>();
        public readonly LawPlant[] Plants = new LawPlant[MostPlants];
        public readonly LawFall[] Falls = new LawFall[MostFalls];
        public readonly LawGlow[] Glows = new LawGlow[MostGlows];
        public readonly LawWord[] Words = new LawWord[MostWords];

        /// <summary>The gold that shines on its neighbours (w: how strongly); a wave in the ground (from where, how far it has run, how high, how long); the wind, and the shade of a great crown (middle, half its breadth, how dark).</summary>
        public Vector4 Lamp, Heave, More;

        /// <summary>Where the ground breaks open and how wide; the height under which it is dusk, and how dark.</summary>
        public Vector4 Rift;

        /// <summary>How far to the back the ground reaches, how much of it there is, and how far it has sunk; over how much of the height it grows dusk.</summary>
        public float Depth = 0.50f, Earth = 1, Sunk, Dusk = 0.75f;

        public int PlantCount { get; protected set; }
        public int FallCount { get; protected set; }

        protected System.Random Chance { get; private set; }

        public LawPlay Made(ChainField.Law law, LawFacts facts, float w, float h, bool tall)
        {
            Law = law;
            Facts = facts;
            W = w;
            H = h;
            Tall = tall;
            Chance = new System.Random(5 + law.id.GetHashCodeStable());
            More = new Vector4(0.012f, 0, 1, 0);
            Heave = new Vector4(0, 0, 0, 1);
            Build();
            return this;
        }

        protected ChainField.Law Law { get; private set; }
        protected LawFacts Facts { get; private set; }

        /// <summary>Which of its cases it shows: some laws have several, one after the other.</summary>
        public int Round;

        /// <summary>What one leaf or one plant stands for here: the line at the foot of the screen.</summary>
        public virtual string Light => null;

        /// <summary>Everything that does not change while it plays.</summary>
        protected abstract void Build();

        /// <summary>The moment <paramref name="t"/>, 0 to 1: plants, streams, light and words.</summary>
        public abstract void At(float t);

        // ---- what plays are made with

        protected float Rand() => (float)Chance.NextDouble();
        protected float Rand(float from, float to) => Mathf.Lerp(from, to, Rand());

        protected static float Step(float from, float to, float t)
        {
            float x = Mathf.Clamp01((t - from) / Mathf.Max(1e-5f, to - from));
            return x * x * (3 - 2 * x);
        }

        /// <summary>A line through counted points (x, part), read at x.</summary>
        internal static float Read(float[][] curve, float x)
        {
            if (x <= curve[0][0]) return curve[0][1];
            for (int i = 1; i < curve.Length; i++)
            {
                if (x <= curve[i][0]) return Mathf.Lerp(curve[i - 1][1], curve[i][1], (x - curve[i - 1][0]) / (curve[i][0] - curve[i - 1][0]));
            }

            return curve[curve.Length - 1][1];
        }

        /// <summary>Where a falling line reaches a part: the x at which only so much is left.</summary>
        internal static float Reaches(float[][] curve, float part)
        {
            for (int i = 1; i < curve.Length; i++)
            {
                if (curve[i][1] <= part) return Mathf.Lerp(curve[i - 1][0], curve[i][0], (curve[i - 1][1] - part) / Mathf.Max(1e-5f, curve[i - 1][1] - curve[i][1]));
            }

            return float.PositiveInfinity;
        }

        protected static Vector3 Works(ChainNet.Node node) => node == null || node.works == null ? new Vector3(1, 0, 0) : new Vector3((float)node.works[0], (float)node.works[1], (float)node.works[2]);

        /// <summary>What a leaf of rank s (0 to 1, from below) is made of.</summary>
        protected static LawInk TierOf(Vector3 works, float s) => s < works.x ? LawInk.Matter : s < works.x + works.y ? LawInk.Life : LawInk.Mind;

        /// <summary>Half the breadth and half the height a crown of so many leaves of that length has.</summary>
        protected static Vector2 Size(float leaves, float leaf, float flat = 1.35f)
        {
            float k = leaf / 2.95f;
            return new Vector2(k * Mathf.Sqrt(leaves * flat), k * Mathf.Sqrt(leaves / flat));
        }

        /// <summary>The bowl the plates of a crown lie in, as Why/ChLawBlade has it: its back so far up, its rim so much higher than its middle, and so far to the back.</summary>
        const float DishTip = 0.46f, DishHollow = 0.26f, DishDeep = 0.90f;

        /// <summary>A crown that is much broader than high lies in a shallower bowl: from this breadth for each height on.</summary>
        const float Flattest = 2.4f;

        /// <summary>A place of the flat mosaic (1: the rim) on the bowl, in the room of a crown that is so much broader than high.</summary>
        protected static Vector3 Dish(Vector2 p, float flat) => new Vector3(p.x, Mathf.Min(flat, Flattest) * (DishTip * p.y + DishHollow * p.sqrMagnitude), DishDeep / 0.85f * p.y);

        static Vector3 Faces(Vector2 p) => new Vector3(-2 * DishHollow * p.x, 1, -(DishTip + 2 * DishHollow * p.y) / DishDeep).normalized;

        /// <summary>A flat plate that lies in the bowl of its crown; up: whether its point is to the back. Its side is so much of half the breadth of the crown.</summary>
        protected static LawBlade Plate(int plant, Vector2 disc, bool up, float side, float flat, LawInk ink, float chance) => new LawBlade
        {
            Plant = plant, At = Dish(disc, flat), Way = Faces(disc), Sun = 1, High = up ? 1 : -1, Chance = chance, Is = ink, Turns = ink, When = 9, Opens = -1, Loose = 2, Lands = 3,
            Into = -1, Long = 0.90f * side / 0.866f, Shape = 6
        };

        /// <summary>Whether the plate whose middle lies there, in sides of a plate, has its point to the back; as in Why/ChLeaf.</summary>
        static bool Points(Vector2 cell) => Mathf.Repeat(cell.y / 0.8660254f + 0.1f, 1) < 0.25f;

        /// <summary>
        /// A crown as on the tree: flat plates laid edge to edge into one thin bowl, gold innermost, round it what one knows, life round
        /// that and matter at the rim, and under it the limb parted into cut limbs. What becomes of a plate says <paramref name="fate"/>,
        /// which is asked with its number, counted in the order in which plates go: the rim first.
        /// </summary>
        protected List<int> Crown(int plant, int leaves, int gold, float leaf, Vector3 works, Func<int, LawBlade, LawBlade> fate = null, float flat = 1.35f)
        {
            ChainPad pad = new ChainPad(plant + 41, leaves, false);
            float reach = ChainPad.Reach * Mathf.Sqrt(leaves), side = 1 / reach;
            int golden = Mathf.Min(gold, leaves);
            int[] goes = Order(leaves, j => -pad.Cell[j].magnitude - 0.6f * Rand());
            List<int> made = new List<int>(leaves);
            for (int k = 0; k < leaves; k++)
            {
                int j = goes[k];
                float part = (j - golden + 0.5f) / Mathf.Max(1, leaves - golden);
                LawInk ink = j < golden ? LawInk.Gold : part < works.z ? LawInk.Mind : part < works.z + works.y ? LawInk.Life : LawInk.Matter;
                LawBlade b = Plate(plant, pad.Cell[j] / reach, Points(pad.Cell[j]), side, flat, ink, Rand());
                made.Add(Blades.Count);
                Blades.Add(fate != null ? fate(k, b) : b);
            }

            Limbs(plant, leaves, flat);
            return made;
        }

        /// <summary>The limbs under a bowl: from the top of the stem, and each parts once more where the crown is large. Their ends reach it.</summary>
        void Limbs(int plant, int plates, float flat)
        {
            int main = Mathf.Clamp(Mathf.RoundToInt(2 + 0.4f * Mathf.Sqrt(plates)), 3, 7), each = plates < 50 ? 1 : 2;
            float from = Rand(0, 1);
            Vector3 Under(float turn, float out01) => Dish(out01 * new Vector2(Mathf.Cos(turn), Mathf.Sin(turn)), flat) - new Vector3(0, 0.10f * Mathf.Min(flat, Flattest), 0);
            for (int m = 0; m < main; m++)
            {
                float turn = 2 * Mathf.PI * (m + from + Rand(-0.12f, 0.12f)) / main;
                int bough = Twigs.Count;
                Twigs.Add(new LawTwig { Plant = plant, End = Under(turn, each == 1 ? 0.62f : 0.40f), Thick = 0.55f, Thin = 0.26f, On = -1 });
                for (int c = 0; each > 1 && c < each; c++)
                {
                    float aside = turn + (c - 0.5f) * (2 * Mathf.PI / main) * 0.75f;
                    Twigs.Add(new LawTwig { Plant = plant, End = Under(aside, Rand(0.68f, 0.82f)), Thick = 0.26f, Thin = 0.11f, On = bough, From = 1 });
                }
            }
        }

        /// <summary>A small bare head: three cut limbs that fork once. Gives the places where they end, in the crown of the plant.</summary>
        protected Vector3[] Bare(int plant, int boughs)
        {
            List<Vector3> ends = new List<Vector3>();
            float from = Rand(0, 6.28f);
            for (int k = 0; k < boughs; k++)
            {
                float turn = from + 6.2832f * (k + Rand(-0.2f, 0.2f)) / boughs, wide = Rand(0.55f, 0.95f);
                Vector3 end = new Vector3(wide * Mathf.Cos(turn), Rand(0.25f, 0.95f), wide * Mathf.Sin(turn));
                int bough = Twigs.Count;
                Twigs.Add(new LawTwig { Plant = plant, End = end, Thick = 0.70f, Thin = 0.34f, On = -1 });
                ends.Add(end);
                for (int j = 0; j < 2; j++)
                {
                    float side = turn + (j == 0 ? 1 : -1) * Rand(0.5f, 0.9f);
                    Vector3 fork = new Vector3(wide * 0.95f * Mathf.Cos(side), end.y * Rand(0.55f, 1.0f) + 0.10f, wide * 0.95f * Mathf.Sin(side));
                    Twigs.Add(new LawTwig { Plant = plant, End = fork, Thick = 0.34f, Thin = 0.20f, On = bough, From = Rand(0.55f, 0.90f) });
                    ends.Add(fork);
                }
            }

            return ends.ToArray();
        }

        protected static int[] Order(int n, Func<int, float> by)
        {
            float[] key = new float[n];
            int[] at = new int[n];
            for (int i = 0; i < n; i++) (key[i], at[i]) = (by(i), i);
            Array.Sort(key, at);
            return at;
        }

        protected Vector3 Ball()
        {
            while (true)
            {
                Vector3 p = new Vector3(Rand(-1, 1), Rand(-1, 1), Rand(-1, 1));
                if (p.sqrMagnitude < 1 && p.sqrMagnitude > 1e-4f) return p;
            }
        }

        static LawInk InkOf(string kind)
        {
            switch (kind)
            {
                case "know-how":
                case "learning": return LawInk.Mind;
                case "leaving":
                case "crowd": return LawInk.Life;
                case "licence": return LawInk.Steel;
                case "name": return LawInk.White;
                case "money": return LawInk.Gold;
                default: return LawInk.Matter;
            }
        }

        /// <summary>
        /// The rings of a moat (Chain/Moat draws the real one; this is the stage's own, of blades, so that they can fall): flat panels
        /// lying round a crown, one ring for each year a rival would need, the strongest kind nearest. <paramref name="high"/>: how far
        /// above the top of the stem the middle of the rings lies; <paramref name="inner"/>: where the first begins; step: from ring to ring.
        /// </summary>
        protected void MoatRound(int plant, string[] kinds, int rows, float high, float inner, float step, Func<int, float, LawBlade, LawBlade> fate = null)
        {
            float[] cum = kinds.Length == 1 ? new[] { 1f } : kinds.Length == 2 ? new[] { 0.6f, 1 } : new[] { 0.5f, 0.8f, 1 };
            for (int k = 0; k < rows; k++)
            {
                float far = (k + 0.5f) / rows, radius = inner + (k + 0.5f) * step;
                int of = 0;
                while (of < cum.Length - 1 && far > cum[of]) of++;
                LawInk ink = InkOf(kinds[of]);
                for (int j = 0; j < MoatPanels; j++)
                {
                    float turn = 2 * Mathf.PI * (j + 0.5f * (k % 2)) / MoatPanels, x = Mathf.Cos(turn), z = Mathf.Sin(turn), length = 0.68f * step;
                    LawBlade b = new LawBlade
                    {
                        Plant = plant, At = new Vector3(radius * x, high + radius * z * MoatTip, radius * z), Way = new Vector3(x, z * MoatTip, z).normalized, Sun = 1, High = MoatTip, Chance = Rand(),
                        Is = ink, Turns = ink, When = 9, Opens = -1, Loose = 2, Lands = 3, Into = -1, Long = length, Shape = 5, Arc = 2 * Mathf.PI * radius / MoatPanels * 0.88f / length
                    };
                    Blades.Add(fate != null ? fate(k, turn, b) : b);
                }
            }
        }

        /// <summary>So many panels a ring is cut into here; and how much the rings are tipped toward who looks: level they would be lines.</summary>
        const int MoatPanels = 16;

        const float MoatTip = 0.40f;

        /// <summary>How far under the rim of its crown the stem of one with a moat ends.</summary>
        protected const float MoatNeck = 0.14f;

        /// <summary>Places on the ground that keep clear of each other: x and z.</summary>
        protected Vector3[] Meadow(int count, Rect where, Func<Vector3, bool> free = null)
        {
            Vector3[] at = new Vector3[count];
            for (int i = 0; i < count; i++)
            {
                float far = -1;
                for (int c = 0; c < 24; c++)
                {
                    Vector3 p = new Vector3(Rand(where.xMin, where.xMax), 0, Rand(where.yMin, where.yMax));
                    if (free != null && !free(p)) continue;
                    float near = 9;
                    for (int j = 0; j < i; j++)
                    {
                        Vector3 d = at[j] - p;
                        near = Mathf.Min(near, d.x * d.x + 2.2f * d.z * d.z);
                    }

                    if (near > far) (at[i], far) = (p, near);
                }
            }

            return at;
        }

        /// <summary>The few plates of a seedling, laid into one small flat piece.</summary>
        protected void Seedling(int plant, int leaves, float leaf, LawInk ink, Func<int, LawBlade, LawBlade> fate = null)
        {
            const float side = 1.15f;
            for (int k = 0; k < leaves; k++)
            {
                // one in the middle and one on each of its sides
                float turn = 6.2832f * (k - 1) / 3 - 1.5708f;
                Vector2 at = k == 0 && leaves > 3 || leaves < 2 ? Vector2.zero : side / 1.732f * new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                LawBlade b = Plate(plant, at, at == Vector2.zero, side, 1, ink, Rand());
                Blades.Add(fate != null ? fate(k, b) : b);
            }
        }

        /// <summary>A place in a heap on the ground: broad and flat, highest in the middle.</summary>
        protected Vector3 Heap(float x, float z, float wide, float high)
        {
            float r = Mathf.Sqrt(Rand()), a = Rand(0, 6.28f);
            return new Vector3(x + wide * r * Mathf.Cos(a), 0.025f + high * (1 - r * r) * Rand(), z + 0.42f * wide * r * Mathf.Sin(a));
        }

        /// <summary>Where the ground is cut open toward the viewer.</summary>
        internal const float Edge = -0.24f;

        /// <summary>Where the year or the count stands: under the ground, in the middle.</summary>
        protected Vector3 Below => new Vector3(0, Tall ? -0.26f : -0.34f, Edge);

        /// <summary>How high the wave has thrown the ground at a place, as Why/ChLaw has it.</summary>
        protected float Thrown(float x)
        {
            float w = Mathf.Max(Heave.w, 1e-3f), k = (Mathf.Abs(x - Heave.x) - Heave.y) / w, l = k + 2.3f;
            return Heave.z * (Mathf.Exp(-k * k) + 0.55f * Mathf.Exp(-l * l));
        }

        /// <summary>How far the top of a plant is thrown aside there, as the shaders throw it.</summary>
        protected float Leans(in LawPlant p)
        {
            float x = p.Foot.x, w = Mathf.Max(Heave.w, 1e-3f), k = (Mathf.Abs(x - Heave.x) - Heave.y) / w, l = k + 2.3f;
            float lean = p.Shake + 1.1f / w * Heave.z * (k * Mathf.Exp(-k * k) + 0.55f * l * Mathf.Exp(-l * l)) * Mathf.Sign(x - Heave.x) * (p.Top.y - p.Foot.y);
            return lean * (1 - 0.6f * Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.45f, 0.80f, x * Mathf.Sign(lean) / (1.08f * W))));
        }

        protected static Vector3 Lean(Vector3 a, Vector3 b, float t) => Vector3.LerpUnclamped(a, b, t);

        /// <summary>Who goes within a year goes in the first part of it: so the number that is said at its end is the one that is seen.</summary>
        protected static float Early(float years, float part)
        {
            float whole = Mathf.Ceil(years) - 1;
            return whole + part * (years - whole);
        }

        static readonly string[] InWords = { "", "one year", "two years", "three years", "four years", "five years", "six years", "seven years", "eight years", "nine years", "ten years" };

        /// <summary>How many of a hundred are left at the end of each year; a year between two that were counted has its sign.</summary>
        protected static (string left, string after)[] Count(float[][] curve, int years, string first, string who)
        {
            (string, string)[] says = new (string, string)[years + 1];
            says[0] = (first, who);
            for (int y = 1; y <= years; y++)
            {
                bool counted = Array.Exists(curve, p => Mathf.Abs(p[0] - y) < 0.01f);
                says[y] = ((counted ? "" : "\u2248 ") + Mathf.RoundToInt(100 * Read(curve, y)).ToString(System.Globalization.CultureInfo.InvariantCulture) + " left", "after " + InWords[y]);
            }

            return says;
        }

        protected static string Money(double usd) => usd >= 10 || Math.Abs(usd - Math.Round(usd)) < 0.005 ? "$" + Math.Round(usd).ToString("0", System.Globalization.CultureInfo.InvariantCulture) : "$" + usd.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }

    static class LawText
    {
        /// <summary>The same number for the same word on every machine and in every run.</summary>
        public static int GetHashCodeStable(this string s)
        {
            int h = 17;
            foreach (char c in s) h = unchecked(h * 31 + c);
            return h & 0xffff;
        }
    }
}
