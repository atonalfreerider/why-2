using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>A company as the data file has it (Tools/frontier/build_companies.py). Money in billions of dollars.</summary>
    public sealed class Company
    {
        public sealed class Tie
        {
            public string to, role, what, share;
        }

        public string id, name, zone, valueKind, ceo, ceoRole, city, industry, group, sells, want, fear, stateBy, stateOf, chief;
        public int tile;

        /// <summary>The seat (u, v) and where the body floats (bu, bv), at the 2025 size of its tile.</summary>
        public float u, v, bu, bv, r;

        public double value, value2025, revenue, employees;

        /// <summary>Profit a year; null where the research has none.</summary>
        public double? income;

        public int founded;
        public float desire;

        /// <summary>Who pays: "households", "companies" or "governments".</summary>
        public string pays;

        public float[] temper;

        /// <summary>The part a state owns; <see cref="stateAssumed"/>: it controls the company, how much it owns was not found.</summary>
        public float state;

        public bool stateAssumed;

        /// <summary>What its work keeps a year, in billions, and what it gains beside its work, on what it owns (<see cref="FrontierTiers.Earned"/>).</summary>
        [JsonIgnore] public double Earned => FrontierTiers.Now.Earned(id, revenue, income ?? 0);
        [JsonIgnore] public double Beside => (income ?? 0) - Earned;

        /// <summary>What its work keeps a year beyond an ordinary tenth of what it sells, in billions; 0 when there is nothing beyond.</summary>
        [JsonIgnore] public double Spike => revenue > 0 ? Math.Max(0, Earned - 0.1 * revenue) : 0;

        /// <summary>What it works on, as shares: matter, life, mind (<see cref="FrontierTiers.Company"/>); and the one that counts.</summary>
        [JsonIgnore] public Vector3 Works;

        [JsonIgnore] public Tier Tier => FrontierTiers.Most(Works.x, Works.y, Works.z);

        /// <summary>
        /// The largest single holder of its votes, as far as the research knows: the part held, who that is to it ("chief", "state",
        /// "owner"; empty: nobody holds much), and the words for it.
        /// </summary>
        public float held;

        public string holder, ring;
        public Tie[] ties;

        [JsonIgnore] public int Index, Zone;

        /// <summary>Its rank by value in the world and in its own land, 0 the largest.</summary>
        [JsonIgnore] public int Rank, LandRank;

        [JsonIgnore] public float Steps;
        [JsonIgnore] public Temper Temper;
        [JsonIgnore] public FrontierCompanyBody Body;
        [JsonIgnore] public Pick Pick;

        [JsonIgnore] public string Short => name.IndexOf(" (", StringComparison.Ordinal) is int i && i > 0 ? name.Substring(0, i) : name;
    }

    /// <summary>Money or shares from one company to another: from who pays to who sells, or from who owns to who is owned.</summary>
    public sealed class CompanyLink
    {
        public string from, to;
        public bool owns;

        /// <summary>Percent of the seller's income, or of the shares; 0 where unknown.</summary>
        public float part;

        [JsonIgnore] public Company From, To;
    }

    /// <summary>
    /// The shape of one company's body, in a few numbers: what it makes gives the family (a bank is a low, furrowed vault, a chip
    /// maker an exact lattice, an oil company a tall helmet), its temper and a little chance the rest. The shader builds the
    /// bell from these; here its volume is measured, so that equal value is equal volume whatever the shape.
    /// </summary>
    public sealed class FrontierCompanyBody
    {
        /// <summary>Lights the skin of the largest body has in the mesh over all, and in the close one; staff a light, far and close.</summary>
        public const int FarSkin = 800, NearSkin = 5200, FarStaff = 4000, NearStaff = 500;

        const int NearRim = 620, NearNerves = 3800, MaxMains = 16, Board = 12 + 96, MaxArms = 24, ArmLights = 64, Feed = 1000;

        /// <summary>What a light is (FrCompany.shader).</summary>
        enum Light
        {
            Skin, Staff, Nerve, Knot, Chief, Board, Arm, Feed, Rim, SeatThread, Seat
        }

        struct Family
        {
            public float Tall, Wrap, Shoulder, Lobes, Depth, Hang, Furrow, Crown, InRows, Rows, Mains, Arms, Length, Wave;
        }

        static readonly Dictionary<string, Family> families = new Dictionary<string, Family>
        {
            // a coronal jelly: a low vault with a deep furrow round it
            ["finance"] = new Family { Tall = .62f, Wrap = 112, Shoulder = .72f, Lobes = 16, Depth = .02f, Hang = .07f, Furrow = .14f, Crown = -.05f, InRows = .5f, Rows = 48, Mains = 12, Arms = 16, Length = .9f, Wave = .3f },
            // exact, its lights in straight rows
            ["chips"] = new Family { Tall = .80f, Wrap = 104, Shoulder = .62f, Lobes = 16, Depth = .02f, Hang = .06f, InRows = 1, Rows = 64, Mains = 8, Arms = 16, Length = 1, Wave = .12f },
            // a helmet jelly: tall, pointed, heavy
            ["energy"] = new Family { Tall = 1.35f, Wrap = 118, Shoulder = .9f, Lobes = 12, Depth = .03f, Hang = .10f, Furrow = .08f, Crown = .16f, Mains = 12, Arms = 12, Length = 1.4f, Wave = .4f },
            // a lion's mane: broad, frilled, many arms
            ["retail & consumer"] = new Family { Tall = .60f, Wrap = 101, Shoulder = .82f, Lobes = 20, Depth = .015f, Hang = .05f, Crown = -.02f, Mains = 16, Arms = 24, Length = .95f, Wave = 1 },
            // a comb jelly: two lobes and eight rows of beating light
            ["pharma & health"] = new Family { Tall = 1.2f, Wrap = 135, Shoulder = 1, Lobes = 2, Depth = .16f, Hang = .05f, Crown = -.06f, InRows = .5f, Rows = 8, Mains = 8, Arms = 8, Length = 1.5f, Wave = .5f },
            // a smooth umbrella with fine arms all round
            ["software & internet"] = new Family { Tall = .88f, Wrap = 106, Shoulder = 1, Lobes = 24, Depth = .012f, Hang = .02f, Mains = 14, Arms = 20, Length = 1.2f, Wave = .5f },
            ["AI labs"] = new Family { Tall = 1.05f, Wrap = 128, Shoulder = 1.05f, Lobes = 5, Depth = .05f, Hang = .06f, Crown = .05f, Mains = 16, Arms = 10, Length = 1.2f, Wave = .5f },
            ["devices"] = new Family { Tall = .74f, Wrap = 108, Shoulder = .85f, Lobes = 4, Depth = .07f, Hang = .03f, Mains = 12, Arms = 16, Length = .9f, Wave = .4f },
            ["media & telecom"] = new Family { Tall = 1.1f, Wrap = 112, Shoulder = .9f, Lobes = 8, Depth = .04f, Hang = .07f, Furrow = .22f, Crown = .03f, Mains = 8, Arms = 8, Length = 1.7f, Wave = .8f },
            ["mining & materials"] = new Family { Tall = .95f, Wrap = 125, Shoulder = .8f, Lobes = 3, Depth = .06f, Hang = .05f, Furrow = .04f, Crown = .04f, Mains = 9, Arms = 9, Length = 1, Wave = .3f },
            ["conglomerates"] = new Family { Tall = .9f, Wrap = 120, Shoulder = .85f, Lobes = 5, Depth = .06f, Hang = .07f, Mains = 15, Arms = 15, Length = 1.1f, Wave = .5f },
            [""] = new Family { Tall = .82f, Wrap = 115, Shoulder = .68f, Lobes = 6, Depth = .06f, Hang = .03f, Furrow = .07f, InRows = .35f, Rows = 36, Mains = 12, Arms = 12, Length = .95f, Wave = .25f }
        };

        /// <summary>
        /// The radius of a ball a body's volume equals, against <see cref="Company.r"/>: the same for all, chosen so that a common
        /// bell is about as wide as r says.
        /// </summary>
        const float Ball = 0.76f;

        /// <summary>World units of one unit of the shape; how high its crown and how low its rim lie from its middle, in world units.</summary>
        public readonly float Scale, Top, Bottom;

        /// <summary>How far its arms hang below its middle, in world units.</summary>
        public readonly float Reach;

        internal readonly Vector4 At, Size, Bell, Lobe, Form, Arms, Law, Self, Votes, Works;

        /// <summary>How many of them the shader reads (CO_AT .. CO_WORKS), and a body's row of them.</summary>
        internal const int Numbers = 10;

        internal void Write(Vector4[] rows, int from)
        {
            rows[from] = At;
            rows[from + 1] = Size;
            rows[from + 2] = Bell;
            rows[from + 3] = Lobe;
            rows[from + 4] = Form;
            rows[from + 5] = Arms;
            rows[from + 6] = Law;
            rows[from + 7] = Self;
            rows[from + 8] = Votes;
            rows[from + 9] = Works;
        }

        public FrontierCompanyBody(Company c, double pay)
        {
            Family f = families.TryGetValue(c.group ?? "", out Family known) ? known : families[""];
            uint seed = FrontierLand.HashBits(c.Index, 77, 5u);
            float Chance(int k) => (FrontierLand.HashBits((int)(seed & 0xffff), k, 9u) >> 8) * (1f / 16777216f);
            Temper t = c.Temper;
            float tall = f.Tall * (0.92f + 0.16f * Chance(1)), depth = f.Depth * (0.85f + 0.3f * Chance(2));
            float wrap = 1 - Mathf.Cos((f.Wrap + 6 * Chance(3) - 3) * Mathf.Deg2Rad);
            float crown = Height(tall, wrap, f, 0), rim = Height(tall, wrap, f, 1);
            float middle = 0.5f * (crown + rim);
            Scale = c.r * Ball / Mathf.Pow(Volume(tall, wrap, depth, f) / (4f / 3f * Mathf.PI), 1f / 3f);
            Top = (crown - middle) * Scale;
            Bottom = (rim - middle) * Scale;

            At = new Vector4(c.tile, c.bu, c.bv, c.Steps);
            // who looks far ahead takes slow strokes: from about three seconds to nine
            Size = new Vector4(Scale, Chance(4), FlowClock.SeamlessRate(1 / Mathf.Lerp(3.2f, 9f, Mathf.InverseLerp(0.3f, 0.95f, t.Ahead))), Heart(c));
            Bell = new Vector4(tall, wrap, f.Shoulder, middle);
            Lobe = new Vector4(f.Lobes, depth, f.Hang, f.Furrow);
            Form = new Vector4(f.Crown, f.InRows, Mathf.Max(1, f.Rows), f.Mains);
            float length = f.Length * Mathf.Lerp(0.7f, 1.35f, t.Ahead);
            Arms = new Vector4(f.Arms, length, Mathf.Lerp(-0.05f, 0.75f, t.Bold) - 0.35f * Mathf.Max(0, t.Guard - 0.4f), f.Wave);
            Reach = (middle - rim + 1.2f * length) * Scale;
            float left = c.revenue > 0 && c.income.HasValue ? Mathf.Clamp((float)(c.Earned / c.revenue), -0.7f, 0.6f) : 0;
            Law = new Vector4(c.state, c.desire, left, c.revenue > 0 ? Mathf.Clamp((float)(pay / c.revenue), 0.03f, 0.6f) : 0.2f);
            Self = new Vector4(t.Ahead, t.Bold, t.Guard, c.ceo.Contains(" and ") ? 2 : 1);
            Votes = new Vector4(c.held, c.holder == "chief" ? 0 : c.holder == "state" ? 1 : 2);
            // the gold inside is to the whole as what is kept beyond the ordinary in a year is to what the company is worth: a dollar is as large in both
            float gold = c.Spike > 0 ? c.r * Ball * Mathf.Pow((float)(c.Spike / c.value), 1f / 3f) / Scale : 0;
            Works = new Vector4(c.Works.x, c.Works.y, c.revenue > 0 ? Mathf.Min((float)(c.Spike / c.revenue), 0.6f) : 0, gold);
        }

        /// <summary>How bright those who work in it are from afar: its staff against its value, from 0.3 (a few thousand hold up a trillion) to 1.</summary>
        static float Heart(Company c) => Mathf.Lerp(0.3f, 1f, Mathf.InverseLerp(-2.2f, 1f, Mathf.Log10((float)(c.employees / 1000 / Math.Max(c.value, 0.1)) + 1e-4f)));

        // the bell of the shader at rest, without its lobes
        static float Ring(float wrap, Family f, float u)
        {
            float c = 1 - u * wrap, g = (u - 0.62f) * 13;
            return Mathf.Pow(Mathf.Max(Mathf.Sqrt(Mathf.Clamp01(1 - c * c)), 1e-4f), f.Shoulder) * (1 - f.Furrow * Mathf.Exp(-g * g));
        }

        static float Height(float tall, float wrap, Family f, float u)
        {
            float c = 1 - u * wrap, s = 1 - c * c, d = u * u;
            return c * tall * (c > 0 ? 1 : 0.85f) + f.Crown * Mathf.Exp(-s * 7) - 0.5f * f.Hang * d * d * d;
        }

        static float Volume(float tall, float wrap, float depth, Family f)
        {
            const int n = 200;
            float sum = 0, r0 = 0, y0 = Height(tall, wrap, f, 0), top = y0;
            for (int i = 1; i <= n; i++)
            {
                float u = (float)i / n, r = Ring(wrap, f, u), y = Height(tall, wrap, f, u);
                float lobes = 1 + 0.5f * depth * depth * u * u * u * u;
                sum += Mathf.PI * 0.5f * (r * r + r0 * r0) * lobes * (y0 - y);
                r0 = r;
                y0 = y;
            }

            return sum - 2f / 3f * Mathf.PI * r0 * r0 * 0.42f * (top - y0);
        }

        // ---------------------------------------------------------------- meshes, filled on a worker

        /// <summary>Lights and shells waiting to become a mesh.</summary>
        internal sealed class Build
        {
            readonly List<Vector4> at = new List<Vector4>(), corner = new List<Vector4>();
            readonly List<int> index = new List<int>();

            public int Indices => index.Count;

            void Vertex(float body, float kind, float x, float y, float cx, float cy, float number, float many)
            {
                at.Add(new Vector4(body, kind, x, y));
                corner.Add(new Vector4(cx, cy, number, many));
            }

            void Dot(int body, Light kind, float x, float y, int number, float many = 0)
            {
                int k = at.Count;
                Vertex(body, (int)kind, x, y, -1, -1, number, many);
                Vertex(body, (int)kind, x, y, -1, 3, number, many);
                Vertex(body, (int)kind, x, y, 3, -1, number, many);
                index.Add(k);
                index.Add(k + 1);
                index.Add(k + 2);
            }

            // any first part of this sequence covers the skin evenly, so a body can show as many lights as it has room for
            void Skin(int body, int n)
            {
                for (int i = 0; i < n; i++) Dot(body, Light.Skin, (0.5f + i * 0.7548776662f) % 1, (float)((0.5 + i * 0.5698402910) % 1), i);
            }

            /// <summary>A body as it is seen among the others.</summary>
            public void Far(Company c, int skin, int staff)
            {
                Skin(c.Index, skin);
                int rim = skin / 7;
                for (int i = 0; i < rim; i++) Dot(c.Index, Light.Rim, (0.5f + i * 0.61803399f) % 1, 1, i);
                for (int i = 0; i < staff; i++) Dot(c.Index, Light.Staff, 0, 0, i, staff * (FarStaff / (float)NearStaff));
                Dot(c.Index, Light.Chief, 0, 0, 0);
                if (c.Body.Self.w > 1.5f) Dot(c.Index, Light.Chief, 0, 0, 1);
                int k = at.Count;
                for (int j = 0; j < 2; j++)
                {
                    Vertex(c.Index, (int)Light.SeatThread, c.u, c.v, -1, j, 0, 0);
                    Vertex(c.Index, (int)Light.SeatThread, c.u, c.v, 1, j, 0, 0);
                }

                index.AddRange(new[] { k, k + 1, k + 2, k + 1, k + 3, k + 2 });
                Dot(c.Index, Light.Seat, c.u, c.v, 0);
            }

            /// <summary>Any body, opened: the material says which. The staff come last, so a body draws only as many as it has.</summary>
            public void Near(int most, float share)
            {
                int Cut(int n) => Mathf.Max(8, Mathf.RoundToInt(n * share));
                Skin(-1, Cut(NearSkin));
                int rim = Cut(NearRim), nerves = Cut(NearNerves), arm = Cut(ArmLights), feed = Cut(Feed);
                for (int i = 0; i < rim; i++) Dot(-1, Light.Rim, (0.5f + i * 0.61803399f) % 1, 1, i);
                for (int i = 0; i < nerves; i++) Dot(-1, Light.Nerve, (0.5f + i * 0.7548776662f) % 1, Along((float)((0.5 + i * 0.5698402910) % 1)), i);
                for (int i = 0; i < 7 * MaxMains; i++) Dot(-1, Light.Knot, 0, 0, i);
                int board = 12 + Cut(Board - 12);
                for (int i = 0; i < board; i++) Dot(-1, Light.Board, 0, 0, i, board);
                for (int j = 0; j < MaxArms; j++)
                {
                    for (int i = 0; i < arm; i++) Dot(-1, Light.Arm, j, (i + 0.5f) / arm, j * arm + i);
                }

                for (int i = 0; i < feed; i++) Dot(-1, Light.Feed, 0, 0, i);
                BeforeStaff = index.Count;
                for (int i = 0; i < most; i++) Dot(-1, Light.Staff, 0, 0, i, most);
            }

            public int BeforeStaff;

            // a nerve forks at 0.19, 0.46 and 0.72 of its way (Nerve in the shader): shared out so that every branch is as dense as the next
            static float Along(float share)
            {
                float x = share * 4.01f;
                return x < 0.19f ? x : (x -= 0.19f) < 0.54f ? 0.19f + x / 2 : (x -= 0.54f) < 1.04f ? 0.46f + x / 4 : 0.72f + Mathf.Min(0.28f, (x - 1.04f) / 8);
            }

            /// <summary>The closed dark body: the skin down to the rim and the vault under it.</summary>
            public void Shell(int body, int round, int down, int under)
            {
                int first = at.Count, rows = down + under;
                for (int j = 0; j <= rows; j++)
                {
                    // closer rows near the rim, where the skin turns under
                    float s = j <= down ? 1 - Mathf.Pow(1 - (float)j / down, 1.25f) : 1 + (float)(j - down) / under;
                    for (int i = 0; i <= round; i++) Vertex(body, 0, i * (2 * Mathf.PI / round), s, 0, 0, 0, 0);
                }

                for (int j = 0; j < rows; j++)
                {
                    for (int i = 0; i < round; i++)
                    {
                        int a = first + j * (round + 1) + i, b = a + 1, c = a + round + 1, d = c + 1;
                        index.Add(a);
                        index.Add(b);
                        index.Add(d);
                        index.Add(a);
                        index.Add(d);
                        index.Add(c);
                    }
                }
            }

            /// <summary>The mesh (main thread). Its bounds are the whole frontier: the GPU places it.</summary>
            public Mesh ToMesh(string name)
            {
                int n = at.Count;
                Vector4[] woven = new Vector4[2 * n];
                for (int i = 0; i < n; i++)
                {
                    woven[2 * i] = at[i];
                    woven[2 * i + 1] = corner[i];
                }

                Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertexBufferParams(n, new VertexAttributeDescriptor(VertexAttribute.Position, VertexAttributeFormat.Float32, 4),
                    new VertexAttributeDescriptor(VertexAttribute.TexCoord0, VertexAttributeFormat.Float32, 4));
                m.SetVertexBufferData(woven, 0, 0, 2 * n);
                m.SetIndices(index, MeshTopology.Triangles, 0, false);
                m.bounds = Everywhere;
                return m;
            }

            public static readonly Bounds Everywhere = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9));
        }
    }
}
