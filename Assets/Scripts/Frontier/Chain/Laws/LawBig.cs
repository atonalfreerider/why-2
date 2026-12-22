using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Big stays big. Money falls like light on the whole wood; a giant's crown catches nearly all of it, and under it it is dark. Of a
    /// hundred small firms so many wither as have in ten years, more of them in the shade than out of it; the giant stands.
    /// </summary>
    sealed class BigPlay : LawPlay
    {
        const int Small = 100, First = 24, Years = 10;
        const float From = 0.10f, To = 0.86f;

        public override float Seconds => 9.5f;
        public override float Best => 0.80f;
        public override string Light => "One small plant is one firm of a hundred";

        Vector3 works;
        Vector2 crown;
        float top, middle;
        float[][] small;
        Vector3[] foot, made;
        float[] tall, goes;

        static float When(float years) => Mathf.Lerp(From, To, years / Years);

        (string left, string after)[] says;

        protected override void Build()
        {
            works = Works(Facts.Of("walmart"));
            small = Facts.big.small;
            says = Count(small, Years, "100 small firms", "in the shade of a giant and in the light");
            float leaf = Tall ? 0.118f : 0.112f, flat = Tall ? 4.2f : 5.4f;
            int leaves = Tall ? 210 : 270;
            crown = Size(leaves, leaf, flat);
            top = H * (Tall ? 0.40f : 0.50f);
            middle = top + H * 0.17f;
            Depth = 0.62f;
            PlantCount = First + Small;
            Crown(0, leaves, 0, leaf, works, null, flat, 0.10f);
            foot = Meadow(Small, new Rect(-0.98f * W, -0.20f, 1.96f * W, 0.80f), p => new Vector2(p.x, 1.4f * (p.z - 0.05f)).magnitude > 0.24f);
            tall = new float[Small];
            goes = new float[Small];
            made = new Vector3[Small];
            float[] order = new float[Small];
            int[] who = new int[Small];
            for (int i = 0; i < Small; i++) (order[i], who[i]) = (Mathf.Abs(foot[i].x) / crown.x + Rand(-0.62f, 0.62f), i);
            System.Array.Sort(order, who);
            float ends = Read(small, 10);
            float[] turn = new float[Small];
            for (int r = 0; r < Small; r++) turn[r] = Rand();
            for (int r = 0; r < Small; r++)
            {
                // it goes hard with those in its shade, though not with all, and with some in the light; in an order of their own
                int i = who[r];
                bool dies = r + 0.5f < Small * (1 - ends);
                float years = dies ? Reaches(small, 1 - turn[r] * (1 - ends)) : 99;
                goes[i] = dies ? When(Early(Mathf.Min(years, Years), 0.30f)) : 9;
                tall[i] = Rand(0.18f, 0.32f) * (Tall ? 0.9f : 1);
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
            ref LawPlant p = ref Plants[0];
            p.Stand(new Vector3(0, 0, 0.05f), new Vector3(0, top, 0), 0.150f, 0.100f);
            p.There = p.Light = p.Leaf = 1;
            p.Works = works;
            p.Sap = 0.9f;
            p.Wide = crown.x;
            p.High = crown.y;
            p.Lift = middle - top;
            float shade = 0.62f * Step(0.02f, 0.14f, t);
            for (int i = 0; i < Small; i++)
            {
                ref LawPlant q = ref Plants[First + i];
                float dies = goes[i] > 1 ? 0 : Step(goes[i], goes[i] + 0.05f, t), under = Mathf.SmoothStep(1, 0, Mathf.Clamp01((Mathf.Abs(foot[i].x) / crown.x - 0.72f) / 0.34f));
                float grows = goes[i] > 1 ? 1 + 0.45f * Step(0.15f, 0.9f, t) * (1 - under) : 1;
                q.Stand(foot[i], foot[i] + new Vector3(0.10f * (i % 2 == 0 ? 1 : -1) * dies, tall[i] * grows * (1 - 0.62f * dies), 0), 0.0085f * grows, 0.0050f * grows);
                q.There = 1;
                q.Light = (1 - shade * under) * (1 - 0.62f * dies);
                q.Dry = dies;
                q.Works = made[i];
                q.Wide = q.High = 0.052f * grows;
                q.Lift = 0.012f;
                q.Leaf = grows;
            }

            // the same light over all: what falls on the crown stays there
            int columns = Tall ? 8 : 11;
            FallCount = columns;
            for (int k = 0; k < columns; k++)
            {
                // each runs over into the next, and the outermost thin out to the sides
                float x = Mathf.Lerp(-0.92f, 0.92f, k / (columns - 1f)) * W, broad = 1.84f * W / (columns - 1), on = Mathf.Abs(x) / crown.x;
                bool caught = on < 0.97f;
                float rim = caught ? middle + crown.y * Mathf.Sqrt(Mathf.Max(0, 1 - on * on)) * 0.75f : 0.02f;
                Falls[k] = new LawFall
                {
                    From = new Vector3(x, H + 0.22f, 0.05f), To = new Vector3(x, rim, 0.05f), Wide0 = broad, Wide1 = broad, Is = LawInk.Gold, Amount = caught ? 0.42f : 0.30f, Speed = caught ? 0.80f : 0.36f,
                    Long = caught ? 0.13f : 0.055f, Broad = 1.25f, Dawn = caught ? 0.40f : 0.16f
                };
            }

            More = new Vector4(0.010f, 0, 1.04f * crown.x, 0.9f * Step(0.02f, 0.14f, t));
            Lamp = new Vector4(0, middle + 1.0f, -0.35f, 1.15f);
            Glows[0] = new LawGlow { At = new Vector3(0, middle + 0.35f, 0.3f), Radius = 1.25f, Light = 0.050f, Is = LawInk.Gold };
            Words[0] = new LawWord { Text = "Walmart", At = new Vector3(0, middle + 1.25f * crown.y + 0.03f, 0), Shown = 1, Large = true };
            int year = Mathf.Clamp(Mathf.FloorToInt((t - From) / (To - From) * Years + 0.05f), 0, Years);
            Words[1] = new LawWord { Text = says[year].left, At = Below, Shown = 1, Large = true };
            Words[2] = new LawWord { Text = says[year].after, At = Below, Shown = 1, Quiet = true };
        }
    }
}
