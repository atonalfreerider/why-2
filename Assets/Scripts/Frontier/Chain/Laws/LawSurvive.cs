using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Spend more than comes in, and you die. In a wood of a hundred firms that lose money stands OpenAI. More runs out at its foot
    /// than customers bring, a thin trickle; gold from those who own makes up for it. Round it so many of the small ones wither as
    /// have in five years; then the gold thins, and leaf after leaf comes loose there too.
    /// </summary>
    sealed class SurvivePlay : LawPlay
    {
        const int Small = 100, First = 24, Leaves = 110, Out = 7;
        const float From = 0.07f, To = 0.80f, Thins = 0.50f, Dry = 0.60f;

        public override float Seconds => 10;
        public override float Best => 0.66f;
        public override string Light => "One small plant is one firm of a hundred";

        Vector3 works;
        Vector2 crown;
        float top;
        float[][] left;
        Vector3[] foot;
        float[] tall, goes;
        Vector3[] made;

        /// <summary>How far to the side and how deep what is spent seeps away into the ground.</summary>
        static readonly Vector2[] ends = { new Vector2(-1, -0.20f), new Vector2(-0.60f, -0.25f), new Vector2(-0.24f, -0.28f), new Vector2(0.09f, -0.28f), new Vector2(0.38f, -0.27f), new Vector2(0.72f, -0.24f), new Vector2(1, -0.18f) };

        static float When(float years) => Mathf.Lerp(From, To, years / Years);

        const int Years = 5;
        (string left, string after)[] says;

        protected override void Build()
        {
            works = Works(Facts.Of("openai"));
            left = Facts.cash.lose;
            says = Count(left, Years, "100 firms", "that lose money year after year");
            float leaf = Tall ? 0.135f : 0.130f;
            crown = Size(Leaves, leaf);
            top = H * (Tall ? 0.40f : 0.47f);
            Depth = 0.62f;
            PlantCount = First + Small;
            int stays = 5;
            Crown(0, Leaves, 0, leaf, works, (k, b) =>
            {
                if (k >= Leaves - stays) return b;
                b.Loose = Mathf.Lerp(Thins + 0.05f, 0.885f, Mathf.Pow((k + Rand()) / (Leaves - stays), 0.85f));
                b.Lands = b.Loose + Rand(0.08f, 0.13f);
                b.To = Heap(0, 0, 0.62f, 0.10f);
                return b;
            });

            foot = Meadow(Small, new Rect(-0.90f * W, -0.20f, 1.80f * W, 0.80f), p => new Vector2(p.x, 1.6f * (p.z + 0.02f)).magnitude > 0.17f);
            tall = new float[Small];
            goes = new float[Small];
            made = new Vector3[Small];
            float[] order = new float[Small];
            int[] who = new int[Small];
            for (int i = 0; i < Small; i++) (order[i], who[i]) = (Rand(), i);
            System.Array.Sort(order, who);
            for (int r = 0; r < Small; r++)
            {
                // the one of rank r goes when so many are left
                int i = who[r];
                float years = Reaches(left, 1 - (r + 0.5f) / Small);
                goes[i] = years <= Years ? When(Early(years, 0.55f)) : 9;
                tall[i] = Rand(0.20f, 0.34f) * (Tall ? 0.9f : 1);
                LawInk ink = (LawInk)Chance.Next(3);
                made[i] = new Vector3(ink == LawInk.Matter ? 1 : 0, ink == LawInk.Life ? 1 : 0, ink == LawInk.Mind ? 1 : 0);
                Vector3 f = foot[i];
                Seedling(First + i, 4, 0.088f, ink, (k, b) =>
                {
                    if (goes[i] > 1) return b;
                    b.Loose = goes[i] + 0.012f * k;
                    b.Lands = b.Loose + Rand(0.05f, 0.08f);
                    b.To = f + new Vector3(Rand(-0.10f, 0.10f), 0.012f, Rand(-0.05f, 0.05f));
                    b.Ends = b.Lands + Rand(0.05f, 0.12f);
                    return b;
                });
            }
        }

        public override void At(float t)
        {
            float gold = 1 - Step(Thins, Dry, t), gone = Step(Dry, 0.90f, t), y = top + crown.y * 0.72f;
            ref LawPlant p = ref Plants[0];
            p.Stand(Vector3.zero, new Vector3(0, top, 0), 0.088f, 0.052f);
            p.There = p.Leaf = 1;
            p.Works = works;
            p.Light = 1 - 0.55f * gone;
            p.Dry = 0.75f * Step(0.72f, 0.92f, t);
            p.Sap = 1 - Step(0.72f, 0.92f, t);
            p.Wide = crown.x;
            p.High = crown.y;
            p.Lift = crown.y * 0.72f;
            for (int i = 0; i < Small; i++)
            {
                ref LawPlant q = ref Plants[First + i];
                float dies = goes[i] > 1 ? 0 : Step(goes[i], goes[i] + 0.05f, t);
                Vector3 lean = new Vector3(0.10f * (i % 2 == 0 ? 1 : -1) * dies, 0, 0);
                q.Stand(foot[i], foot[i] + new Vector3(0, tall[i] * (1 - 0.62f * dies), 0) + lean, 0.0085f, 0.0050f);
                q.There = 1;
                q.Light = 1 - 0.72f * dies;
                q.Dry = dies;
                q.Works = made[i];
                q.Wide = q.High = 0.052f;
                q.Lift = 0.012f;
                q.Leaf = 1;
            }

            // what comes in: from customers, and new money from those who own; and what runs out
            FallCount = 4 + Out;
            // two alike make one that is twice as dense: its heart; the third is broad and thin
            Falls[0] = Falls[1] = new LawFall { From = new Vector3(0, H + 0.25f, 0), To = new Vector3(0, y + 0.45f * crown.y, 0), Wide0 = 0.10f, Wide1 = 0.20f, Is = LawInk.Gold, Amount = 0.55f * gold, Speed = 0.62f, Long = 0.16f, Broad = 1.5f, Dawn = 0.55f };
            Falls[2] = Falls[1];
            Falls[2].Wide0 = 0.24f;
            Falls[2].Wide1 = 0.72f * crown.x;
            Falls[2].Amount = 0.80f * gold;
            // what customers pay goes on coming, a thin trickle
            Falls[3] = new LawFall { From = new Vector3(0, H + 0.25f, 0), To = new Vector3(0, y + 0.55f * crown.y, 0), Wide0 = 0.035f, Wide1 = 0.06f, Is = LawInk.Gold, Amount = 0.20f * (1 - 0.6f * gone), Speed = 0.55f, Long = 0.10f, Broad = 1.35f, Dawn = 0.40f };
            // it goes on being spent until nothing is left
            float spends = 1 - Step(0.78f, 0.92f, t);
            for (int k = 0; k < Out; k++)
            {
                Vector2 end = ends[k];
                Falls[4 + k] = new LawFall
                {
                    From = new Vector3(0.12f * end.x, 0.05f, -0.23f), To = new Vector3((Tall ? 0.66f : 0.86f) * end.x, end.y, -0.27f), Bow = new Vector3(-0.05f * end.x, -0.045f, 0), Wide0 = 0.03f, Wide1 = 0.12f, Is = LawInk.Gold, Amount = 0.80f * spends, Speed = 0.34f,
                    Long = 0.05f, Broad = 1.3f
                };
            }

            Lamp = new Vector4(0, y + 0.8f * crown.y, -0.2f, 0.75f * gold);
            Glows[0] = new LawGlow { At = new Vector3(0, y + 0.75f * crown.y, 0.35f), Radius = 0.75f, Light = 0.12f * gold, Is = LawInk.Gold };
            Glows[1] = new LawGlow { At = new Vector3(0, -0.05f, -0.30f), Radius = 0.55f, Light = 0.10f * spends, Is = LawInk.Gold };

            Words[0] = new LawWord { Text = "OpenAI", At = new Vector3(-crown.x - 0.10f, y + 0.10f, 0), Side = -1, Shown = 1, Large = true };
            Words[1] = new LawWord { Text = t < Thins ? "lives on new money" : Tall ? "if the new\nmoney stopped" : "if the new money stopped", At = Words[0].At, Side = -1, Shown = t < Thins ? 1 - Step(Thins - 0.03f, Thins, t) : Step(Thins, Thins + 0.03f, t), Quiet = true };
            int year = Mathf.Clamp(Mathf.FloorToInt((t - From) / (To - From) * Years + 0.03f), 0, Years);
            Words[2] = new LawWord { Text = says[year].left, At = Below, Shown = 1, Large = true };
            Words[3] = new LawWord { Text = says[year].after, At = Below, Shown = 1, Quiet = true };
        }
    }
}
