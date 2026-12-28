using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Where all can do it, the price falls to the cost: a medicine with one maker, a crown full of gold within the rings of its licence. The
    /// patent ends, six others come up beside it, and with each of them so much of the gold falls as the price did.
    /// </summary>
    sealed class CompetePlay : LawPlay
    {
        const int Copies = 6, Leaves = 100, Gold = 95;
        // a copier shoots up the moment it is counted: what stands is never more than the label names
        const float Opens = 0.14f, Grows = 0.03f;

        /// <summary>When each of them stands. The price was counted with one of them, with two, four and six: so the last four come two by two.</summary>
        static readonly float[] stands = { 0, 0.29f, 0.45f, 0.61f, 0.61f, 0.77f, 0.77f };

        public override float Seconds => 9.5f;
        public override float Best => 0.86f;
        public override string Light => "One plate of gold is one dollar of a price of $100";

        static readonly Vector3 made = new Vector3(0.12f, 0.70f, 0.18f);
        float rim;
        Vector2 crown;
        Vector3[] foot, top;
        float[][] price;

        static float Comes(int k) => stands[k];

        protected override void Build()
        {
            price = Law.curve ?? new[] { new[] { 0f, 1f }, new[] { 6f, 0.05f } };
            float leaf = Tall ? 0.150f : 0.146f, lower = Tall ? 0.62f : 0.54f;
            rim = H * (Tall ? 0.50f : 0.60f);
            crown = Size(Leaves, leaf);
            PlantCount = 1 + Copies;
            // which of the gold goes with whom: as the price falls to a part, only that part of the leaves can stay
            int gone = 0;
            Crown(0, Leaves, Gold, leaf, made, (k, b) =>
            {
                if (b.Is != LawInk.Gold) return b;
                int with = Mathf.Clamp(Mathf.CeilToInt(Reaches(price, 1 - (gone++ + 0.5f) / Leaves) - 0.001f), 1, Copies);
                b.Loose = Comes(with) - 0.02f + Rand(0, 0.055f);
                b.Lands = b.Loose + Rand(0.10f, 0.16f);
                b.To = Heap(0, -0.02f, Tall ? 0.80f : 1.05f, 0.24f);
                return b;
            });
            MoatRound(0, new[] { "licence" }, 9, MoatNeck + 0.10f * crown.y, 1.08f * crown.x, 0.036f, (row, turn, b) =>
            {
                b.Loose = Opens + 0.05f * Mathf.Repeat(turn / 6.2832f + 0.25f, 1) + 0.006f * (8 - row) + Rand(0, 0.02f);
                b.Lands = b.Loose + Rand(0.08f, 0.12f);
                b.To = new Vector3(b.At.x * Rand(1.2f, 1.9f), 0.015f, b.At.z * Rand(0.5f, 0.9f) - 0.05f);
                b.Ends = b.Lands + Rand(0.02f, 0.10f);
                return b;
            });
            foot = new Vector3[PlantCount];
            top = new Vector3[PlantCount];
            foot[0] = Vector3.zero;
            top[0] = new Vector3(0, rim - MoatNeck, 0);
            float[] aside = Tall ? new[] { -0.44f, 0.46f, -0.80f, 0.82f, -1.13f, 1.14f } : new[] { -0.62f, 0.66f, -1.12f, 1.16f, -1.62f, 1.66f };
            for (int k = 1; k <= Copies; k++)
            {
                foot[k] = new Vector3(aside[k - 1], 0, Rand(-0.06f, 0.14f));
                top[k] = foot[k] + new Vector3(Rand(-0.05f, 0.05f), (rim - lower) * Rand(0.86f, 1.06f), 0);
                LawInk ink = k == 2 ? LawInk.Mind : k == 5 ? LawInk.Matter : LawInk.Life;
                // hardly more than the bare wood: what is left to live on
                Vector3[] ends = Bare(k, 3);
                for (int j = 0; j < 2; j++)
                {
                    Vector3 at = ends[1 + 6 * j], way = new Vector3(at.x, 0.45f, at.z - 0.3f).normalized;
                    Blades.Add(new LawBlade
                    {
                        Plant = k, At = at + 0.12f * way, Way = way, Sun = 1, High = 0.6f, Chance = Rand(), Is = ink, Turns = ink, When = 9, Opens = Comes(k) + 0.02f + 0.02f * j, Loose = 2, Lands = 3, Into = -1, Long = leaf
                    });
                }
            }
        }

        public override void At(float t)
        {
            float gold = 0;
            int makers = 0;
            for (int k = 1; k <= Copies; k++)
            {
                gold += Step(Comes(k) - 0.02f, Comes(k) + 0.06f, t) * (Read(price, k - 1) - Read(price, k));
                if (t >= Comes(k)) makers = k;
            }

            float left = Mathf.Clamp01(1 - gold), middle = rim + crown.y * 0.55f;
            ref LawPlant p = ref Plants[0];
            p.Stand(foot[0], top[0], 0.062f, 0.046f);
            p.There = p.Light = p.Leaf = 1;
            p.Works = made;
            p.Sap = 0.75f * left + 0.10f;
            p.Wide = crown.x;
            p.High = crown.y;
            p.Lift = middle - top[0].y;
            p.Flare = 0;
            for (int k = 1; k <= Copies; k++)
            {
                float grown = Step(Comes(k), Comes(k) + Grows, t);
                ref LawPlant q = ref Plants[k];
                q.Stand(foot[k], foot[k] + (top[k] - foot[k]) * grown, 0.036f * Mathf.Lerp(0.5f, 1, grown), 0.022f * Mathf.Lerp(0.5f, 1, grown));
                q.There = Step(0, 0.08f, grown);
                q.Light = 1;
                q.Works = made;
                q.Sap = 0.10f * grown;
                q.Wide = (Tall ? 0.17f : 0.24f) * Mathf.Lerp(0.3f, 1, grown);
                q.High = 0.30f * Mathf.Lerp(0.3f, 1, grown);
                q.Lift = 0.02f;
                q.Leaf = 1;
            }

            Lamp = new Vector4(0, Mathf.Lerp(0.15f, middle, left), -0.12f, 0.95f);
            Glows[0] = new LawGlow { At = new Vector3(0, middle + 0.1f, 0.35f), Radius = 1.0f, Light = 0.11f * left, Is = LawInk.Gold };
            Glows[1] = new LawGlow { At = new Vector3(0, 0.12f, 0.30f), Radius = 1.05f, Light = 0.10f * (1 - left), Is = LawInk.Gold };

            Vector3 over = new Vector3(0, middle + crown.y + 0.16f, 0);
            Words[0] = new LawWord { Text = Price(makers), At = over, Shown = 1, Large = true };
            Words[1] = new LawWord { Text = makers == 0 && t >= Opens ? "the patent ends" : Who[makers], At = over, Shown = 1, Quiet = true };
            if (Tall) Words[2] = new LawWord { Text = "one plate of gold is one dollar", At = Below, Shown = 1, Quiet = true };
        }

        static readonly string[] Who = { "one maker of a medicine", "one copies it", "two copy it", null, "four copy it", null, "six copy it" };
        readonly string[] prices = new string[Copies + 1];

        string Price(int makers) => prices[makers] ?? (prices[makers] = Money(100 * Read(price, makers)));
    }
}
