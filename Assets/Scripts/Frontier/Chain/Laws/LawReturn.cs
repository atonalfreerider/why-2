using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Give back what you get. Two lands: a leaf of what one makes goes over, and one comes back. Then one of them throws thorns, as many
    /// as its tariff is high, and as many come back, three times in nine days, and nothing else crosses any more. A month later both
    /// take them out on one and the same day, and the leaves go over and come back as before.
    /// </summary>
    sealed class ReturnPlay : LawPlay
    {
        const int Leaves = 105, Before = 9, After = 6;
        const float Flight = 0.062f, Crosses = 0.075f, Truce = 0.735f;

        /// <summary>When each of the three blows is struck: from the left, and from the right.</summary>
        static readonly float[] left = { 0.185f, 0.345f, 0.505f }, right = { 0.265f, 0.425f, 0.585f };

        public override float Seconds => 11;
        public override float Best => 0.675f;
        public override string Light => "One thorn is 10 cents of new tariff on a dollar of goods";

        Vector3 america, china;
        Vector2 crown;
        float aside, top, thorn;
        int[] thorns, stay;
        string[] days, does, mine, theirs;

        protected override void Build()
        {
            america = Facts.WorksOf("USA");
            china = Facts.WorksOf("CHN");
            float leaf = Tall ? 0.136f : 0.156f;
            crown = Size(Leaves, leaf);
            aside = Tall ? 0.72f : 1.18f;
            top = H * (Tall ? 0.41f : 0.45f);
            thorn = Tall ? 0.27f : 0.46f;
            thorns = new int[3];
            stay = new int[2];
            for (int k = 0; k < 3; k++) thorns[k] = Mathf.FloorToInt(0.1f * Facts.blows.Of(false, k) + 0.4f);
            for (int side = 0; side < 2; side++) stay[side] = Mathf.RoundToInt(0.1f * Facts.blows.Of(side == 1, 3));
            Say();
            PlantCount = 2;
            for (int side = 0; side < 2; side++)
            {
                int here = side;
                float s = side == 0 ? 1 : -1;
                Crown(side, Leaves, 0, leaf, side == 0 ? america : china, (k, b) =>
                {
                    // each blow costs a few leaves on the side that looks over
                    if (b.At.x * s < 0.2f || k > 63 || k % 3 != 0) return b;
                    float[] hits = here == 0 ? right : left;
                    b.Loose = hits[Mathf.Min(2, k / 21)] + Flight + Rand(0, 0.03f);
                    b.Lands = b.Loose + Rand(0.08f, 0.12f);
                    // each on a place of its own
                    int n = k / 3;
                    b.To = new Vector3(-s * aside + s * Mathf.Lerp(-0.42f, 0.62f, (n * 8 % 21 + Rand(0.2f, 0.8f)) / 21), 0.012f, Mathf.Lerp(-0.22f, 0.14f, (n * 5 % 7 + Rand()) / 7));
                    return b;
                });
                Goods(side, s, leaf);
                Thorns(side, s);
            }
        }

        /// <summary>What one land makes and the other wants: it leaves the one crown and opens in the other. For each that goes one comes.</summary>
        void Goods(int side, float s, float leaf)
        {
            Vector3 works = side == 0 ? america : china;
            for (int k = 0; k < Before + After; k++)
            {
                bool first = k < Before;
                float at = first ? Mathf.Lerp(0.015f, 0.105f, (k + 0.5f * side) / Before) : Mathf.Lerp(Truce + 0.055f, 0.905f, (k - Before + 0.5f * side) / After);
                Vector3 d = Ball().normalized, e = Ball().normalized;
                LawInk ink = TierOf(works, Rand());
                Blades.Add(new LawBlade
                {
                    Plant = side, At = new Vector3(s * (0.45f + 0.5f * Mathf.Abs(d.x)), 0.75f * d.y, 0.6f * d.z - 0.3f), Way = new Vector3(s, 0.5f, -0.3f).normalized, Sun = 0.95f, High = 0.5f, Chance = Rand(), Is = ink, Turns = ink, When = 9,
                    Opens = first ? -1 : at - 0.05f, Loose = at, Lands = at + Crosses, Into = 1 - side, To = new Vector3(-s * (0.20f + 0.65f * Mathf.Abs(e.x)), 0.70f * e.y, 0.6f * e.z - 0.35f), Arc = Rand(0.10f, 0.34f), Long = leaf * Rand(1.0f, 1.2f)
                });
            }
        }

        /// <summary>The thorns that fly over from a side, where they stick, and when they fall out.</summary>
        void Thorns(int side, float s)
        {
            for (int blow = 0, n = 0; blow < 3; blow++)
            {
                float at = (side == 0 ? left : right)[blow];
                for (; n < thorns[blow]; n++)
                {
                    // spread over the side of the crown that looks over, one place for each
                    float high = 0.80f * (((n * 5 + 2) % 12 + 0.5f) / 6 - 1), a = Rand(-0.7f, 0.7f);
                    Vector3 way = new Vector3(s, -0.10f - 0.30f * high, 0.12f * a).normalized;
                    Vector3 hit = new Vector3(-s * crown.x * (Mathf.Sqrt(Mathf.Max(0.15f, 1 - high * high)) * 0.95f + 0.10f), 0.70f * crown.y + high * crown.y, -0.30f + 0.15f * a);
                    bool stays = n < stay[1 - side];
                    LawBlade b = new LawBlade
                    {
                        Plant = side, At = new Vector3(s * crown.x * 0.75f, (0.70f + 0.6f * high) * crown.y, -0.25f + 0.15f * a), Way = way, Sun = 1, High = 0.7f, Chance = Rand(), Is = LawInk.Steel, Turns = LawInk.Steel, When = 9,
                        Opens = at - 0.045f, Loose = at + Rand(0, 0.020f), To = hit, Into = 1 - side, Long = thorn, Shape = 2, Arc = Rand(0.22f, 0.42f) * (Tall ? 0.5f : 1)
                    };
                    b.Lands = b.Loose + Flight;
                    float falls = Truce + 0.022f * Rand();
                    if (!stays) b.Ends = falls - 0.025f;
                    Blades.Add(b);
                    if (stays) continue;
                    Blades.Add(new LawBlade
                    {
                        Plant = 1 - side, At = hit, Way = way, Sun = 1, High = 0.7f, Chance = b.Chance, Is = LawInk.Steel, Turns = LawInk.Steel, When = 9, Opens = falls - 0.025f, Loose = falls, Lands = falls + 0.075f,
                        To = new Vector3(s * (aside - crown.x * Rand(0.9f, 1.4f)), 0.012f, Rand(-0.22f, 0.05f)), Into = -1, Long = thorn, Shape = 2, Arc = 0, Ends = falls + Rand(0.085f, 0.12f)
                    });
                }
            }
        }

        /// <summary>The day of each move and what it was; and how high the tariff of each side is after it.</summary>
        void Say()
        {
            LawFacts.Blows b = Facts.blows;
            days = new string[7];
            does = new[] { "a blow", "a blow back", "a harder blow", "as hard a blow back", "harder still", "and as hard back", "both take them back on the same day" };
            for (int k = 0; k < 3; k++) (days[2 * k], days[2 * k + 1]) = (b.Day(false, k), b.Day(true, k));
            days[6] = b.Day(false, 3);
            mine = new string[4];
            theirs = new string[4];
            for (int k = 0; k < 4; k++) (mine[k], theirs[k]) = (Of(b.Of(false, k)), Of(b.Of(true, k)));
        }

        /// <summary>On a phone the two stand close: in two lines each.</summary>
        string Of(int cents) => $"a tariff of {cents}{(Tall ? "\n" : " ")}cents on the dollar";

        public override void At(float t)
        {
            float jolt0 = 0, jolt1 = 0, flash0 = 0, flash1 = 0;
            int sent = 0, back = 0;
            for (int k = 0; k < 3; k++)
            {
                float a = t - left[k] - Flight, b = t - right[k] - Flight, hard = 0.6f + 0.2f * k;
                jolt1 += hard * Jolt(a);
                jolt0 -= hard * Jolt(b);
                flash1 += Flash(a);
                flash0 += Flash(b);
                if (t >= left[k]) sent = k + 1;
                if (t >= right[k]) back = k + 1;
            }

            bool over = t >= Truce;
            for (int side = 0; side < 2; side++)
            {
                float s = side == 0 ? -1 : 1;
                ref LawPlant p = ref Plants[side];
                p.Stand(new Vector3(s * aside, 0, 0.05f), new Vector3(s * (aside - 0.02f), top, 0), 0.090f, 0.058f);
                p.There = p.Light = p.Leaf = 1;
                p.Works = side == 0 ? america : china;
                p.Sap = 0.5f;
                p.Shake = 0.11f * (side == 0 ? jolt0 : jolt1);
                p.Wide = crown.x;
                p.High = crown.y;
                p.Lift = 0.70f * crown.y;
                Glows[side] = new LawGlow { At = new Vector3(s * (aside - 0.9f * crown.x), top + 0.7f * crown.y, -0.1f), Radius = 0.55f, Light = 0.20f * (side == 0 ? flash0 : flash1), Is = LawInk.Matter };
            }

            Lamp = new Vector4(0, H, -0.4f, 0);
            float name = top + (Tall ? 2.25f : 2.0f) * crown.y + (Tall ? 0.09f : 0);
            Words[0] = new LawWord { Text = "America", At = new Vector3(-aside, name, 0), Shown = 1, Large = true };
            Words[1] = new LawWord { Text = over ? mine[3] : sent == 0 ? Tall ? "sells\nto China" : "sells to China" : mine[sent - 1], At = Words[0].At, Shown = 1, Quiet = true };
            Words[2] = new LawWord { Text = "China", At = new Vector3(aside, name, 0), Shown = 1, Large = true };
            Words[3] = new LawWord { Text = over ? theirs[3] : back == 0 ? Tall ? "sells\nto America" : "sells to America" : theirs[back - 1], At = Words[2].At, Shown = 1, Quiet = true };
            int move = over ? 6 : back >= sent ? 2 * back - 1 : 2 * sent - 2;
            Words[4] = new LawWord { Text = move < 0 ? "for each that goes, one comes" : days[move], At = Below, Shown = 1, Large = move >= 0 };
            Words[5] = new LawWord { Text = move < 0 ? "" : does[move], At = Below, Shown = move < 0 ? 0 : 1, Quiet = true };
        }

        static float Jolt(float late) => late <= 0 ? 0 : Mathf.Exp(-late / 0.035f) * Mathf.Sin(late * 95);

        static float Flash(float late) => late <= -0.01f ? 0 : late < 0 ? 1 + late / 0.01f : Mathf.Exp(-late / 0.02f);
    }
}
