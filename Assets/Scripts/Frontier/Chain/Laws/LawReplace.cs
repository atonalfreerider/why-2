using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The better way takes the stream: a river of light falls on the crown of the old way. It swings over to a seedling beside it,
    /// slowly, then all at once, then slowly, as fast as it was counted; one crown goes bare while the other fills. Three cases, one
    /// after the other: horse to motor, steam to diesel, film to digital.
    /// </summary>
    sealed class ReplacePlay : LawPlay
    {
        const int Leaves = 110, Arms = 5;
        const float From = 0.07f, To = 0.88f;

        public override float Seconds => 9;
        public override float Best => 0.52f;
        public override string Light => swap.stream;

        LawFacts.Swap swap;
        Vector3 old, fresh;
        Vector2 crown;
        float aside, top;
        string[] years;

        /// <summary>The moment at which the new way had this part.</summary>
        float When(float part)
        {
            float[][] p = swap.points;
            for (int i = 1; i < p.Length; i++)
            {
                if (p[i][1] >= part) return Mathf.Lerp(From, To, Mathf.InverseLerp(p[0][0], p[p.Length - 1][0], Mathf.Lerp(p[i - 1][0], p[i][0], Mathf.InverseLerp(p[i - 1][1], p[i][1], part))));
            }

            return 9;
        }

        protected override void Build()
        {
            swap = Facts.swaps[Round % Facts.swaps.Length];
            old = new Vector3(swap.worksOld[0], swap.worksOld[1], swap.worksOld[2]);
            fresh = new Vector3(swap.worksNew[0], swap.worksNew[1], swap.worksNew[2]);
            float leaf = Tall ? 0.146f : 0.150f, first = swap.points[0][1];
            crown = Size(Leaves, leaf);
            aside = Tall ? 0.66f : 1.02f;
            top = H * (Tall ? 0.36f : 0.44f);
            PlantCount = 2;
            Crown(0, Leaves, 0, leaf, old, (k, b) =>
            {
                float at = When((k + 0.5f) / Leaves);
                if (at > 1) return b;
                b.Loose = (k + 0.5f) / Leaves <= first ? -0.5f + 0.3f * Rand() : at + Rand(-0.015f, 0.015f);
                b.Lands = b.Loose + Rand(0.09f, 0.14f);
                b.To = Heap(-aside, -0.02f, Tall ? 0.55f : 0.75f, 0.10f);
                return b;
            });
            Crown(1, Leaves, 0, leaf, fresh, (k, b) =>
            {
                float part = (Leaves - k - 0.5f) / Leaves;
                b.Opens = part <= first ? -1 : When(part);
                return b;
            });
            int from = (int)swap.points[0][0], many = (int)swap.points[swap.points.Length - 1][0] - from + 1;
            years = new string[many];
            for (int i = 0; i < many; i++) years[i] = (from + i).ToString(CultureInfo.InvariantCulture);
        }

        public override void At(float t)
        {
            float x = Mathf.Clamp01((t - From) / (To - From)), year = Mathf.Lerp(swap.points[0][0], swap.points[swap.points.Length - 1][0], x), part = Read(swap.points, year);
            float size = Mathf.Lerp(0.42f, 1, Mathf.Sqrt(part)), y0 = top + 0.70f * crown.y, tall = top * Mathf.Lerp(0.42f, 1, Mathf.Pow(part, 0.7f));
            ref LawPlant p = ref Plants[0];
            p.Stand(new Vector3(-aside, 0, 0.05f), new Vector3(-aside + 0.03f, top, 0), 0.085f, 0.055f);
            p.There = p.Leaf = 1;
            p.Works = old;
            p.Light = 1 - 0.45f * part;
            p.Dry = 0.85f * Step(0.55f, 1, part);
            p.Sap = 0.95f * (1 - part);
            p.Wide = crown.x;
            p.High = crown.y;
            p.Lift = 0.70f * crown.y;
            ref LawPlant q = ref Plants[1];
            q.Stand(new Vector3(aside, 0, 0.05f), new Vector3(aside - 0.03f, tall, 0), 0.085f * size, 0.055f * size);
            q.There = q.Light = 1;
            q.Leaf = Mathf.Lerp(0.8f, 1, part);
            q.Works = fresh;
            q.Sap = 0.95f * part;
            q.Wide = crown.x * size;
            q.High = crown.y * size;
            q.Lift = 0.70f * q.High;

            // one river that parts in two arms, as broad as what each of them is bought for
            FallCount = 2 * Arms;
            float y1 = tall + q.Lift;
            for (int k = 0; k < Arms; k++)
            {
                float o = k / (Arms - 1f) * 2 - 1;
                Vector3 from = new Vector3(0.10f * o, H + (Tall ? -0.36f : 0.20f), 0.05f * o);
                Falls[2 * k] = Arm(from, new Vector3(-aside + 0.55f * crown.x * o * (1 - 0.6f * part), y0 + 0.62f * crown.y, 0), 1 - part);
                Falls[2 * k + 1] = Arm(from, new Vector3(aside + 0.55f * q.Wide * o, y1 + 0.62f * q.High, 0), part);
            }

            Lamp = new Vector4(Mathf.Lerp(-aside, aside, part), Mathf.Lerp(y0, y1, part) + 0.9f * crown.y, -0.25f, 0.85f);
            Glows[0] = new LawGlow { At = new Vector3(-aside, y0 + 0.75f * crown.y, 0.3f), Radius = 0.62f, Light = 0.10f * (1 - part), Is = LawInk.Gold };
            Glows[1] = new LawGlow { At = new Vector3(aside, y1 + 0.75f * q.High, 0.3f), Radius = 0.62f, Light = 0.10f * part, Is = LawInk.Gold };
            Glows[2] = new LawGlow { At = new Vector3(0, H + (Tall ? -0.34f : 0.22f), 0.2f), Radius = Tall ? 0.36f : 0.45f, Light = 0.07f, Is = LawInk.Gold };
            Words[0] = new LawWord { Text = years[Mathf.Clamp(Mathf.FloorToInt(year - swap.points[0][0] + 0.001f), 0, years.Length - 1)], At = Below, Shown = 1, Large = true };
            if (Tall) Words[1] = new LawWord { Text = swap.stream, At = Below, Shown = 1, Quiet = true };
            Words[2] = new LawWord { Text = swap.old, At = new Vector3(-aside, -0.12f, -0.24f), Shown = 1 };
            Words[3] = new LawWord { Text = swap.@new, At = new Vector3(aside, -0.12f, -0.24f), Shown = 1 };
        }

        static LawFall Arm(Vector3 from, Vector3 to, float part) => new LawFall
        {
            From = from, To = to, Bow = new Vector3(0, 0.10f, 0), Wide0 = 0.06f, Wide1 = 0.06f + 0.13f * part, Is = LawInk.Gold, Amount = 0.95f * part, Speed = 0.50f, Long = 0.10f, Broad = 1.5f
        };
    }
}
