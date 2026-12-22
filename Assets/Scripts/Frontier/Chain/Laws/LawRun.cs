using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Run to stay where you are: the light falls only so deep, and the ten most valuable firms of the world hold their crowns in it.
    /// What it takes to be among them grows all the time; the light climbs, one climbs with it, and the ground is left behind. Every
    /// trunk that keeps its crown in the same place has to grow without a rest: one sees its knots run down. Who grows more slowly
    /// sinks into the dark, and others come up. A crown stands as high over the edge of the light as its firm is worth more than the
    /// tenth, a doubling always the same way.
    /// </summary>
    sealed class RunPlay : LawPlay
    {
        const int Leaves = 20, Sheds = 7;

        /// <summary>When one list goes over into the next; between them it stands still for a while, and the year that is said is one that was counted.</summary>
        static readonly float[] starts = { 0.15f, 0.52f }, ends = { 0.40f, 0.84f };

        /// <summary>Who stands in the place of whom: ten places from left to right.</summary>
        static readonly string[][] places =
        {
            new[] { "BP", "Meta" }, new[] { "Toyota", "Johnson & Johnson", "TSMC" }, new[] { "Citigroup", "JPMorgan", "Broadcom" }, new[] { "Gazprom", "Apple" }, new[] { "General Electric", "SpaceX" }, new[] { "Microsoft" },
            new[] { "Bank of America", "Berkshire Hathaway", "Anthropic" }, new[] { "ICBC", "Google" }, new[] { "ExxonMobil", "NVIDIA" }, new[] { "Shell", "Amazon" }
        };

        public override float Seconds => 11;
        public override float Best => 0.46f;
        public override string Light => "The ten most valuable firms stand in the light";

        sealed class Firm
        {
            /// <summary>Its name, on a phone in two lines if it is a long one.</summary>
            public string Name;

            /// <summary>In which of the lists it stands.</summary>
            public bool[] In;

            /// <summary>How high its crown is over the edge of the light in the year of each list.</summary>
            public float[] Over;

            public Vector3 Works;
            public float X, Z, Own;
        }

        readonly List<Firm> firms = new List<Firm>();
        float[] sunk;
        Vector2 crown;
        string[] said, left;
        float edge, step;

        protected override void Build()
        {
            LawFacts.Top top = Facts.top;
            int years = top.years.Length;
            float leaf = Tall ? 0.118f : 0.112f;
            crown = Size(Leaves, leaf, 1.6f);
            edge = Tall ? 1.32f : 1.20f;
            // a doubling
            step = Tall ? 0.47f : 0.54f;
            Dusk = 0.62f;
            float[] least = new float[years];
            sunk = new float[years];
            for (int y = 0; y < years; y++)
            {
                least[y] = float.PositiveInfinity;
                foreach (string name in top.lists[y]) least[y] = Mathf.Min(least[y], top.worth[name][y]);
                sunk[y] = step * Mathf.Log(least[y] / least[0], 2);
            }

            for (int k = 0; k < places.Length; k++)
            {
                for (int m = 0; m < places[k].Length; m++)
                {
                    string name = places[k][m];
                    if (!top.worth.TryGetValue(name, out float[] worth)) continue;
                    Firm f = new Firm { Name = Tall && name.Length > 11 ? Broken(name) : name, In = new bool[years], Over = new float[years], Works = Facts.WorksLike(name), Own = Rand() };
                    f.X = Mathf.Lerp(-0.91f, 0.91f, k / (places.Length - 1f)) * W + (m == 1 ? 0.05f : m == 2 ? -0.04f : 0);
                    f.Z = m == 1 ? 0.16f : m == 2 ? -0.06f : k % 2 == 0 ? 0.02f : 0.08f;
                    for (int y = 0; y < years; y++)
                    {
                        f.In[y] = System.Array.IndexOf(top.lists[y], name) >= 0;
                        // where nobody counted it: somewhere in the dark
                        f.Over[y] = worth[y] > 0 ? step * Mathf.Log(worth[y] / least[y], 2) : -float.MaxValue;
                    }

                    firms.Add(f);
                }
            }

            PlantCount = firms.Count;
            for (int i = 0; i < firms.Count; i++)
            {
                Firm f = firms[i];
                Crown(i, Leaves, 8, leaf, f.Works, (k, b) =>
                {
                    if (b.Is == LawInk.Gold) Shines(f, ref b);
                    // who runs sheds the old leaves and puts out new ones in their place
                    if (k >= Sheds) return b;
                    LawBlade again = b;
                    int phase = k % 3 == 0 ? 0 : 1;
                    b.Loose = Mathf.Lerp(starts[phase], ends[phase], Rand(0.02f, 0.95f));
                    b.Lands = b.Loose + Rand(0.12f, 0.17f);
                    b.To = new Vector3(f.X + Rand(-0.25f, 0.25f), Rand(-0.1f, 0.1f), f.Z + Rand(-0.15f, 0.1f));
                    b.Ends = b.Lands - 0.045f;
                    again.Opens = b.Loose + 0.012f;
                    Blades.Add(again);
                    return b;
                }, 1.6f);
            }

            said = new string[years];
            left = new string[years];
            for (int y = 0; y < years; y++)
            {
                said[y] = top.years[y].ToString(CultureInfo.InvariantCulture);
                int still = 0;
                foreach (string name in top.lists[y]) still += System.Array.IndexOf(top.lists[0], name) >= 0 ? 1 : 0;
                left[y] = y == 0 ? "the ten most valuable firms" : Counts[still] + (still == 1 ? " of them is still there" : " of them are still there");
            }
        }

        /// <summary>In two lines, the first the shorter one: "Bank of" over "America".</summary>
        static string Broken(string name)
        {
            int at = name.LastIndexOf(' ');
            return at < 0 ? name : name.Substring(0, at) + "\n" + name.Substring(at + 1);
        }

        static readonly string[] Counts = { "none", "one", "two", "three", "four", "five", "six", "seven", "eight", "nine", "all ten" };

        /// <summary>Gold is what one has in the light: who comes up finds it, who sinks loses it.</summary>
        void Shines(Firm f, ref LawBlade b)
        {
            LawInk plain = TierOf(f.Works, Rand());
            int first = System.Array.IndexOf(f.In, true), last = System.Array.LastIndexOf(f.In, true);
            if (first > 0) (b.Is, b.Turns, b.When) = (plain, LawInk.Gold, Mathf.Lerp(starts[first - 1], ends[first - 1], 0.72f) + Rand(0, 0.05f));
            else if (last < f.In.Length - 1) (b.Turns, b.When) = (plain, Mathf.Lerp(starts[last], ends[last], 0.36f) + Rand(0, 0.05f));
        }

        /// <summary>How high a crown is over the edge of the light, in the year of a list; one that nobody counted is a small one on the ground.</summary>
        float Over(Firm f, int y) => Mathf.Max(f.Over[y], -edge - sunk[y] + 0.16f + 0.20f * f.Own);

        public override void At(float t)
        {
            int y = t < starts[1] ? 0 : 1;
            float all = Step(starts[y], ends[y], t);
            Sunk = Mathf.Lerp(sunk[y], sunk[y + 1], all);
            float under = Mathf.Min(Sunk, 0.75f);
            for (int i = 0; i < firms.Count; i++)
            {
                Firm f = firms[i];
                // they do not all come and go in the same moment
                float late = 0.05f * (f.Own - 0.5f), s = Step(starts[y] + 0.03f + late, ends[y] - 0.03f + late, t), over = Mathf.Lerp(Over(f, y), Over(f, y + 1), s);
                float here = Step(-0.16f, -0.01f, over), top = edge + over;
                ref LawPlant p = ref Plants[i];
                // the foot goes down with the ground; when nobody sees it any more, only the bark runs on
                p.Stand(new Vector3(f.X, -under, f.Z), new Vector3(f.X + 0.02f * (f.Own - 0.5f), Mathf.Max(top, -under + 0.06f), f.Z), 0.034f, 0.021f);
                p.Slide = Sunk - under;
                p.There = Step(-0.75f, -0.55f, top);
                p.Leaf = Mathf.Lerp(0.80f, 1, here);
                p.Light = Mathf.Lerp(0.40f, 1, here);
                p.Works = f.Works;
                p.Sap = 0.75f * here;
                p.Knots = 0.115f;
                p.Wide = crown.x * Mathf.Lerp(0.82f, 1, here);
                p.High = crown.y * Mathf.Lerp(0.82f, 1, here);
                p.Lift = 0.72f * p.High;
            }

            // each place says who stands in the light there
            for (int k = 0, i = 0; k < places.Length; k++)
            {
                LawWord w = new LawWord { Text = "" };
                for (int m = 0; m < places[k].Length; m++, i++)
                {
                    float lit = Step(-0.02f, 0.0f, Plants[i].Top.y - edge) * (Stands(firms[i], t) ? 1 : 0);
                    if (lit <= w.Shown) continue;
                    ref LawPlant p = ref Plants[i];
                    // who was among the first ten and still is stands out
                    w = new LawWord { Text = firms[i].Name, At = p.Top + new Vector3(0, p.Lift + 1.02f * p.High + 0.05f, 0), Shown = lit, Quiet = !firms[i].In[0], Moves = true };
                }

                Words[k] = w;
            }

            // as deep as the light falls
            FallCount = 6;
            for (int i = 0; i < FallCount; i++)
            {
                float x = Mathf.Lerp(-0.85f, 0.85f, i / (FallCount - 1f)) * W;
                Falls[i] = new LawFall { From = new Vector3(x, H + 0.30f, 0.05f), To = new Vector3(x, edge - 0.04f, 0.05f), Wide0 = 0.34f * W, Wide1 = 0.34f * W, Is = LawInk.Gold, Amount = 0.30f, Speed = 0.42f, Long = 0.05f, Broad = 1.2f, Dawn = 0.20f };
            }

            Rift = new Vector4(0, 0, edge - 0.10f, Mathf.Lerp(0.80f, 0.94f, Mathf.Clamp01(2 * Sunk)));
            Lamp = new Vector4(0, H + 0.2f, -0.5f, 1.0f);
            int stands = t < starts[0] ? 0 : t >= ends[1] - 0.02f ? 2 : t >= ends[0] - 0.02f && t < starts[1] ? 1 : -1;
            Words[places.Length] = new LawWord { Text = stands >= 0 ? said[stands] : "ten years pass", At = Below, Shown = 1, Large = stands >= 0, Quiet = stands < 0 };
            Words[places.Length + 1] = new LawWord { Text = stands >= 0 ? left[stands] : "", At = Below, Shown = stands >= 0 ? 1 : 0, Quiet = true };
        }

        /// <summary>It is one of the ten in the year to which the play has come, or was in the last.</summary>
        static bool Stands(Firm f, float t)
        {
            float half0 = Mathf.Lerp(starts[0], ends[0], 0.45f), half1 = Mathf.Lerp(starts[1], ends[1], 0.45f);
            return f.In[t < half0 ? 0 : t < half1 ? 1 : 2];
        }
    }
}
