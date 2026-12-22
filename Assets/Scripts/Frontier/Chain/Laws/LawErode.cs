using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Gold draws rivals: NVIDIA's crown shines in its cup, and from all sides others climb toward the light. Leaf by leaf the gold
    /// goes over to them and turns into plain leaf: as fast as it went from others who led, most of it in the first years, and more
    /// than half of the lead is still there after ten. What becomes of NVIDIA nobody knows: so every year has its sign.
    /// </summary>
    sealed class ErodePlay : LawPlay
    {
        const int Leaves = 175;
        const int Years = 10;

        /// <summary>When each year is over: the first ones, in which much happens, take longer than the last.</summary>
        static readonly float[] ends = { 0.08f, 0.26f, 0.40f, 0.51f, 0.59f, 0.655f, 0.71f, 0.76f, 0.805f, 0.845f, 0.88f };

        public override float Seconds => 10;
        public override float Best => 0.42f;
        public override string Light => "Gold is what stays beyond an ordinary business";

        Vector3 works;
        Vector2 crown, small;
        float rim, deep, radius;
        Vector3[] foot, low, high, theirs;
        float[][] lead;
        string[] years, left;
        static readonly string[] Ids = { "amd", "google", "amazon", "huawei" };

        static float When(float year)
        {
            int k = Mathf.Clamp(Mathf.FloorToInt(year), 0, Years - 1);
            return Mathf.LerpUnclamped(ends[k], ends[k + 1], year - k);
        }

        protected override void Build()
        {
            ChainNet.Node node = Facts.Of("nvidia");
            ChainField.Moat moat = Facts.Field.Of(node);
            works = Works(node);
            float stays = node != null ? Mathf.Max(1, (float)node.Size) : 260;
            int gold = Mathf.RoundToInt(Leaves * Mathf.Clamp01((node != null ? (float)node.gold : 200) / stays));
            int rows = moat != null ? Mathf.Clamp(Mathf.RoundToInt(moat.years), 2, 12) : 8;
            string[] kinds = moat != null && moat.kinds.Length > 0 ? moat.kinds : new[] { "leaving", "know-how" };
            float leaf = Tall ? 0.142f : 0.146f;
            radius = Tall ? 0.56f : 0.62f;
            deep = 0.066f * rows;
            rim = H * (Tall ? 0.51f : 0.61f);
            crown = Size(Leaves, leaf);
            theirs = new Vector3[4];
            foot = new Vector3[5];
            low = new Vector3[5];
            high = new Vector3[5];
            float[] aside = Tall ? new[] { -1.08f, -0.62f, 0.62f, 1.08f } : new[] { -1.62f, -0.98f, 0.98f, 1.62f };
            float[] up = { 0.88f, 0.72f, 0.74f, 0.82f };
            PlantCount = 5;
            Say();
            int lost = Mathf.RoundToInt((1 - lead[Years][1]) * gold), of = 0;
            Crown(0, Leaves, gold, leaf, works, (k, b) =>
            {
                if (b.Is != LawInk.Gold || of >= lost) return b;
                int to = 1 + (b.At.x < 0 ? of % 2 == 0 ? 0 : 1 : of % 2 == 0 ? 3 : 2);
                b.Loose = When(Mathf.Min(Years, Reaches(lead, 1 - (of++ + 0.5f) / gold)));
                b.Lands = b.Loose + Rand(0.10f, 0.14f);
                b.Into = to;
                b.Turns = TierOf(Works(Facts.Of(Ids[to - 1])), Rand());
                b.When = Mathf.Lerp(b.Loose, b.Lands, 0.88f);
                Vector3 d = Ball().normalized;
                d.y = Mathf.Abs(d.y);
                b.To = d * Mathf.Pow(Rand(), 0.4f) * 1.05f;
                b.Arc = Rand(0.05f, 0.16f);
                return b;
            });
            MoatCup(0, kinds, rows, radius, deep);
            low[0] = high[0] = new Vector3(0, rim - deep, 0);
            small = Size(30, leaf * 0.86f);
            for (int j = 1; j <= 4; j++)
            {
                theirs[j - 1] = Works(Facts.Of(Ids[j - 1]));
                float s = Mathf.Sign(aside[j - 1]);
                foot[j] = new Vector3(aside[j - 1], 0, j == 2 || j == 3 ? -0.14f : 0.16f);
                low[j] = foot[j] + new Vector3(-s * 0.02f, 0.26f + 0.05f * (j % 3), 0);
                high[j] = new Vector3(aside[j - 1] - s * (Tall ? 0.10f : 0.20f), rim * up[j - 1], foot[j].z * 0.7f);
                Crown(j, 20, 0, leaf * 0.86f, theirs[j - 1], (k, b) =>
                {
                    b.Opens = k < 6 ? -1 : Mathf.Lerp(0.12f, 0.80f, (k - 6) / 14f);
                    return b;
                });
            }
        }

        public override void At(float t)
        {
            int year = 0;
            while (year < Years && t >= ends[year + 1]) year++;
            float now = year < Years ? year + Mathf.InverseLerp(ends[year], ends[year + 1], t) : Years, stays = Read(lead, now), climb = Mathf.Pow(Mathf.InverseLerp(ends[0], ends[Years], t), 0.75f), middle = rim + crown.y * 0.55f;
            ref LawPlant p = ref Plants[0];
            p.Stand(foot[0], high[0], 0.105f, 0.075f);
            p.There = p.Light = p.Leaf = 1;
            p.Works = works;
            p.Sap = 0.95f * stays;
            p.Wide = crown.x;
            p.High = crown.y;
            p.Lift = middle - high[0].y;
            p.Flare = Carries(radius, p.R1);
            for (int j = 1; j <= 4; j++)
            {
                ref LawPlant q = ref Plants[j];
                float grown = Step(0, 1, climb * (j == 2 ? 1.12f : j == 3 ? 1.05f : 1)), size = Mathf.Lerp(0.55f, 1.05f, grown);
                q.Stand(foot[j], Lean(low[j], high[j], grown), Mathf.Lerp(0.022f, 0.044f, grown), Mathf.Lerp(0.013f, 0.024f, grown));
                q.There = q.Light = 1;
                q.Leaf = Mathf.Lerp(0.75f, 1, grown);
                q.Works = theirs[j - 1];
                q.Sap = 0.10f + 0.65f * grown;
                q.Wide = small.x * size;
                q.High = small.y * size;
                q.Lift = q.High * 0.62f;
                // on a phone the cup leaves no room over the crowns: there each name stands at the foot; else those next to it stand a little off
                Vector3 off = Tall ? new Vector3(0, -0.10f, 0) : new Vector3(j == 2 ? -0.09f : j == 3 ? 0.09f : 0, q.Lift + q.High + (j == 2 || j == 3 ? 0.13f : 0.09f), 0);
                Words[3 + j] = new LawWord { Text = names[j - 1], At = (Tall ? new Vector3(foot[j].x, 0, -0.20f) : q.Top) + off, Shown = Step(0.02f, 0.10f, t) };
            }

            Lamp = new Vector4(0, middle, -0.15f, 1.35f * stays);
            Glows[0] = new LawGlow { At = new Vector3(0, middle + 0.1f, 0.4f), Radius = 1.2f, Light = 0.14f * stays, Is = LawInk.Gold };
            Vector3 over = new Vector3(0, middle + crown.y + (Tall ? 0.15f : 0.16f), 0), under = Below + new Vector3(0, Tall ? -0.085f : 0, 0);
            Words[0] = new LawWord { Text = "NVIDIA", At = over, Shown = 1, Large = true };
            Words[1] = new LawWord { Text = left[year], At = over, Shown = 1, Quiet = true };
            Words[2] = new LawWord { Text = years[year], At = under, Shown = 1, Large = true };
            Words[3] = new LawWord { Text = year > 0 ? "if it goes as for others who led" : Tall ? "gold is what stays beyond the ordinary" : "its gold draws rivals", At = under, Shown = 1, Quiet = true };
        }

        string[] names;

        /// <summary>How much of a lead is left at the end of each year, and how that is said.</summary>
        void Say()
        {
            names = new[] { "AMD", Tall ? "Google\u2019s\nown chips" : "Google\u2019s own chips", Tall ? "Amazon\u2019s\nown chips" : "Amazon\u2019s own chips", "Huawei" };
            lead = new float[Years + 1][];
            years = new string[Years + 1];
            left = new string[Years + 1];
            for (int y = 0; y <= Years; y++)
            {
                lead[y] = new[] { y, Facts.Field.LeadLeft(false, y) };
                years[y] = y == 0 ? "today" : y == 1 ? "\u2248 one year later" : $"\u2248 {y} years later";
                left[y] = y == 0 ? "all of its gold" : $"\u2248 {Mathf.RoundToInt(100 * lead[y][1])} of 100 of its gold left";
            }
        }
    }
}
