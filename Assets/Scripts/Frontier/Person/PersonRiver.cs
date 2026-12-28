using System;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// One river and what its hundred strands do: where each rests, which of them stay in the mind and which run on under the chin, and for an
    /// owner where the ring of blades catches them. Its own zero is the middle of the head it runs through. It is laid into three small
    /// tables; the ways themselves are worked out by the shader (PnRiver.shader), so everything here can move at once.
    /// </summary>
    public sealed class PersonRiver
    {
        const int N = PersonLaw.Strands, Steps = 256, Rows = 4;

        public PersonSelf Self { get; private set; }

        /// <summary>Where the river's zero lies on the stage, the middle of the head: its frame is moved there, and everything below is in it.</summary>
        public Vector3 Shift;

        /// <summary>Breadth and thickness of a strand as they are drawn now, metres.</summary>
        public float Breadth { get; private set; } = 1.66f;

        public float Thick { get; private set; } = 0.0021f;

        /// <summary>How bright it is, where it fades behind the head, how much what stays shines, and how thick.</summary>
        public float Rest = 0.6f, Gone = -1.66f, Whole = -0.55f, Kept = 1, Broad = 1.35f;

        /// <summary>It springs from the heads of those who pay: how much, and how far ahead.</summary>
        public float Spring;

        /// <summary>How far above the head it comes from (an owner who sleeps): there it falls in one curve.</summary>
        public float Rise;

        public const float Source = 3.6f;

        /// <summary>How high the middle of the mind of the one lies over the water, metres.</summary>
        public const float MindHigh = 0.69f;

        public bool Asleep;

        /// <summary>Those who work for this owner and stand in the river: across and along, how much of them is there, how high their head is, all in metres of the river. Null: nobody.</summary>
        public Vector4[] Rocks;

        readonly GameObject go;
        readonly Material material;
        Vector4 mix;
        readonly Texture2D strand, course;
        readonly Vector4[] strandT = new Vector4[N * Rows], courseT = new Vector4[Steps * 3], rocksT = new Vector4[32];
        /// <summary>The head this river runs through; whoever stands in it says whose.</summary>
        public Head Mind;

        /// <summary>The world of the stage: its ways are turned into it where a shard is lit.</summary>
        Transform stage;

        PersonLaw.Strand[] all = Array.Empty<PersonLaw.Strand>();
        readonly float[] rest = new float[N], kept = new float[N], wait = new float[N], at = new float[N];
        readonly bool[] stays = new bool[N], stayed = new bool[N];
        readonly int[] order = new int[N], rank = new int[N], many = new int[2];
        readonly float[] off = new float[N];
        System.Collections.Generic.IComparer<int> beside;
                readonly Vector2[] blade = new Vector2[N];
        int decided = -1;
        bool single;

        /// <summary>The strand whose turn it is to go through the mind, and the time until the next one.</summary>
        int turn;

        float next;

        /// <summary>How many of the hundred stay now.</summary>
        public int Staying { get; private set; }

        static readonly int RiverId = Shader.PropertyToID("_River"), RingId = Shader.PropertyToID("_Ring"), FadeId = Shader.PropertyToID("_Fade"), SpringId = Shader.PropertyToID("_Spring"),
            MixId = Shader.PropertyToID("_Mix"), KeptId = Shader.PropertyToID("_Kept"), CalmId = Shader.PropertyToID("_Calm"), StrandId = Shader.PropertyToID("_PnStrand"),
            CourseId = Shader.PropertyToID("_PnCourse"), RockId = Shader.PropertyToID("_PnRock"), RocksId = Shader.PropertyToID("_PnRocks");

        public PersonRiver(string name, Transform under, Mesh strands)
        {
            go = new GameObject(name);
            go.transform.SetParent(under, false);
            // everything in it is laid as upstream of the head; the river comes from behind them, from where the Tree stands
            go.transform.localScale = new Vector3(1, 1, -1);
            stage = under;
            strand = Table("PersonStrands", N, Rows);
            course = Table("PersonCourse", Steps, 3);
            material = new Material(Shader.Find("Why/PnRiver")) { name = name };
            material.SetTexture(StrandId, strand);
            material.SetTexture(CourseId, course);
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

        /// <summary>One frame: the breadth glides to what it is now.</summary>
        public void Tick(float dt, bool first)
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

            Think(dt);
            Write();
        }

        /// <summary>One strand after another lights the shard it goes through, in its own colour.</summary>
        void Think(float dt)
        {
            next -= dt;
            float here = Mathf.Clamp01(Rest / 0.6f * Arrived);
            // a few at a time, or the whole mind is lit at once and reads as a pale cap
            for (int k = 0; k < 4 && next <= 0; k++)
            {
                next += 0.36f;
                turn = (turn + 37) % N;
                float x = Mathf.Clamp(all[turn].Rest * 2, -0.98f, 0.98f), y = (all[turn].Chance * 2 - 1) * Mathf.Sqrt(1 - x * x);
                bool stay = kept[turn] > 0.5f;
                Color c = stay || Self.Work.Parts > 0 ? Self.Owns ? new Color(1.0f, 0.68f, 0.22f) : GraphStyle.Humans : all[turn].Tier == 0 ? GraphStyle.Matter : all[turn].Tier == 1 ? GraphStyle.Life : GraphStyle.Humans;
                Mind?.Light(stage.TransformDirection(new Vector3(x, y, -1)), c, here);
                // what goes on lights the shard it leaves by as well
                if (!stay) Mind?.Light(stage.TransformDirection(new Vector3(x, y - 1, 1)), c, 0.8f * here);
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
                    if (!stayed[i] || wait[i] < 0) wait[i] = stayed[i] ? 0 : 0.045f * k;
                }

                // side by side, in the order they come
                Array.Sort(order, 0, Mathf.Min(few, N), beside);
                for (int k = 0; k < few && k < N; k++)
                {
                    rank[order[k]] = k;
                    // the blade that catches it: round the right half of the ring, or the left one
                    float a = (h == 1 ? 1 : -1) * Mathf.Deg2Rad * (35 + 110 * (k + 0.5f) / few);
                    blade[order[k]] = 0.82f * ring * new Vector2(Mathf.Sin(a), Mathf.Cos(a));
                }
            }
        }

        // ---------------------------------------------------------------- what is owned

        /// <summary>How far behind the head, toward the Tree, the ring of blades stands, metres.</summary>
        public const float RingAhead = 1.4f;

        /// <summary>The radius of the ring of blades round a river so broad.</summary>
        public static float RingRadius(float broad) => Mathf.Clamp(0.22f + 0.09f * broad, 0.33f, 0.56f);

        /// <summary>The middle of the ring, on the stage, for an owner whose head is here: it never dips into the ground.</summary>
        public static Vector3 Ring(Vector3 head, float broad) => new Vector3(head.x, Mathf.Max(head.y, -PersonLaw.Belt + 1.08f * RingRadius(broad)), head.z - RingAhead);

        /// <summary>The blade that catches strand i, from the middle of the ring; false for a strand that runs through.</summary>
        public float Caught(int i, out Vector2 from)
        {
            from = blade[i];
            return kept[i];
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

        void Write()
        {
            // one who pays: they all come from their head; ten: a tenth of the strands from each
            float apart = Mathf.SmoothStep(0.02f, 1, Mathf.InverseLerp(0.25f, 0.6f, Self.River));
            for (int i = 0; i < N; i++)
            {
                float k = Mathf.SmoothStep(0, 1, kept[i]);
                strandT[i] = new Vector4(rest[i], all[i].Tier, all[i].Chance, k);
                strandT[N + i] = Vector4.zero;
                int tenth = Mathf.Clamp(Mathf.FloorToInt((rest[i] + 0.5f) * 10), 0, 9);
                float x = Pays((tenth + 0.5f) / 10 - 0.5f, Breadth), size = PayerSize(apart > 0.5f ? tenth : 5, apart);
                strandT[2 * N + i] = new Vector4(0, PersonLaw.Chance(i, 8), -PersonLaw.Belt + HeadHigh * size - Shift.y, x * apart);
                strandT[3 * N + i] = new Vector4(blade[i].x, blade[i].y, 0, 0);
            }

            strand.SetPixelData(strandT, 0);
            strand.Apply(false, false);
            float ring = RingRadius(Breadth), ahead = Self.Owns ? Mathf.Clamp(0.35f * Breadth, 1.0f, 1.5f) : Mathf.Clamp(2.0f + 0.3f * (Breadth - 2), 2.0f, 2.4f);
            Material m = material;
            // past the crown of somebody's firm it only runs by (-1): no ring, no cord, nothing into their head
            m.SetVector(RiverId, new Vector4(Breadth, Thick, ahead, Self.Work.Parts > 0 ? -1 : Self.Owns ? 1 : 0));
            m.SetVector(RingId, new Vector4(RingAhead, ring, Ring(Shift, Breadth).y - Shift.y, Rise));
            m.SetVector(FadeId, new Vector4(Gone, Whole, 22, Rest * Arrived));
            // somebody who lies is under their river and hides nothing of it
            m.SetVector(SpringId, new Vector4(Source - 1.35f, Source, Spring, Asleep ? 0 : 1));
            m.SetVector(MixId, mix);
            m.SetVector(KeptId, new Vector4(Kept, Broad * (single ? 0.7f : 1), 0, Mathf.Min(1, Mathf.Pow(11f / Mathf.Max(1, Staying), 0.8f))));
            int count = 0;
            if (Rocks != null)
            {
                count = Mathf.Min((int)Rocks[31].w, 31);
                for (int i = 0; i < count; i++) rocksT[i] = new Vector4(Rocks[i].x - Shift.x, Shift.z - Rocks[i].y, Rocks[i].z, Rocks[i].w - Shift.y);
                m.SetVectorArray(RockId, rocksT);
            }

            m.SetFloat(RocksId, count);
        }

        /// <summary>How much of it has come from the Tree, 0 to 1.</summary>
        public float Arrived = 1;

        /// <summary>The way as it was last laid and is drawn, piece k of so many, on the stage: its middle, half its breadth across it, its light.</summary>
        public void Course(int k, int of, out Vector3 at, out Vector3 half, out float light)
        {
            int i = k * (Steps - 1) / of;
            Vector4 c = courseT[i], across = courseT[Steps + i];
            at = Shift + new Vector3(c.x, c.y, -c.z);
            half = new Vector3(across.x, across.y, -across.z) * (0.5f * Breadth * c.w);
            light = across.w;
        }

        /// <summary>Lays the way of the river: straight through the head, and ahead on to the limb of the crown it comes from. bend: how much it turns aside behind.</summary>
        public void Lay(float bend)
        {
            float first = PersonRoot.Show.y, last = PersonRoot.Show.z;
            for (int i = 0; i < Steps; i++)
            {
                float u = Mathf.Lerp(first, last, i / (Steps - 1f));
                PersonRiverLayer.Way(u, Shift.x, bend, out Vector3 way, out Vector3 right, out float wide, out float light);
                // in the river's own frame: across, up, upstream of the head
                Vector3 here = PersonRiverLayer.OnStage(way, u, Shift.z) - Shift;
                courseT[i] = new Vector4(here.x, here.y, -here.z, wide);
                courseT[Steps + i] = new Vector4(right.x, right.y, right.z, light);
            }

            course.SetPixelData(courseT, 0);
            course.Apply(false, false);
        }
    }
}
