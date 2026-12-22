using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// One river and what its hundred strands do: where each rests, which of them meet a hand, how far they are on their way there. It is laid
    /// into three small tables; the ways themselves are worked out by the shader (WhyPerson.hlsl), so everything here can move at once.
    /// </summary>
    public sealed class PersonRiver
    {
        const int N = PersonLaw.Strands, Steps = 256, Arm = 11;

        public PersonSelf Self { get; private set; }

        /// <summary>Where the river's own middle lies on the stage: its frame is moved there, and everything below is in it.</summary>
        public Vector3 Shift;

        /// <summary>Breadth, thickness of a strand and bed as they are drawn now, metres.</summary>
        public float Breadth { get; private set; } = 1.66f;

        public float Thick { get; private set; } = 0.0021f;

        /// <summary>How much of somebody stands in it.</summary>
        public float Body = 1;

        /// <summary>How bright it is, where it fades toward the eye, how much what stays shines, and how thick.</summary>
        public float Rest = 0.6f, Gone = -2.7f, Whole = 0, Kept = 1, Broad = 1.35f;

        /// <summary>It rises from those who pay: how much, and how far ahead.</summary>
        public float Spring;

        public const float Source = 3.6f;

        /// <summary>How far before the fingertip the way over the hand takes a strand up, as a part of that way (PnRiver.shader).</summary>
        public const float Meets = 0.06f;

        /// <summary>Metres over a fingertip at which a strand meets it (PN_OVER in WhyPerson.hlsl).</summary>
        public const float Over = 0.003f;

        /// <summary>How far light has come up the arms, 0 to 1.</summary>
        public float Up = 1;

        public bool Asleep;

        /// <summary>Those who stand in it and work: across and along, metres of its own, half their breadth. Null: nobody.</summary>
        public Vector4[] Rocks;

        readonly GameObject go;
        readonly Material strips, drops;
        readonly Material[] both = new Material[2];
        Vector4 mix;
        readonly MeshRenderer stripsR, dropsR;
        readonly Texture2D strand, course, arm;
        readonly Vector4[] strandT = new Vector4[N * 5], courseT = new Vector4[Steps * 3], armT = new Vector4[Arm * 4];

        PersonLaw.Strand[] all = Array.Empty<PersonLaw.Strand>();
        readonly float[] rest = new float[N], kept = new float[N], wait = new float[N], lane = new float[N], at = new float[N], spring = new float[N];
        readonly bool[] stays = new bool[N], stayed = new bool[N];
        readonly int[] hand = new int[N], order = new int[N], rank = new int[N], many = new int[2];
        readonly float[] off = new float[N];
        System.Collections.Generic.IComparer<int> beside;
        readonly Vector3[] tip = new Vector3[N], joint = new Vector3[N], knuckle = new Vector3[N];
        int decided = -1;
        float decidedFor;
        bool single;

        /// <summary>How many of the hundred stay now.</summary>
        public int Staying { get; private set; }

        /// <summary>How far a strand is on its way to stay, 0 to 1, and the fingertip it meets.</summary>
        public float Stays(int i, out Vector3 at)
        {
            at = tip[i] + Shift;
            return kept[i];
        }

        static readonly int RiverId = Shader.PropertyToID("_River"), FadeId = Shader.PropertyToID("_Fade"), SpringId = Shader.PropertyToID("_Spring"), MixId = Shader.PropertyToID("_Mix"),
            KeptId = Shader.PropertyToID("_Kept"), CalmId = Shader.PropertyToID("_Calm"), StrandId = Shader.PropertyToID("_PnStrand"), CourseId = Shader.PropertyToID("_PnCourse"), ArmId = Shader.PropertyToID("_PnArm"),
            RockId = Shader.PropertyToID("_PnRock"), RocksId = Shader.PropertyToID("_PnRocks");

        public PersonRiver(string name, Transform under, Mesh strands, Mesh grains)
        {
            go = new GameObject(name);
            go.transform.SetParent(under, false);
            strand = Table("PersonStrands", N, 5);
            course = Table("PersonCourse", Steps, 3);
            arm = Table("PersonArms", Arm, 4);
            Shader shader = Shader.Find("Why/PnRiver");
            strips = new Material(shader) { name = name };
            drops = new Material(shader) { name = name + "Drops" };
            drops.EnableKeyword("PN_DROPS");
            stripsR = Draw("Strands", strands, strips);
            dropsR = Draw("Drops", grains, drops);
            both[0] = strips;
            both[1] = drops;
            foreach (Material m in both)
            {
                m.SetTexture(StrandId, strand);
                m.SetTexture(CourseId, course);
                m.SetTexture(ArmId, arm);
            }

            beside = System.Collections.Generic.Comparer<int>.Create((a, b) => at[a].CompareTo(at[b]));
            go.SetActive(false);
        }

        MeshRenderer Draw(string name, Mesh mesh, Material m)
        {
            GameObject o = new GameObject(name);
            o.transform.SetParent(go.transform, false);
            o.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = o.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off;
            r.reflectionProbeUsage = UnityEngine.Rendering.ReflectionProbeUsage.Off;
            PersonRoot.Alone(r);
            return r;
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
            PersonLaw.Strand[] next = PersonLaw.Hundred(self.Work.tiers);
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
                        float d = Mathf.Abs(was[k] - next[i].Rest) + (all[k].Tier == next[i].Tier ? 0 : 0.6f);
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
                for (int i = 0; i < N; i++) rest[i] = next[i].Rest;
                Breadth = PersonLaw.Breadth(self.Flows);
                Thick = PersonLaw.Thick(self.Flows);
            }

            all = next;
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

        /// <summary>One frame: the breadth glides to what it is now, the strands to the hands they meet.</summary>
        public void Tick(PersonFigure of, PersonHands own, float dt, bool first)
        {
            if (Self == null) return;
            go.transform.localPosition = Shift;
            float near = first ? 1 : 1 - Mathf.Exp(-7 * dt), broad = PersonLaw.Breadth(Self.Flows);
            Breadth = Mathf.Lerp(Breadth, broad, near);
            Thick = Mathf.Lerp(Thick, PersonLaw.Thick(Self.Flows), near);
            float slow = first ? 1 : 1 - Mathf.Exp(-4 * dt);
            for (int i = 0; i < N; i++) rest[i] = Mathf.Lerp(rest[i], all[i].Rest, slow);
            Decide(of, broad);
            for (int i = 0; i < N; i++)
            {
                bool on = stays[i] && !Asleep;
                if (on && wait[i] > 0) wait[i] -= dt;
                else kept[i] = Mathf.MoveTowards(kept[i], on ? 1 : 0, dt / (on ? 0.7f : 0.45f));
            }

            Reach(of, own);
            Write();
        }

        /// <summary>Which strands stay: those that pass nearest to the hollow of a hand, half in each.</summary>
        void Decide(PersonFigure of, float broad)
        {
            int n = PersonLaw.Stay(Self.Share);
            single = n == 0;
            if (n == 0 && Self.Share > 0) n = 1;
            float pose = of == null ? 0 : of.At(PersonJoint.RightPalm).x - of.At(PersonJoint.LeftPalm).x;
            int key = n * 1000 + PersonState.Version % 1000;
            if (decided == key && Mathf.Abs(pose - decidedFor) < 0.004f) return;
            decided = key;
            decidedFor = pose;
            Staying = n;
            Array.Copy(stays, stayed, N);
            Array.Clear(stays, 0, N);
            // who owns a slice of what others catch takes no strand out of the river: their ways of gold carry it
            if (of == null || Self.Owns && (n == 0 || Rocks != null)) return;
            float bed = PersonLaw.Bed(broad);
            int left = n - Mathf.Max(n - n / 2, 0), right = n - left;
            for (int h = 1; h >= 0; h--)
            {
                Vector3 palm = Self.Owns ? new Vector3(h == 1 ? 0.045f : -0.045f, 0, Catch.z) : of.At(h == 1 ? PersonJoint.RightPalm : PersonJoint.LeftPalm) - Shift;
                int few = this.many[h] = h == 1 ? right : left;
                float up = palm.z + 0.10f;
                for (int i = 0; i < N; i++)
                {
                    order[i] = i;
                    float x = Self.Owns ? all[i].Rest * broad : PersonLaw.Across(all[i].Rest * broad, up, bed);
                    at[i] = h == 1 || !stays[i] ? x : at[i];
                    off[i] = stays[i] ? 1e6f : Mathf.Abs(x - palm.x);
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
                }
            }
        }

        /// <summary>Where the hub of what they own stands, a wheel in the water that catches by itself, metres of the river.</summary>
        public static readonly Vector3 Catch = new Vector3(0, PersonWheel.High, 0.10f);

        /// <summary>Where the fingers are now, and the way from there into the heart: the body's, or, seen from close by, one's own hands. What is owned takes them up itself.</summary>
        void Reach(PersonFigure of, PersonHands own)
        {
            if (of == null) return;
            if (Self.Owns)
            {
                for (int k = 0; k < Arm; k++)
                {
                    Arm_(k, Catch, Vector3.zero);
                    Arm_(2 * Arm + k, Catch, Vector3.zero);
                }

                for (int i = 0; i < N; i++)
                {
                    if (!stays[i] && kept[i] <= 0) continue;
                    float x = (hand[i] == 1 ? 0.045f : -0.045f) + 0.038f * lane[i];
                    // its boards take them up where they dip into the water
                    tip[i] = new Vector3(Catch.x + x, 0.004f, Catch.z + 0.21f);
                    joint[i] = new Vector3(Catch.x + 0.9f * x, 0, Catch.z + 0.165f);
                    knuckle[i] = new Vector3(Catch.x + 0.8f * x, 0.010f, Catch.z + 0.13f);
                }

                return;
            }

            Vector3 heart = of.At(PersonJoint.Heart) - Shift;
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
                Vector3 y = Vector3.up, hollow = palm + up * 0.006f, half = 0.5f * (wrist + elbow), side = x * 0.028f;
                if (mine > 0)
                {
                    hollow = Vector3.Lerp(hollow, own.Out(h, new Vector3(0, 0.006f, 0)) - Shift, mine);
                    wrist = Vector3.Lerp(wrist, own.Out(h, new Vector3(0, 0.012f, -0.078f)) - Shift, mine);
                    half = Vector3.Lerp(half, own.Out(h, new Vector3(0, 0.022f, -0.17f)) - Shift, mine);
                    elbow = Vector3.Lerp(elbow, own.Out(h, new Vector3(0, 0.030f, -0.30f)) - Shift, mine);
                    side = Vector3.Lerp(side, x * 0.017f, mine);
                }

                int r = h == 1 ? 0 : 2 * Arm;
                Arm_(r + 3, hollow, side);
                Arm_(r + 4, wrist, u * 0.017f);
                Arm_(r + 5, half, u * 0.030f);
                Arm_(r + 6, elbow, u * 0.024f);
                Arm_(r + 7, 0.5f * (elbow + shoulder), u2 * 0.032f);
                Arm_(r + 8, shoulder - 0.02f * y, u2 * 0.030f);
                // side by side over the breast, and to a point in the heart
                Arm_(r + 9, 0.5f * (shoulder + heart) + 0.02f * y, y * 0.034f);
                Arm_(r + 10, heart, y * 0.008f);
                for (int i = 0; i < N; i++)
                {
                    if (!stays[i] && kept[i] <= 0 || hand[i] != h) continue;
                    float least = float.PositiveInfinity;
                    for (int f = 0; f < 5; f++)
                    {
                        Vector3 t = of.At((h == 1 ? PersonJoint.RightTip0 : PersonJoint.LeftTip0) + f) - Shift;
                        float d = Mathf.Abs(t.x - at[i]);
                        if (d >= least) continue;
                        least = d;
                        tip[i] = t;
                    }

                    joint[i] = 0.5f * (palm + tip[i]) + up * 0.008f + x * (0.018f * lane[i]);
                    knuckle[i] = 0.75f * palm + 0.25f * tip[i] + up * 0.007f + x * (0.024f * lane[i]);
                    if (mine <= 0) continue;

                    // from left to right each takes the next finger; several on one finger run side by side
                    int few = Mathf.Max(1, many[h]), n = Mathf.Clamp(Finger(rank[i], few), 0, PersonHands.Fingers - 1), finger = h == 1 ? PersonHands.Fingers - 1 - n : n, before = 0, here = 0;
                    for (int k = 0; k < few; k++)
                    {
                        if (Finger(k, few) != n) continue;
                        here++;
                        if (k < rank[i]) before++;
                    }

                    Vector3 beside_ = own.Out(h, Vector3.right) - own.Out(h, Vector3.zero);
                    if (h == 0) beside_ = -beside_;
                    Vector3 o = beside_ * ((before - 0.5f * (here - 1)) * Mathf.Min(0.0052f, 0.013f / here));
                    tip[i] = Vector3.Lerp(tip[i], own.Finger(h, finger, 0) - Shift + o, mine);
                    joint[i] = Vector3.Lerp(joint[i], own.Finger(h, finger, 1) - Shift + o, mine);
                    knuckle[i] = Vector3.Lerp(knuckle[i], own.Finger(h, finger, 2) - Shift + o, mine);
                }
            }
        }

        /// <summary>Where one of ten who pay stands, metres across; part: from the left (-.5) to the right (.5) of the river. On a tall screen they keep to the left of the words.</summary>
        public static float Pays(float part, float broad)
        {
            float wide = broad * 1.01f;
            if (!PersonRoot.Upright) return part * wide;
            wide = Mathf.Min(wide, 2.7f);
            return part * wide + Mathf.Min(0, 0.80f - 0.517f * wide);
        }

        /// <summary>The finger the k-th of so many strands takes, from the left.</summary>
        static int Finger(int k, int of) => (int)((k + 0.5f) / of * PersonHands.Fingers);

        void Arm_(int k, Vector3 p, Vector3 side)
        {
            armT[k] = p;
            armT[Arm + k] = side;
        }

        void Write()
        {
            // one who pays: they all come from there; ten: a tenth of the strands from each
            float apart = Mathf.SmoothStep(0.02f, 1, Mathf.InverseLerp(0.25f, 0.6f, Self.River));
            for (int i = 0; i < N; i++)
            {
                float k = Mathf.SmoothStep(0, 1, kept[i]);
                strandT[i] = new Vector4(rest[i], all[i].Tier, all[i].Chance, k);
                strandT[N + i] = new Vector4(tip[i].x, tip[i].y, tip[i].z, lane[i]);
                spring[i] = Pays((Mathf.Floor((rest[i] + 0.5f) * 10) + 0.5f) / 10 - 0.5f, Breadth) * apart;
                strandT[2 * N + i] = new Vector4(hand[i], PersonLaw.Chance(i, 8), at[i], spring[i]);
                strandT[3 * N + i] = joint[i];
                strandT[4 * N + i] = knuckle[i];
            }

            strand.SetPixelData(strandT, 0);
            strand.Apply(false, false);
            arm.SetPixelData(armT, 0);
            arm.Apply(false, false);
            for (int k = 0; k < 2; k++)
            {
                Material m = both[k];
                m.SetVector(RiverId, new Vector4(Breadth, Thick, PersonLaw.Bed(Breadth), Body));
                m.SetVector(FadeId, new Vector4(Gone, Whole, 22, Rest * Arrived));
                m.SetVector(SpringId, new Vector4(Source - 1.35f, Source, Spring, 0));
                m.SetVector(MixId, mix);
                m.SetVector(KeptId, new Vector4(Kept, Broad * (single ? 0.6f : 1), Up, Mathf.Min(1, Mathf.Pow(11f / Mathf.Max(1, Staying), 0.8f))));
                m.SetFloat(RocksId, Rocks != null ? Rocks[31].w : 0);
                if (Rocks != null) m.SetVectorArray(RockId, Rocks);
            }
        }

        /// <summary>How much of it has come from the Tree, 0 to 1.</summary>
        public float Arrived = 1;

        /// <summary>Lays the way of the river: straight through the person, then on to the limb of the crown it comes from. bend: how much it turns aside behind them.</summary>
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
