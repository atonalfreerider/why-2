using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// What keeps others from somebody's place, worn on the body: the same rows of scales as round a thing on the Tree (<see cref="MoatCup"/>,
    /// ChMoatScale.shader), round each forearm from the wrist toward the elbow, one row for each year a newcomer would need, in the colours of
    /// what the protection is made of, the strongest at the elbow where the rim of a cup would be, and worn as a cup is. The light that runs
    /// down the arm passes under them from row to row and comes out in the palm. Where anyone could step in the arms are bare.
    /// </summary>
    public sealed class PersonMoat
    {
        const int MostYears = 15;

        /// <summary>How high one row is, metres, the same for everybody, unless so many would not go on an arm.</summary>
        const float Row = 0.048f;

        /// <summary>Half the breadth at the wrist and at the far end: clear of the arm and of its plates that stand off.</summary>
        const float Near = 0.064f, Far = 0.078f, OwnNear = 0.040f, OwnFar = 0.055f;

        sealed class Arm
        {
            public Transform Stands;
            public MoatCup Cup;
            public Vector3 Rim;
            public float Breadth = Near;
        }

        readonly Arm[] arms = new Arm[4];
        readonly float[] rows = new float[2];
        readonly ChainField.Moat[] of = new ChainField.Moat[2];
        readonly int[] code = new int[2];
        readonly float[] bite = new float[2];
        readonly Color[] rim = { GraphStyle.Humans, GraphStyle.Humans };

        /// <summary>From about where the cameras look: the side of an arm that is lit and worn is turned there, and stays so while they move.</summary>
        static readonly Vector3 Seen = new Vector3(0.62f, 0.40f, -0.68f), SeenClose = new Vector3(-0.15f, 0.80f, -0.58f);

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
            for (int i = 0; i < arms.Length; i++)
            {
                GameObject go = new GameObject("Armour");
                go.transform.SetParent(stage, false);
                arms[i] = new Arm { Stands = go.transform, Cup = new MoatCup(go.transform, "Armour") };
            }
        }

        /// <summary>Whether something keeps others out there.</summary>
        public bool Stands(int who) => rows[who] > 0.3f;

        /// <summary>The wrist end of the scales at the left arm (0) or the right one (1), and half their breadth there, metres.</summary>
        public Vector3 Rim(int who, int hand) => arms[2 * who + hand].Rim;

        public float Breadth(int who, int hand) => arms[2 * who + hand].Breadth;

        /// <summary>The colour of the strongest protection.</summary>
        public Color Strongest(int who) => rim[who];

        /// <summary>As many rows as the years are said (<see cref="ChainMoatWords.Rows"/>).</summary>
        static float RowsOf(float years) => years < 0.9f ? 0.5f : years < 1.35f ? 1 : years < 1.75f ? 1.5f : Mathf.Min(MostYears, Mathf.Round(years));

        public void Tick(PersonCast cast, float dt)
        {
            float clock = FlowClock.Wrapped;
            for (int who = 0; who < 2; who++)
            {
                PersonCast.One o = cast.Two[who];
                PersonSelf s = o.Self;
                bool has = s != null && s.MoatIs != "none" && s.Work.id != "giant-founder";
                float want = has ? RowsOf(s.MoatYears) : 0;
                rows[who] = Mathf.Abs(want - rows[who]) < 0.02f ? want : Mathf.Lerp(rows[who], want, 1 - Mathf.Exp(-4 * dt));
                if (s != null && of[who] != s.Work.Moat) Colour(who, s.Work.Moat);
                // row after row is laid as they come, and goes as they lie down to sleep
                float there = s == null ? 0 : o.There * PersonRoot.Came(2.8f, 3.8f) * (1 - Mathf.SmoothStep(0, 1, o.Asleep * 2));
                float shown = rows[who] * there, mine = who == 0 ? cast.Mine.On : 0;
                for (int h = 0; h < 2; h++)
                {
                    Arm a = arms[2 * who + h];
                    bool drawn = shown > 0.05f;
                    a.Cup.Shown = drawn;
                    if (!drawn) continue;
                    Vector3 wrist = o.Up.At(h == 0 ? PersonJoint.LeftWrist : PersonJoint.RightWrist), elbow = o.Up.At(h == 0 ? PersonJoint.LeftElbow : PersonJoint.RightElbow);
                    if (mine > 0)
                    {
                        // seen from close by they are round one's own arms
                        wrist = Vector3.Lerp(wrist, cast.Mine.Out(h, new Vector3(0, -0.004f, -0.062f)), mine);
                        elbow = Vector3.Lerp(elbow, cast.Mine.Out(h, new Vector3(0, 0.026f, -0.31f)), mine);
                    }

                    Vector3 along = elbow - wrist;
                    float length = along.magnitude;
                    along /= Mathf.Max(1e-4f, length);
                    Vector3 away = -Vector3.Slerp(Seen, SeenClose, mine);
                    away = Vector3.ProjectOnPlane(away, along).normalized;
                    Vector3 foot = wrist + along * 0.006f;
                    a.Stands.localPosition = foot;
                    a.Stands.localRotation = Quaternion.LookRotation(away, along);
                    a.Rim = wrist;
                    a.Breadth = Mathf.Lerp(Near, OwnNear, mine);

                    // the last row may stand over the elbow
                    float row = Mathf.Min(Row, (length + 0.016f) / Mathf.Max(1, rows[who]));
                    a.Cup.Form = new MoatForm
                    {
                        Up = Vector3.up, Rows = shown, Row = row, Neck = a.Breadth, Wide = Mathf.Lerp(Far, OwnFar, mine), Kinds = code[who],
                        Worn = Mathf.Min(bite[who], 0.45f * rows[who]) * there, Side = -0.9f - 0.5f * h, Seed = 1.3f + 1.9f * h + who
                    };
                    float light = (1 - 0.65f * PersonRoot.Door(Lens.Attention)) * PersonRoot.Ground;
                    a.Cup.Light = 3.4f * light;
                    a.Cup.Rim = 1.2f * light;
                    a.Cup.Lips = 0.85f * light;
                    // what stays passes under them: one row lights as the last goes out, from the elbow to the palm, and then a rest
                    float run = Mathf.Repeat(clock * 2.6f + 1.7f * h, Mathf.Ceil(rows[who]) + 5);
                    a.Cup.Count = Mathf.Ceil(rows[who]) - 1 - Mathf.Floor(run) - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.6f, 1, run - Mathf.Floor(run)));
                    a.Cup.Draw();
                }
            }
        }

        /// <summary>What the rows are made of, and how much of them is gone where it is worn, as on the Tree.</summary>
        void Colour(int who, ChainField.Moat m)
        {
            of[who] = m;
            // whoever pulls the fingers closed where nothing protects gets there by learning
            string[] kinds = m.kinds.Length > 0 ? m.kinds : new[] { "know-how" };
            code[who] = ChainMoatWords.Code(kinds);
            bite[who] = MoatForm.Bite(m);
            rim[who] = Made(kinds[0]);
        }
    }
}
