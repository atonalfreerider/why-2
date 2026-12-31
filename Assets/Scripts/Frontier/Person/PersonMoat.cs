using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What keeps others from somebody's place: the rings of a moat (<see cref="MoatRings"/>, as round a crown of the Tree), lying level
    /// round their neck, one ring for each year a rival would need, in the colours of what the protection is made of, the strongest nearest.
    /// Where anyone could step in there is no ring. Somebody else is outside them.
    /// </summary>
    public sealed class PersonMoat
    {
        internal const int MostYears = 24;

        const int Panels = 12;

        /// <summary>Of a grown one, metres: how far from the middle of the neck the first ring begins, and how far the last may reach beyond it.</summary>
        const float Inner = 0.235f, Reach = 0.40f;

        /// <summary>Under the chin, in the middle of the neck (a place of the head's shape, metres of a real head).</summary>
        static readonly Vector3 Neck = new Vector3(0, -0.024f, -0.012f);

        /// <summary>The turn of a ring that faces the viewer (0 to the right of the one, pi/2 ahead of them).</summary>
        const float Toward = 0.62f;

        readonly MoatRings rings;
        readonly float[] rows = new float[2], outer = new float[2];
        readonly Vector3[] middle = new Vector3[2];
        readonly ChainField.Moat[] of = new ChainField.Moat[2];
        readonly int[] code = new int[2];
        readonly float[] bite = new float[2];
        readonly Color[] rim = { GraphStyle.Humans, GraphStyle.Humans };

        /// <summary>What a kind of protection is made of, in the colours of the whole app: what wears it shines back in it (PersonSkyLayer).</summary>
        static Color Made(string kind)
        {
            switch (kind)
            {
                case "know-how":
                case "learning": return GraphStyle.Humans;
                case "scale":
                case "place": return GraphStyle.Matter;
                case "leaving":
                case "crowd": return GraphStyle.Life;
                case "licence": return new Color(0.46f, 0.60f, 0.80f);
                case "money": return FrontierLaw.Capital * 0.85f;
                default: return new Color(0.84f, 0.86f, 0.94f);
            }
        }

        public PersonMoat(Transform stage)
        {
            rings = new MoatRings(stage, "PersonRings", Panels, 2 * (MostYears + 1), 2940);
            // the rings of the Tree fade with the Tree; these are round somebody who stands before it
            MeshRenderer r = stage.Find("PersonRings").GetComponent<MeshRenderer>();
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            r.GetPropertyBlock(block);
            block.SetFloat("_ChAway", 0);
            block.SetFloat("_ChBack", 0);
            r.SetPropertyBlock(block);
        }

        /// <summary>Whether something keeps others out there.</summary>
        public bool Stands(int who) => rows[who] > 0.3f;

        /// <summary>The outer edge of the outermost ring, toward the viewer.</summary>
        public Vector3 Rim(int who) => middle[who] + outer[who] * new Vector3(Mathf.Cos(Toward), 0, Mathf.Sin(Toward));

        /// <summary>The middle of the rings and how far they reach, metres of the stage.</summary>
        public float Outer(int who, out Vector3 at)
        {
            at = middle[who];
            return outer[who];
        }

        /// <summary>The colour of the strongest protection.</summary>
        public Color Strongest(int who) => rim[who];

        /// <summary>Clears all moat rings immediately (used when CleanMode strips peripheral clutter).</summary>
        public void Clear()
        {
            rings.Clear();
            rings.Draw();
        }

        /// <summary>As many rings as the years are said (<see cref="ChainMoatWords.Rows"/>).</summary>
        static float RowsOf(float years) => years < 0.9f ? 0.5f : years < 1.35f ? 1 : years < 1.75f ? 1.5f : Mathf.Min(MostYears, Mathf.Round(years));

        public void Tick(PersonCast cast, float dt)
        {
            float clock = FlowClock.Wrapped;
            rings.Clear();
            for (int who = 0; who < 2; who++)
            {
                PersonCast.One o = cast.Two[who];
                PersonSelf s = o.Self;
                bool has = s != null && s.MoatIs != "none";
                float want = has ? RowsOf(s.MoatYears) : 0;
                rows[who] = Mathf.Abs(want - rows[who]) < 0.02f ? want : Mathf.Lerp(rows[who], want, 1 - Mathf.Exp(-4 * dt));
                if (s != null && of[who] != s.Work.Moat) Colour(who, s.Work.Moat);
                if (s == null) continue;
                middle[who] = o.Up.Of(Neck);
                float size = o.Up.Size;
                // ring after ring is laid as they come
                float there = o.There * PersonRoot.Came(2.8f, 3.8f);
                if (rows[who] < 0.05f || there <= 0.001f)
                {
                    outer[who] = Inner * size;
                    continue;
                }

                int all = MoatRings.Rings(rows[who]);
                float step = Mathf.Min(0.090f, Reach / all) * size;
                MoatRings.Shape shape = new MoatRings.Shape
                {
                    Middle = middle[who], Inner = Inner * size, Step = step, Broad = 0.76f * step, Thick = 0.020f * size, Years = rows[who], Kinds = code[who],
                    Worn = bite[who], Side = Toward, Open = there, Seed = 1.3f + 0.7f * who,
                    Light = 1.8f * (1 - 0.65f * PersonRoot.Door(Lens.Attention)) * (1 - 0.45f * Mathf.SmoothStep(0, 1, o.Asleep)) * PersonRoot.Ground * PersonRoot.Show.x,
                    // a light runs over them from the outermost inward, and then a rest
                    Count = all - 1 - Mathf.Repeat(clock * 2.2f + 2 * who, all + 6)
                };
                outer[who] = MoatRings.Outer(shape);
                rings.Add(shape);
            }

            rings.Draw();
        }

        /// <summary>What the rings are made of, and how much of the outermost is gone where it is worn, as on the Tree.</summary>
        void Colour(int who, ChainField.Moat m)
        {
            of[who] = m;
            // whoever pulls the rings on where nothing protects gets there by learning
            string[] kinds = m.kinds.Length > 0 ? m.kinds : new[] { "know-how" };
            code[who] = ChainMoatWords.Code(kinds);
            bite[who] = MoatRings.Bite(m);
            rim[who] = Made(kinds[0]);
        }
    }
}
