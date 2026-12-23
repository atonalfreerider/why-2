using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// One river and what its hundred strands do: where each rests, which of them stay in the mind and run down into the hands, and for an
    /// owner where the ring of blades catches them. Its own zero is the middle of the head it runs through. It is laid into three small
    /// tables; the ways themselves are worked out by the shader (PnRiver.shader), so everything here can move at once.
    /// </summary>
    public sealed class PersonRiver
    {
        const int N = PersonLaw.Strands, Steps = 256, Arm = 11, Rows = 4;

        public PersonSelf Self { get; private set; }

        /// <summary>Where the river's zero lies on the stage, the middle of the head: its frame is moved there, and everything below is in it.</summary>
        public Vector3 Shift;

        /// <summary>Breadth and thickness of a strand as they are drawn now, metres.</summary>
        public float Breadth { get; private set; } = 1.66f;

        public float Thick { get; private set; } = 0.0021f;

        /// <summary>How bright it is, where it fades behind the head, how much what stays shines, and how thick.</summary>
        public float Rest = 0.6f, Gone = -1.5f, Whole = -0.2f, Kept = 1, Broad = 1.35f;

        /// <summary>It springs from the heads of those who pay: how much, and how far ahead.</summary>
        public float Spring;

        /// <summary>How far above the head it comes from (an owner who sleeps): there it falls in one curve.</summary>
        public float Rise;

        public const float Source = 3.6f;

        /// <summary>How far light has come down the arms, 0 to 1.</summary>
        public float Up = 1;

        public bool Asleep;

        /// <summary>Scales lie round their forearms (<see cref="PersonMoat"/>): what runs down the arms runs under them.</summary>
        public bool Armoured;

        /// <summary>Those who work for this owner and stand in the river: across and along, how much of them is there, how high their head is, all in metres of the river. Null: nobody.</summary>
        public Vector4[] Rocks;

        readonly GameObject go;
        readonly Material material;
        Vector4 mix;
        readonly Texture2D strand, course, arm;
        readonly Vector4[] strandT = new Vector4[N * Rows], courseT = new Vector4[Steps * 3], armT = new Vector4[Arm * 4], rocksT = new Vector4[32];
        /// <summary>The stone in the head this river runs through; whoever stands in it says whose.</summary>
        public PersonMind Mind;

        PersonLaw.Strand[] all = Array.Empty<PersonLaw.Strand>();
        readonly float[] rest = new float[N], kept = new float[N], wait = new float[N], lane = new float[N], at = new float[N];
        readonly bool[] stays = new bool[N], stayed = new bool[N];
        readonly int[] hand = new int[N], order = new int[N], rank = new int[N], many = new int[2];
        readonly float[] off = new float[N];
        System.Collections.Generic.IComparer<int> beside;
        readonly Vector3[] tip = new Vector3[N];
        readonly Vector2[] blade = new Vector2[N];
        int decided = -1;
        bool single;

        /// <summary>The strand whose turn it is to go through the mind, and the time until the next one.</summary>
        int turn;

        float next;

        /// <summary>How many of the hundred stay now.</summary>
        public int Staying { get; private set; }

        /// <summary>How far a strand is on its way to stay, 0 to 1, and where in a hand it goes out, on the stage.</summary>
        public float Stays(int i, out Vector3 at)
        {
            at = tip[i] + Shift;
            return kept[i];
        }

        static readonly int RiverId = Shader.PropertyToID("_River"), RingId = Shader.PropertyToID("_Ring"), FadeId = Shader.PropertyToID("_Fade"), SpringId = Shader.PropertyToID("_Spring"),
            MixId = Shader.PropertyToID("_Mix"), KeptId = Shader.PropertyToID("_Kept"), CalmId = Shader.PropertyToID("_Calm"), StrandId = Shader.PropertyToID("_PnStrand"),
            CourseId = Shader.PropertyToID("_PnCourse"), ArmId = Shader.PropertyToID("_PnArm"), RockId = Shader.PropertyToID("_PnRock"), RocksId = Shader.PropertyToID("_PnRocks"), ArmourId = Shader.PropertyToID("_Armour");

        public PersonRiver(string name, Transform under, Mesh strands)
        {
            go = new GameObject(name);
            go.transform.SetParent(under, false);
            strand = Table("PersonStrands", N, Rows);
            course = Table("PersonCourse", Steps, 3);
            arm = Table("PersonArms", Arm, 4);
            material = new Material(Shader.Find("Why/PnRiver")) { name = name };
            material.SetTexture(StrandId, strand);
            material.SetTexture(CourseId, course);
            material.SetTexture(ArmId, arm);
            GameObject o = new GameObject("Strands");
            o.transform.SetParent(go.transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = strands;
            MeshRenderer r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            PersonRoot.Alone(r);
            beside = System.Collections.Generic.Comparer<int>.Create((a, b) => at[a].CompareTo(at[b]));
            go.SetActive(false);
        }

        static Texture2D Table(string name, int w, int h) =>
            new Texture2D(w, h, TextureFormat.RGBAFloat, false, true) { name = name, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };

        /// <summary>Another one stands in it, or nobody: the river takes their breadth, its colours sort themselves anew.</summary>
        public void Of(PersonSelf self)
        {
            if (Self == self) return;
            bool first = Self == null;
            Self = self;
            decided = -1;
            if (self == null) return;
            float[] t = self.Work.tiers;
            Color c = GraphStyle.Matter * t[0] + GraphStyle.Life * t[1] + GraphStyle.Humans * t[2];
            mix = new Vector4(c.r, c.g, c.b, 0) * 0.95f;
            PersonLaw.Strand[] next_ = PersonLaw.Hundred(self.Work.tiers);
            if (!first)
            {
                // every strand that can keeps its colour and moves to its new place
                float[] was = (float[])rest.Clone();
                bool[] used = new bool[N];
                for (int i = 0; i < N; i++)
                {
                    int best = -1;
                    float least = float.PositiveInfinity;
                    for (int k = 0; k < N; k++)
                    {
                        if (used[k]) continue;
                        float d = Mathf.Abs(was[k] - next_[i].Rest) + (all[k].Tier == next_[i].Tier ? 0 : 0.6f);
                        if (d >= least) continue;
                        least = d;
                        best = k;
                    }

                    used[best] = true;
                    rest[i] = was[best];
                }
            }
            else
            {
                for (int i = 0; i < N; i++) rest[i] = next_[i].Rest;
                Breadth = PersonLaw.Breadth(self.Flows);
                Thick = PersonLaw.Thick(self.Flows);
            }

            all = next_;
            Array.Clear(kept, 0, N);
        }

        public bool Shown
        {
            get => go.activeSelf;
            set
            {
                if (go.activeSelf != value) go.SetActive(value);
            }
        }

        /// <summary>One frame: the breadth glides to what it is now, the strands to the hands they go out at.</summary>
        public void Tick(PersonFigure of, PersonHands own, float dt, bool first)
        {
            if (Self == null) return;
            go.transform.localPosition = Shift;
            float near = first ? 1 : 1 - Mathf.Exp(-7 * dt), broad = PersonLaw.Breadth(Self.Flows);
            Breadth = Mathf.Lerp(Breadth, broad, near);
            Thick = Mathf.Lerp(Thick, PersonLaw.Thick(Self.Flows), near);
            float slow = first ? 1 : 1 - Mathf.Exp(-4 * dt);
            for (int i = 0; i < N; i++) rest[i] = Mathf.Lerp(rest[i], all[i].Rest, slow);
            Decide(broad);
            for (int i = 0; i < N; i++)
            {
                bool on = stays[i] && !Asleep;
                if (on && wait[i] > 0) wait[i] -= dt;
                else kept[i] = Mathf.MoveTowards(kept[i], on ? 1 : 0, dt / (on ? 0.7f : 0.45f));
            }

            Reach(of, own);
            Think(dt);
            Write();
        }

        /// <summary>One strand after another lights the shard it goes through, in its own colour.</summary>
        void Think(float dt)
        {
            next -= dt;
            float here = Mathf.Clamp01(Rest / 0.6f * Arrived);
            for (int k = 0; k < 4 && next <= 0; k++)
            {
                next += 0.10f;
                turn = (turn + 37) % N;
                float x = Mathf.Clamp(all[turn].Rest * 2, -0.98f, 0.98f), y = (all[turn].Chance * 2 - 1) * Mathf.Sqrt(1 - x * x);
                bool stay = kept[turn] > 0.5f;
                Color c = stay ? Self.Owns ? new Color(1.0f, 0.68f, 0.22f) : GraphStyle.Humans + new Color(0.10f, 0.10f, 0.10f) : all[turn].Tier == 0 ? GraphStyle.Matter : all[turn].Tier == 1 ? GraphStyle.Life : GraphStyle.Humans;
                Mind?.Light(new Vector3(x, y, 1), c, here);
                // what goes on lights the shard it leaves by as well
                if (!stay) Mind?.Light(new Vector3(x, y, -1), c, 0.8f * here);
            }

            next = Mathf.Max(next, 0);
        }

        /// <summary>Which strands stay: half of them from the right of the river, half from the left, those that pass nearest to the middle of that side.</summary>
        void Decide(float broad)
        {
            int n = PersonLaw.Stay(Self.Share);
            single = n == 0;
            if (n == 0 && Self.Share > 0) n = 1;
            int key = n * 1000 + PersonState.Version % 1000;
            if (decided == key) return;
            decided = key;
            Staying = n;
            Array.Copy(stays, stayed, N);
            Array.Clear(stays, 0, N);
            int left = n - Mathf.Max(n - n / 2, 0), right = n - left;
            float ring = RingRadius(broad);
            for (int h = 1; h >= 0; h--)
            {
                float side = (h == 1 ? 0.24f : -0.24f) * broad;
                int few = many[h] = h == 1 ? right : left;
                for (int i = 0; i < N; i++)
                {
                    order[i] = i;
                    float x = all[i].Rest * broad;
                    at[i] = x;
                    off[i] = stays[i] ? 1e6f : Mathf.Abs(x - side);
                }

                Array.Sort(off, order);
                for (int k = 0; k < few && k < N; k++)
                {
                    int i = order[k];
                    stays[i] = true;
                    hand[i] = h;
                    if (!stayed[i] || wait[i] < 0) wait[i] = stayed[i] ? 0 : 0.045f * k;
                }

                // side by side in the hand, in the order they come
                Array.Sort(order, 0, Mathf.Min(few, N), beside);
                for (int k = 0; k < few && k < N; k++)
                {
                    lane[order[k]] = few < 2 ? 0 : 2f * k / (few - 1) - 1;
                    rank[order[k]] = k;
                    // the blade that catches it: round the right half of the ring, or the left one
                    float a = (h == 1 ? 1 : -1) * Mathf.Deg2Rad * (35 + 110 * (k + 0.5f) / few);
                    blade[order[k]] = 0.82f * ring * new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                }
            }
        }

        // ---------------------------------------------------------------- what is owned

        /// <summary>How far ahead of the head the ring of blades stands, metres.</summary>
        public const float RingAhead = 1.4f;

        /// <summary>The radius of the ring of blades round a river so broad.</summary>
        public static float RingRadius(float broad) => Mathf.Clamp(0.22f + 0.09f * broad, 0.33f, 0.56f);

        /// <summary>The middle of the ring, on the stage, for an owner whose head is here: it never dips into the ground.</summary>
        public static Vector3 Ring(Vector3 head, float broad) => new Vector3(head.x, Mathf.Max(head.y, -PersonLaw.Belt + 1.08f * RingRadius(broad)), head.z + RingAhead);

        /// <summary>The blade that catches strand i, from the middle of the ring; false for a strand that runs through.</summary>
        public float Caught(int i, out Vector2 from)
        {
            from = blade[i];
            return kept[i];
        }

        /// <summary>The way from the mind down to the hands: nape, shoulder, elbow, wrist, palm; the body's, or, seen from close by, one's own arms.</summary>
        void Reach(PersonFigure of, PersonHands own)
        {
            if (of == null) return;
            Vector3 head = of.At(PersonJoint.Head) - Shift, nape = of.At(PersonJoint.Nape) - Shift;
            float mine = own != null ? own.On : 0;
            for (int h = 0; h < 2; h++)
            {
                Vector3 palm = of.At(h == 1 ? PersonJoint.RightPalm : PersonJoint.LeftPalm) - Shift, wrist = of.At(h == 1 ? PersonJoint.RightWrist : PersonJoint.LeftWrist) - Shift,
                    elbow = of.At(h == 1 ? PersonJoint.RightElbow : PersonJoint.LeftElbow) - Shift, shoulder = of.At(h == 1 ? PersonJoint.RightShoulder : PersonJoint.LeftShoulder) - Shift,
                    up = of.Way(h == 1 ? PersonJoint.RightNormal : PersonJoint.LeftNormal);
                Vector3 x = Vector3.Cross(wrist - palm, up).normalized;
                if (x.x < 0) x = -x;
                Vector3 u = Vector3.Cross((elbow - wrist).normalized, up).normalized, u2 = Vector3.Cross((shoulder - elbow).normalized, up).normalized;
                if (Vector3.Dot(u, x) < 0) u = -u;
                if (Vector3.Dot(u2, u) < 0) u2 = -u2;
                Vector3 y = Vector3.up, hollow = palm + up * 0.006f, half = 0.5f * (wrist + elbow), side = x * 0.030f, neck = nape, upper = 0.5f * (elbow + shoulder);
                if (mine > 0)
                {
                    hollow = Vector3.Lerp(hollow, own.Out(h, new Vector3(0, 0.006f, 0)) - Shift, mine);
                    wrist = Vector3.Lerp(wrist, own.Out(h, new Vector3(0, 0.012f, -0.078f)) - Shift, mine);
                    half = Vector3.Lerp(half, own.Out(h, new Vector3(0, 0.022f, -0.17f)) - Shift, mine);
                    elbow = Vector3.Lerp(elbow, own.Out(h, new Vector3(0, 0.030f, -0.30f)) - Shift, mine);
                    upper = Vector3.Lerp(upper, own.Out(h, new Vector3(0, 0.12f, -0.36f)) - Shift, mine);
                    shoulder = Vector3.Lerp(shoulder, own.Out(h, new Vector3(0, 0.24f, -0.36f)) - Shift, mine);
                    neck = Vector3.Lerp(neck, own.Out(h, new Vector3(-0.08f, 0.34f, -0.28f)) - Shift, mine);
                    side = Vector3.Lerp(side, x * 0.017f, mine);
                }

                float way = h == 1 ? 1 : -1;
                int r = h == 1 ? 0 : 2 * Arm;
                Arm_(r + 1, Vector3.Lerp(head, neck, 0.55f) + new Vector3(way * 0.012f, 0, -0.035f), x * 0.010f);
                Arm_(r + 2, neck + new Vector3(way * 0.018f, 0, -0.01f), x * 0.014f);
                Arm_(r + 3, 0.5f * (neck + shoulder) + 0.035f * y, u2 * 0.022f);
                Arm_(r + 4, shoulder, u2 * 0.030f);
                Arm_(r + 5, upper, u2 * 0.026f);
                Arm_(r + 6, elbow, u * 0.022f);
                Arm_(r + 7, half, u * 0.026f);
                Arm_(r + 8, wrist, u * 0.015f);
                Arm_(r + 9, hollow, side);
                for (int i = 0; i < N; i++)
                {
                    if (!stays[i] && kept[i] <= 0 || hand[i] != h) continue;
                    // from left to right each goes out at the next finger; several at one finger run side by side
                    int few = Mathf.Max(1, many[h]), n = Mathf.Clamp(Finger(rank[i], few), 0, PersonHands.Fingers - 1), finger = h == 1 ? PersonHands.Fingers - 1 - n : n;
                    Vector3 end = Vector3.Lerp(palm, of.At((h == 1 ? PersonJoint.RightTip0 : PersonJoint.LeftTip0) + finger) - Shift, 0.8f);
                    if (mine > 0)
                    {
                        int before = 0, here = 0;
                        for (int k = 0; k < few; k++)
                        {
                            if (Finger(k, few) != n) continue;
                            here++;
                            if (k < rank[i]) before++;
                        }

                        Vector3 beside_ = own.Out(h, Vector3.right) - own.Out(h, Vector3.zero);
                        if (h == 0) beside_ = -beside_;
                        end = Vector3.Lerp(end, own.Finger(h, finger, 0) - Shift + beside_ * ((before - 0.5f * (here - 1)) * Mathf.Min(0.0052f, 0.013f / here)), mine);
                    }

                    tip[i] = end;
                }
            }
        }

        /// <summary>How high the head of a grown person is over the ground they stand on, metres.</summary>
        public const float HeadHigh = 1.62f;

        /// <summary>Where one of ten who pay stands, metres across; part: from the left (-.5) to the right (.5) of the river. On a tall screen they keep to the left of the words.</summary>
        public static float Pays(float part, float broad)
        {
            float wide = broad * 1.01f;
            if (!PersonRoot.Upright) return part * wide;
            wide = Mathf.Min(wide, 2.7f);
            return part * wide + Mathf.Min(0, 0.80f - 0.517f * wide);
        }

        /// <summary>How large the i-th of ten who pay is, as a part of a grown person; many: 0 there is one of them, 1 ten.</summary>
        public static float PayerSize(int i, float many) => Mathf.Lerp(0.80f, 0.64f + 0.16f * PersonLaw.Chance(i, 81), many);

        /// <summary>The finger the k-th of so many strands takes, from the left.</summary>
        static int Finger(int k, int of) => (int)((k + 0.5f) / of * PersonHands.Fingers);

        void Arm_(int k, Vector3 p, Vector3 side)
        {
            armT[k] = p;
            armT[Arm + k] = side;
        }

        void Write()
        {
            // one who pays: they all come from their head; ten: a tenth of the strands from each
            float apart = Mathf.SmoothStep(0.02f, 1, Mathf.InverseLerp(0.25f, 0.6f, Self.River));
            for (int i = 0; i < N; i++)
            {
                float k = Mathf.SmoothStep(0, 1, kept[i]);
                strandT[i] = new Vector4(rest[i], all[i].Tier, all[i].Chance, k);
                strandT[N + i] = new Vector4(tip[i].x, tip[i].y, tip[i].z, lane[i]);
                int tenth = Mathf.Clamp(Mathf.FloorToInt((rest[i] + 0.5f) * 10), 0, 9);
                float x = Pays((tenth + 0.5f) / 10 - 0.5f, Breadth), size = PayerSize(apart > 0.5f ? tenth : 5, apart);
                strandT[2 * N + i] = new Vector4(hand[i], PersonLaw.Chance(i, 8), -PersonLaw.Belt + HeadHigh * size - Shift.y, x * apart);
                // where a hundred blades say how much is theirs, what stays leaves the ring from their slice of it
                Vector2 leaves = Self.Work.Parts > 0 ? PersonWheel.Slice(Self.Work.Parts) : blade[i];
                strandT[3 * N + i] = new Vector4(leaves.x, leaves.y, 0, 0);
            }

            strand.SetPixelData(strandT, 0);
            strand.Apply(false, false);
            arm.SetPixelData(armT, 0);
            arm.Apply(false, false);
            float ring = RingRadius(Breadth), ahead = Self.Owns ? Mathf.Clamp(0.35f * Breadth, 1.0f, 1.5f) : Mathf.Clamp(2.0f + 0.3f * (Breadth - 2), 2.0f, 2.4f);
            Material m = material;
            m.SetVector(RiverId, new Vector4(Breadth, Thick, ahead, Self.Owns ? 1 : 0));
            if (Self.Work.Parts > 0) ring = PersonWheel.Through / 0.80f;
            m.SetVector(RingId, new Vector4(RingAhead, ring, Ring(Shift, Breadth).y - Shift.y, Rise));
            m.SetVector(FadeId, new Vector4(Gone, Whole, 22, Rest * Arrived));
            // somebody who lies is under their river and hides nothing of it
            m.SetVector(SpringId, new Vector4(Source - 1.35f, Source, Spring, Asleep ? 0 : 1));
            m.SetVector(MixId, mix);
            m.SetFloat(ArmourId, Armoured ? 1 : 0);
            m.SetVector(KeptId, new Vector4(Kept, Broad * (single ? 0.7f : 1), Up, Mathf.Min(1, Mathf.Pow(11f / Mathf.Max(1, Staying), 0.8f))));
            int count = 0;
            if (Rocks != null)
            {
                count = Mathf.Min((int)Rocks[31].w, 31);
                for (int i = 0; i < count; i++) rocksT[i] = new Vector4(Rocks[i].x - Shift.x, Rocks[i].y - Shift.z, Rocks[i].z, Rocks[i].w - Shift.y);
                m.SetVectorArray(RockId, rocksT);
            }

            m.SetFloat(RocksId, count);
        }

        /// <summary>How much of it has come from the Tree, 0 to 1.</summary>
        public float Arrived = 1;

        /// <summary>Lays the way of the river: straight through the head, and ahead on to the limb of the crown it comes from. bend: how much it turns aside behind.</summary>
        public void Lay(float bend)
        {
            float first = PersonRoot.Show.y, last = PersonRoot.Show.z;
            for (int i = 0; i < Steps; i++)
            {
                float u = Mathf.Lerp(first, last, i / (Steps - 1f));
                PersonRiverLayer.Way(u, Shift.x, bend, out Vector3 way, out Vector3 right, out float wide, out float light);
                way.z += Shift.z * (1 - Mathf.Clamp01((u - 2.6f) / 8));
                way -= Shift;
                courseT[i] = new Vector4(way.x, way.y, way.z, wide);
                courseT[Steps + i] = new Vector4(right.x, right.y, right.z, light);
            }

            course.SetPixelData(courseT, 0);
            course.Apply(false, false);
        }
    }
}
