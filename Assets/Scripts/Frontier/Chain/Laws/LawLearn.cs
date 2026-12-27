using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Every doubling makes it cheaper. On one side all the solar panels ever made: a tree in which every bunch of leaves puts out one
    /// more each time as many again have been made. On the other side what a watt of them costs: gold round a small shoot, a leaf for
    /// every cent. With each doubling the wind takes as much of the gold as the price has fallen.
    /// </summary>
    sealed class LearnPlay : LawPlay
    {
        const int Each = 5;
        const float From = 0.07f, To = 0.83f, Out = 0.045f;
        const int Tree = 0, Shoot = 1, Gold = 2;

        public override float Seconds => 10;
        public override float Best => 0.915f;
        public override string Light => "One plate of gold is one cent";

        /// <summary>One doubling: the year by whose end it was complete, what a watt cost in that year, in cents, and how often as many had been made as at first.</summary>
        struct Beat
        {
            public int Year, Cents, Times;
            public float At;
            public string Says, Price, Made;
        }

        Beat[] beats;
        string before;
        Vector3 works;
        Vector2 crown;
        float stem, heapX, treeX, heapWide, heapHigh;

        protected override void Build()
        {
            works = Works(Facts.Of("sun-and-wind"));
            Read();
            crown = Tall ? new Vector2(0.76f, 0.70f) : new Vector2(0.86f, 0.60f);
            stem = Tall ? 0.80f : 0.62f;
            treeX = Tall ? 0.42f : 0.86f;
            heapX = Tall ? -0.80f : -1.16f;
            heapWide = Tall ? 0.44f : 0.64f;
            heapHigh = Tall ? 0.48f : 0.44f;
            PlantCount = 3;
            Grow(beats[beats.Length - 1].Times);
            Pile();
            // the watt itself is always the same
            Seedling(Shoot, 3, Tall ? 0.150f : 0.160f, LawInk.Matter);
        }

        void Read()
        {
            float[][] made = Facts.learn.made, price = Facts.learn.price;
            List<Beat> all = new List<Beat>();
            int first = (int)made[0][0], last = (int)made[made.Length - 1][0], times = 1;
            for (int i = 0; i < made.Length; i++)
            {
                float ratio = made[i][1] / made[0][1];
                bool end = i == made.Length - 1;
                if (ratio < times && !end) continue;
                Beat b = new Beat { Year = (int)made[i][0], Cents = Mathf.RoundToInt(100 * price[i][1]), Times = end ? Mathf.RoundToInt(ratio) : times };
                b.At = i == 0 ? -1 : Mathf.Lerp(From, To, Mathf.InverseLerp(first, last, b.Year));
                b.Says = b.Year.ToString(CultureInfo.InvariantCulture);
                b.Price = b.Cents >= 100 ? "$" + (0.01f * b.Cents).ToString("0.00", CultureInfo.InvariantCulture) : b.Cents.ToString(CultureInfo.InvariantCulture) + " cents";
                b.Made = b.Times == 1 ? "" : b.Times == 2 ? "twice as many" : b.Times.ToString(CultureInfo.InvariantCulture) + " times as many";
                all.Add(b);
                times *= 2;
            }

            beats = all.ToArray();
            before = "solar panels as in " + beats[0].Says;
        }

        /// <summary>The tree: bunches by their distance from the first, which is there from the beginning; and each that is there puts out one of the next.</summary>
        void Grow(int bunches)
        {
            float leaf = Tall ? 0.138f : 0.140f;
            Vector3 scale = new Vector3(crown.x, crown.y, 0.85f * crown.x), root = new Vector3(0, -1.02f, 0), first = new Vector3(0, -0.52f, 0);
            Vector3[] at = new Vector3[bunches];
            for (int i = 0; i < bunches; i++)
            {
                float far = -1;
                for (int c = 0; c < 60; c++)
                {
                    Vector3 p = Ball();
                    // a crown: nothing hangs far down at its sides
                    if (p.y < -0.30f - 0.70f * (1 - new Vector2(p.x, p.z).magnitude)) continue;
                    p *= 0.88f;
                    float near = 9;
                    for (int j = 0; j < i; j++) near = Mathf.Min(near, Vector3.Scale(at[j] - p, scale).sqrMagnitude);
                    if (near > far) (at[i], far) = (p, near);
                }
            }

            // it is a round head from the beginning, and grows to all sides
            int[] order = Order(bunches, i => Vector3.Scale(at[i] - first, scale).magnitude);
            Vector3[] place = new Vector3[bunches];
            float[] born = new float[bunches];
            int[] from = new int[bunches], after = new int[bunches];
            for (int k = 0; k < bunches; k++) place[k] = at[order[k]];
            place[0] = first;
            for (int b = 0, had = 0; b < beats.Length; b++)
            {
                int now = Mathf.Min(bunches, beats[b].Times);
                Match(place, had, now, from);
                for (int k = had; k < now; k++) born[k] = b == 0 ? -1 : beats[b].At + 0.030f * Rand();
                had = now;
            }

            // what hangs on a twig in the end makes it so thick
            for (int k = bunches - 1; k > 0; k--) after[from[k]] += after[k] + 1;
            Twigs.Add(new LawTwig { Plant = Tree, End = place[0], Thick = 0.95f, Thin = 0.80f, On = -1 });
            for (int k = 1; k < bunches; k++)
            {
                float thick = 0.90f * Mathf.Sqrt((after[k] + 1f) / bunches);
                Twigs.Add(new LawTwig { Plant = Tree, Start = place[from[k]], End = place[k], Thick = thick, Thin = 0.62f * thick, On = LawTwig.Own, Grows = born[k] });
            }

            Vector3[] leaves = new Vector3[Each * bunches], way = new Vector3[Each * bunches];
            for (int k = 0; k < bunches; k++)
            {
                float turn = Rand(0, 6.28f);
                // away from the first bunch, and up into the light
                Vector3 up = (Vector3.Scale(place[k] - first, scale) + new Vector3(0, 0.45f * crown.y, 0)).normalized;
                for (int j = 0; j < Each; j++)
                {
                    float a = turn + 6.2832f * (j + Rand(-0.2f, 0.2f)) / Each, wide = j == 0 ? 0.15f : 0.80f;
                    Vector3 side = Vector3.Cross(up, Mathf.Abs(up.y) < 0.9f ? Vector3.up : Vector3.right).normalized, back = Vector3.Cross(up, side);
                    Vector3 d = (up * Rand(0.55f, 0.85f) + (side * Mathf.Cos(a) + back * Mathf.Sin(a)) * wide).normalized;
                    way[Each * k + j] = d;
                    leaves[Each * k + j] = place[k] + new Vector3(d.x / scale.x, d.y / scale.y, d.z / scale.z) * (leaf * Rand(0.62f, 0.92f));
                }
            }

            float[] sun = Sun(leaves, scale, leaf);
            int[] low = Order(leaves.Length, i => leaves[i].y + 0.12f * Rand());
            LawInk[] ink = new LawInk[leaves.Length];
            for (int r = 0; r < low.Length; r++) ink[low[r]] = TierOf(works, (r + 0.5f) / low.Length);
            for (int i = 0; i < leaves.Length; i++)
            {
                int k = i / Each;
                Twigs.Add(new LawTwig { Plant = Tree, Start = place[k], End = leaves[i], Thick = 0.075f, Thin = 0.025f, On = LawTwig.Own, Grows = k == 0 ? -1 : born[k] + 0.020f });
                Blades.Add(new LawBlade
                {
                    // the inner ones were once the outermost: they are not left in the dark
                    Plant = Tree, At = leaves[i], Way = way[i], Sun = Mathf.Max(sun[i], 0.42f), High = leaves[i].y, Chance = Rand(), Is = ink[i], Turns = ink[i], When = 9, Opens = k == 0 ? -1 : born[k] + 0.030f + 0.012f * Rand(),
                    Loose = 2, Lands = 3, Into = -1, Long = leaf * Rand(0.88f, 1.12f)
                });
            }
        }

        /// <summary>Each of the bunches that are there gets one of the new ones, the nearest it can have.</summary>
        static void Match(Vector3[] place, int had, int now, int[] from)
        {
            if (had == 0) return;
            bool[] taken = new bool[had];
            for (int k = had; k < now; k++)
            {
                int best = -1;
                for (int j = 0; j < had; j++)
                {
                    if (!taken[j] && (best < 0 || (place[j] - place[k]).sqrMagnitude < (place[best] - place[k]).sqrMagnitude)) best = j;
                }

                from[k] = best;
                taken[best] = true;
            }

            // two that would do better the other way round change over
            for (int round = 0; round < 8; round++)
            {
                for (int a = had; a < now; a++)
                {
                    for (int b = a + 1; b < now; b++)
                    {
                        float is_ = (place[from[a]] - place[a]).sqrMagnitude + (place[from[b]] - place[b]).sqrMagnitude, other = (place[from[b]] - place[a]).sqrMagnitude + (place[from[a]] - place[b]).sqrMagnitude;
                        if (other < is_) (from[a], from[b]) = (from[b], from[a]);
                    }
                }
            }
        }

        /// <summary>The gold a watt costs: the uppermost and outermost of it goes first, withers in the wind and is gone soon after it has come down.</summary>
        void Pile()
        {
            int many = beats[0].Cents;
            float leaf = Tall ? 0.118f : 0.128f;
            Vector3[] at = new Vector3[many];
            for (int i = 0; i < many; i++)
            {
                float far = -1;
                for (int c = 0; c < 6; c++)
                {
                    float r = Mathf.Sqrt(Rand()), a = Rand(0, 6.28f), dome = heapHigh * Mathf.Pow(1 - r * r, 0.8f);
                    Vector3 p = new Vector3(heapWide * r * Mathf.Cos(a), 0.022f + dome * Mathf.Pow(Rand(), 0.55f), 0.45f * heapWide * r * Mathf.Sin(a));
                    float near = 9;
                    for (int j = 0; j < i; j++) near = Mathf.Min(near, (at[j] - p).sqrMagnitude);
                    if (near > far) (at[i], far) = (p, near);
                }
            }

            int[] order = Order(many, i => -(at[i].y / heapHigh + 0.75f * new Vector2(at[i].x, at[i].z).magnitude / heapWide + 0.12f * Rand()));
            for (int k = 0, b = 1; k < many; k++)
            {
                while (b < beats.Length && k >= many - beats[b].Cents) b++;
                int i = order[k];
                LawBlade leaf_ = new LawBlade
                {
                    Plant = Gold, At = at[i], Way = new Vector3(at[i].x, 0.6f, at[i].z - 0.1f).normalized, Sun = 0.55f + 0.45f * Mathf.Clamp01(at[i].y / heapHigh), High = 0.5f, Chance = Rand(), Is = LawInk.Gold, Turns = LawInk.Gold, When = 9,
                    Opens = -1, Loose = 2, Lands = 3, Into = -1, Long = leaf * Rand(0.86f, 1.14f), Shape = 4
                };
                if (b < beats.Length)
                {
                    leaf_.Loose = beats[b].At + Rand(0.004f, 0.060f);
                    leaf_.Lands = leaf_.Loose + Rand(0.055f, 0.085f);
                    leaf_.Ends = leaf_.Lands + Rand(0.01f, 0.06f);
                    leaf_.Turns = LawInk.Withered;
                    leaf_.When = Mathf.Lerp(leaf_.Loose, leaf_.Lands, Rand(0.55f, 0.95f));
                    leaf_.Into = Gold;
                    leaf_.Arc = Rand(0.20f, 0.42f);
                    float side = Rand() < 0.5f ? -1 : 1, away = heapWide * Rand(1.05f, 1.9f);
                    leaf_.To = new Vector3(side * away, 0.012f, Rand(-0.24f, 0.30f));
                    // nothing flies out of the picture, or on to the tree's foot
                    leaf_.To.x = Mathf.Clamp(leaf_.To.x, -1.02f * W - heapX, 0.5f * (heapX + treeX) + 0.1f - heapX);
                }

                Blades.Add(leaf_);
            }
        }

        public override void At(float t)
        {
            int now = 0;
            float grown = 0, gold = beats[0].Cents;
            for (int b = 1; b < beats.Length; b++)
            {
                if (t >= beats[b].At) now = b;
                float s = Step(beats[b].At, beats[b].At + 0.07f, t);
                grown += s * (Mathf.Log(beats[b].Times, 2) - Mathf.Log(beats[b - 1].Times, 2));
                gold -= s * (beats[b - 1].Cents - beats[b].Cents);
            }

            float all = Mathf.Log(beats[beats.Length - 1].Times, 2), part = Mathf.Pow(2, grown - all), up = grown / all, left = gold / beats[0].Cents, size = Mathf.Lerp(0.90f, 1, up);
            ref LawPlant p = ref Plants[Tree];
            // as thick as what hangs on it needs
            float thick = Mathf.Sqrt(part);
            p.Stand(new Vector3(treeX, 0, 0.05f), new Vector3(treeX, stem * Mathf.Lerp(0.50f, 1, up), 0), 0.100f * Mathf.Max(0.16f, thick), 0.062f * Mathf.Max(0.16f, thick));
            p.There = p.Light = 1;
            // while it is small nothing stands between its leaves and the light
            p.Leaf = Mathf.Lerp(1.15f, 1, up);
            p.Open = 1 - up;
            p.Works = works;
            p.Sap = 0.6f;
            p.Wide = crown.x * size;
            p.High = crown.y * size;
            p.Lift = 1.02f * p.High;

            ref LawPlant q = ref Plants[Shoot];
            q.Stand(new Vector3(heapX, 0, 0), new Vector3(heapX, heapHigh + 0.12f, -0.02f), 0.012f, 0.008f);
            q.There = q.Light = q.Leaf = 1;
            q.Works = works;
            q.Sap = 0.4f;
            q.Wide = q.High = 0.075f;
            q.Lift = 0.015f;

            // where the gold lies: a place without a stem
            ref LawPlant g = ref Plants[Gold];
            g.Foot = g.Bend = g.Top = new Vector3(heapX, 0, -0.03f);
            g.There = g.Light = g.Leaf = g.Wide = g.High = 1;

            Lamp = new Vector4(heapX, 0.35f, -0.25f, 0.95f * Mathf.Sqrt(left));
            Glows[0] = new LawGlow { At = new Vector3(heapX, 0.14f, 0.30f), Radius = 0.95f, Light = 0.12f * left, Is = LawInk.Gold };
            More = new Vector4(0.014f, 0, 1, 0);

            Beat is_ = beats[now];
            float high = p.Top.y + p.Lift + Mathf.Lerp(-0.20f, 1.0f, up) * p.High + 0.16f;
            Words[0] = new LawWord { Text = is_.Price, At = new Vector3(heapX, heapHigh + 0.44f, 0), Shown = 1, Large = true };
            Words[1] = new LawWord { Text = Tall ? "for a watt of\nsolar panel" : "for a watt of solar panel", At = Words[0].At, Shown = 1, Quiet = true };
            Words[2] = new LawWord { Text = is_.Made, At = new Vector3(treeX, high, 0), Shown = now > 0 ? 1 : 0, Large = true };
            Words[3] = new LawWord { Text = now > 0 ? before : "all the solar panels of " + is_.Says, At = Words[2].At, Shown = 1, Quiet = true };
            Words[4] = new LawWord { Text = is_.Says, At = Below, Shown = 1, Large = true };
            if (Tall) Words[5] = new LawWord { Text = "one plate of gold is one cent", At = Below, Shown = 1, Quiet = true };
        }
    }
}
