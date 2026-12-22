using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// When the ground moves, all move: a wood stands quiet, one of its trees in the deepest cup. The ground breaks open in the
    /// middle, waves run out from there, and everyone on it is thrown about. The leaves hold on for a year, as American factories did
    /// after the oil stop of 1973; then so many of a hundred fall as those lost, and grow again as long after.
    /// </summary>
    sealed class GroundPlay : LawPlay
    {
        const float Breaks = 0.12f, PerMonth = 0.0195f;
        const int Holds = 12, Lowest = 19, Back = 38;

        public override float Seconds => 9.5f;
        public override float Best => 0.158f;
        public override string Light => "A hundred leaves are all that factories made";

        struct Tree
        {
            public float X, Z, Tall, R0, R1;
            public int Leaves;
            public Vector3 Works;
            public Vector2 Crown;
        }

        Tree[] trees;
        int cup;
        static readonly float[] waves = { Breaks, Breaks + 0.10f, Breaks + 0.21f }, strong = { 1, 0.62f, 0.34f };

        static float When(float month) => Breaks + month * PerMonth;

        protected override void Build()
        {
            float leaf = Tall ? 0.118f : 0.122f, lost = 0.12f;
            Depth = 0.55f;
            string[] ids = Tall ? new[] { "farmland", "steel", "walmart", "tsmc" } : new[] { "farmland", "steel", "carmakers", "tsmc", "walmart", "medicines" };
            float[] x = Tall ? new[] { -0.93f, -0.42f, 0.91f, 0.42f } : new[] { -1.72f, -1.10f, -0.50f, 0.52f, 1.22f, 1.78f }, tall = Tall ? new[] { 0.62f, 1.10f, 0.74f, 1.12f } : new[] { 0.62f, 1.02f, 0.70f, 1.04f, 0.80f, 1.00f };
            int[] many = Tall ? new[] { 48, 72, 56, 90 } : new[] { 50, 74, 48, 92, 64, 46 };
            trees = new Tree[ids.Length];
            PlantCount = ids.Length;
            for (int i = 0; i < ids.Length; i++)
            {
                Tree tree = new Tree { X = x[i], Z = i % 2 == 0 ? 0.16f : -0.04f, Tall = tall[i], Leaves = many[i], Works = Works(Facts.Of(ids[i])), Crown = Size(many[i], leaf) };
                tree.R0 = 0.030f + 0.0006f * many[i];
                tree.R1 = 0.62f * tree.R0;
                trees[i] = tree;
                bool deep = ids[i] == "tsmc";
                if (deep) cup = i;
                int falls = Mathf.RoundToInt(lost * many[i]);
                Crown(i, many[i], 0, leaf, tree.Works, (k, b) =>
                {
                    if (k >= falls) return b;
                    // it holds on for a year and falls by the lowest month; another opens in its place by the month in which all was back
                    LawBlade again = b;
                    again.Opens = When(Mathf.Lerp(Lowest + 3, Back - 1, (k + Rand()) / falls));
                    Blades.Add(again);
                    b.Loose = When(Mathf.Lerp(Holds, Lowest - 0.6f, (k + Rand()) / falls));
                    b.Lands = b.Loose + Rand(0.08f, 0.13f);
                    b.To = new Vector3(tree.X + Rand(-0.34f, 0.34f), 0.012f, tree.Z + Rand(-0.20f, 0.06f));
                    b.Ends = Mathf.Lerp(b.Lands, When(Back), Rand(0.6f, 1));
                    return b;
                });
                if (deep) MoatCup(i, new[] { "know-how" }, 7, 1.06f * tree.Crown.x, 0.46f);
            }
        }

        public override void At(float t)
        {
            float open = Step(Breaks - 0.01f, Breaks + 0.03f, t) * (1 - Step(When(Lowest), When(Back) - 0.05f, t));
            int of = t >= waves[2] ? 2 : t >= waves[1] ? 1 : 0;
            float since = t - waves[of];
            Heave = since < 0 ? new Vector4(0, 0, 0, 1) : new Vector4(0, 21 * since, (Tall ? 0.24f : 0.30f) * strong[of] * Step(0, 0.012f, since) * (1 - Step(0.085f, 0.105f, since)), 0.30f);
            Rift = new Vector4(0, 0.085f * open, 0, 0);
            for (int i = 0; i < trees.Length; i++)
            {
                Tree tree = trees[i];
                float shake = 0;
                for (int k = 0; k <= of && since >= 0; k++)
                {
                    float late = t - waves[k] - Mathf.Abs(tree.X) / 21;
                    if (late > 0) shake += strong[k] * Mathf.Exp(-late / 0.05f) * Mathf.Sin(late * (150 - 45 * tree.Tall)) * Mathf.Sign(tree.X);
                }

                ref LawPlant p = ref Plants[i];
                p.Stand(new Vector3(tree.X, 0, tree.Z), new Vector3(tree.X + 0.02f * (i % 2 == 0 ? 1 : -1), tree.Tall, tree.Z), tree.R0, tree.R1);
                p.There = p.Leaf = 1;
                p.Light = 1 - 0.22f * open;
                p.Works = tree.Works;
                p.Sap = 0.55f - 0.30f * open;
                p.Shake = 0.34f * tree.Tall * shake;
                p.Wide = tree.Crown.x;
                p.High = tree.Crown.y;
                p.Lift = (i == cup ? 0.46f + 0.45f * tree.Crown.y : 0.72f * tree.Crown.y);
                p.Flare = i == cup ? Carries(1.06f * tree.Crown.x, tree.R1) : 0;
            }

            More = new Vector4(0.012f + 0.030f * Step(Breaks, Breaks + 0.05f, t) * (1 - Step(0.35f, 0.55f, t)), 0, 1, 0);
            Glows[0] = new LawGlow { At = new Vector3(0, -0.05f, -0.2f), Radius = 0.34f, Light = 0.13f * open, Is = LawInk.Matter };
            // earth is thrown up where it breaks
            float burst = since < 0 ? 0 : strong[of] * Step(0, 0.01f, since) * (1 - Step(0.03f, 0.09f, since));
            FallCount = 4;
            for (int k = 0; k < FallCount; k++)
            {
                float side = k % 2 == 0 ? -1 : 1, far = k < 2 ? 0.26f : 0.58f;
                Falls[k] = new LawFall
                {
                    From = new Vector3(0.03f * side, -0.05f, -0.2f), To = new Vector3(far * side, 0.01f, -0.2f), Bow = new Vector3(0, k < 2 ? 0.62f : 0.36f, 0), Wide0 = 0.03f, Wide1 = 0.30f, Is = LawInk.Matter, Amount = 0.42f * burst, Speed = 0.70f, Long = 0.012f, Broad = 1.7f
                };
            }

            int now = t >= When(Back) - 0.02f ? 4 : t >= When(Lowest) - 0.02f ? 3 : t >= When(Holds) - 0.02f ? 2 : t >= Breaks ? 1 : 0;
            Words[0] = new LawWord { Text = says[now], At = Below, Shown = 1, Large = true };
            ref LawPlant c = ref Plants[cup];
            Words[2] = new LawWord { Text = "the deepest moat too", At = new Vector3(c.Top.x + Leans(c), c.Top.y + c.Lift + c.High + 0.10f + Thrown(trees[cup].X), 0), Shown = Step(Breaks + 0.005f, Breaks + 0.03f, t) * (1 - Step(When(Lowest) - 0.08f, When(Lowest) - 0.03f, t)), Quiet = true };
            Words[1] = new LawWord { Text = what[now], At = Below, Shown = 1, Quiet = true };
        }

        static readonly string[] says = { "1973", "October 1973", "a year later", "19 months later", "38 months later" };
        static readonly string[] what = { "a quiet year", "oil gets four times as dear", "factories still make as much", "factories make 12 of 100 less", "back where they were" };
    }
}
