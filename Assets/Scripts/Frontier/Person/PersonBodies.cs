using System;
using System.Collections.Generic;
using Newtonsoft.Json;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>The poses of the one net everybody is drawn with (Tools of the sketch: bake.py wrote them into one file).</summary>
    public enum PersonPose
    {
        Open, Shut, Brook, Stand, Own, Asleep, Send, Work0, Work1, Work2, Work3
    }

    /// <summary>A place on a body that something else holds on to.</summary>
    public enum PersonJoint
    {
        Top, Heart, Front, Back, Nape, Eye, Hip, Head,
        LeftTip0, LeftTip1, LeftTip2, LeftTip3, LeftTip4, RightTip0, RightTip1, RightTip2, RightTip3, RightTip4,
        LeftPalm, RightPalm, LeftNormal, RightNormal, LeftWrist, RightWrist, LeftElbow, RightElbow, LeftShoulder, RightShoulder, LeftFoot, RightFoot,
        Count
    }

    /// <summary>
    /// The nets of the bodies, cut from few facets (Tools/frontier/person_bodies.py, person_hand.py): the grown body in eleven poses and three
    /// sizes, a child, a hand, and the slab somebody stands on. Every pose lies in one table the shader reads (PnBody.shader): each corner of a
    /// facet knows the numbers of the facet's points and of those across its sides, so that a facet is flat, lights only the sides where the form
    /// turns, can stand apart from the others, and a body glides from pose to pose. Everybody who is there is a <see cref="PersonFigure"/>.
    /// </summary>
    public sealed class PersonBodies : GraphLayer
    {
        const string Path = "Data/frontier/person-bodies";

        public override int Order => 83;

        public override IEnumerable<string> RequiredBytes => new[] { Path };

        public static PersonBodies Now { get; private set; }

        /// <summary>The nets: three sizes of the grown body, the child, the hand in two sizes, the slab under somebody's feet.</summary>
        public const int Fine = 0, Middle = 1, Coarse = 2, Child = 3, Hand = 4, HandCoarse = 5, Slab = 6, Nets = 7;

        sealed class Part
        {
            public string type;
            public int[] shape;
            public int at;
        }

        sealed class Head
        {
            public string[] poses;
            public float[][] box;
            public Dictionary<string, Dictionary<string, float[]>> places;
            public Dictionary<string, Part> arrays;
            public HandHead hand;
        }

        sealed class HandHead
        {
            public string[] poses;
            public float[][] box;
            public Dictionary<string, Dictionary<string, float[]>> joints;
        }

        static readonly string[] jointNames =
        {
            "top", "heart", "front", "back", "nape", "eye", "hip", "head", "tip00", "tip01", "tip02", "tip03", "tip04", "tip10", "tip11", "tip12", "tip13", "tip14",
            "palm0", "palm1", "normal0", "normal1", "wrist0", "wrist1", "elbow0", "elbow1", "shoulder0", "shoulder1", "foot0", "foot1"
        };

        /// <summary>Points in a row of the table.</summary>
        const int Wide = 512;

        /// <summary>A net as its facets: corners not shared, and for each which points make its facet and lie across its sides.</summary>
        sealed class Cut
        {
            public Vector3[] Corners, Across, Ridges;
            public Vector4[] About;
            public int[] Solid, Glass;
        }

        /// <summary>First row of a net's first pose, rows of one pose.</summary>
        readonly int[] first = new int[Nets], rows = new int[Nets];

        readonly Cut[] cuts = new Cut[Nets];

        /// <summary>Where the feet (or a lying body) are on the ground in each pose: middle across and along, half breadth, half length.</summary>
        readonly Vector4[][] ground = new Vector4[Nets][];

        Vector4[] table;
        int height;

        /// <summary>Joints of each pose, then of the child, metres from the ground.</summary>
        Vector3[][] joints;

        /// <summary>Joints of the hand by name for each of its poses (open, shut, limp).</summary>
        public Dictionary<string, Vector3>[] HandJoints { get; private set; }

        Texture2D shape;
        readonly Mesh[] mesh = new Mesh[Nets];
        Material solid, hollow, glass;
        static readonly int ShapeId = Shader.PropertyToID("_PnShape"), SrcId = Shader.PropertyToID("_Src"), DstId = Shader.PropertyToID("_Dst"), DepthId = Shader.PropertyToID("_Depth"),
            CullId = Shader.PropertyToID("_Cull"), GlassId = Shader.PropertyToID("_Glass");

        public override void Prepare(GraphContext ctx)
        {
            byte[] file = ctx.Bytes(Path);
            if (file == null) return;
            int length = BitConverter.ToInt32(file, 0), start = 4 + length;
            Head head = JsonConvert.DeserializeObject<Head>(System.Text.Encoding.UTF8.GetString(file, 4, length));
            joints = new Vector3[head.poses.Length + 1][];
            for (int p = 0; p <= head.poses.Length; p++)
            {
                Dictionary<string, float[]> at = head.places[p < head.poses.Length ? head.poses[p] : "child"];
                joints[p] = new Vector3[jointNames.Length];
                for (int j = 0; j < jointNames.Length; j++)
                {
                    if (at.TryGetValue(jointNames[j], out float[] v)) joints[p][j] = new Vector3(v[0], v[1], v[2]);
                }
            }

            HandJoints = new Dictionary<string, Vector3>[head.hand.poses.Length];
            for (int p = 0; p < HandJoints.Length; p++)
            {
                HandJoints[p] = new Dictionary<string, Vector3>(StringComparer.Ordinal);
                foreach (KeyValuePair<string, float[]> j in head.hand.joints[head.hand.poses[p]]) HandJoints[p][j.Key] = new Vector3(j.Value[0], j.Value[1], j.Value[2]);
            }

            List<Vector4> all = new List<Vector4>(Wide * 64);
            string[] of = { "0", "1", "2", "3", "0", "1" };
            for (int n = 0; n < Slab; n++)
            {
                bool hand = n >= Hand;
                string pre = hand ? "handCut" : "cut";
                Part p = head.arrays[pre + "Pos" + of[n]], t = head.arrays[pre + "Tri" + of[n]], f = head.arrays[pre + "Facet" + of[n]], r = head.arrays[pre + "Ridge" + of[n]];
                float[][] box = hand ? head.hand.box : head.box;
                Vector3 low = new Vector3(box[0][0], box[0][1], box[0][2]), high = new Vector3(box[1][0], box[1][1], box[1][2]), size = (high - low) / 65535f;
                int poses = p.shape[0], count = p.shape[1], facets = t.shape[0];
                Vector3[][] points = new Vector3[poses][];
                for (int q = 0; q < poses; q++)
                {
                    points[q] = new Vector3[count];
                    for (int i = 0; i < count; i++)
                    {
                        int a = start + p.at + 6 * (q * count + i);
                        points[q][i] = new Vector3(low.x + size.x * BitConverter.ToUInt16(file, a), low.y + size.y * BitConverter.ToUInt16(file, a + 2), low.z + size.z * BitConverter.ToUInt16(file, a + 4));
                    }
                }

                int[] tri = new int[3 * facets];
                for (int i = 0; i < tri.Length; i++) tri[i] = BitConverter.ToUInt16(file, start + t.at + 2 * i);
                byte[] facet = new byte[2 * facets], ridge = new byte[3 * facets];
                Array.Copy(file, start + f.at, facet, 0, facet.Length);
                Array.Copy(file, start + r.at, ridge, 0, ridge.Length);
                Keep(n, all, points, tri, facet, ridge);
            }

            Ground(out Vector3[] corners, out int[] sides, out byte[] what, out byte[] bright);
            Keep(Slab, all, new[] { corners }, sides, what, bright);
            table = all.ToArray();
            height = table.Length / Wide;
        }

        /// <summary>One net: its poses into the table, its facets into corners that nothing shares.</summary>
        void Keep(int n, List<Vector4> all, Vector3[][] points, int[] tri, byte[] facet, byte[] ridge)
        {
            int count = points[0].Length, facets = tri.Length / 3;
            first[n] = all.Count / Wide;
            rows[n] = (count + Wide - 1) / Wide;
            ground[n] = new Vector4[points.Length];
            for (int q = 0; q < points.Length; q++)
            {
                Vector3 low = new Vector3(9, 9, 9), high = -low;
                for (int i = 0; i < rows[n] * Wide; i++)
                {
                    Vector3 v = i < count ? points[q][i] : Vector3.zero;
                    all.Add(v);
                    if (i >= count || v.y > 0.30f) continue;
                    low = Vector3.Min(low, v);
                    high = Vector3.Max(high, v);
                }

                ground[n][q] = high.x < low.x ? new Vector4(0, 0, 0.2f, 0.2f) : new Vector4(0.5f * (low.x + high.x), 0.5f * (low.z + high.z), 0.5f * (high.x - low.x), 0.5f * (high.z - low.z));
            }

            // who lies across each side: the third point of the neighbour
            Dictionary<int, int> across = new Dictionary<int, int>(tri.Length);
            for (int t = 0; t < facets; t++)
            {
                for (int k = 0; k < 3; k++) across[tri[3 * t + (k + 1) % 3] * 4096 + tri[3 * t + (k + 2) % 3]] = tri[3 * t + k];
            }

            Cut c = new Cut { Corners = new Vector3[tri.Length], Across = new Vector3[tri.Length], Ridges = new Vector3[tri.Length], About = new Vector4[tri.Length] };
            List<int> solidOnes = new List<int>(tri.Length), glassOnes = new List<int>();
            for (int t = 0; t < facets; t++)
            {
                Vector3 opposite = default;
                for (int k = 0; k < 3; k++) opposite[k] = across.TryGetValue(tri[3 * t + (k + 2) % 3] * 4096 + tri[3 * t + (k + 1) % 3], out int o) ? o : -1;
                for (int k = 0; k < 3; k++)
                {
                    int i = 3 * t + k;
                    c.Corners[i] = new Vector3(tri[3 * t], tri[3 * t + 1], tri[3 * t + 2]);
                    c.Across[i] = opposite;
                    c.Ridges[i] = new Vector3(ridge[3 * t], ridge[3 * t + 1], ridge[3 * t + 2]) / 255f;
                    c.About[i] = new Vector4(k, facet[2 * t], facet[2 * t + 1] / 255f, t);
                    ((facet[2 * t] & 4) != 0 ? glassOnes : solidOnes).Add(i);
                }
            }

            c.Solid = solidOnes.ToArray();
            c.Glass = glassOnes.ToArray();
            cuts[n] = c;
        }

        /// <summary>A slab of six sides, a little broader above than below: eighteen facets, its rim lit.</summary>
        static void Ground(out Vector3[] points, out int[] tri, out byte[] facet, out byte[] ridge)
        {
            points = new Vector3[13];
            for (int i = 0; i < 6; i++)
            {
                float a = Mathf.PI / 3 * i;
                points[i] = new Vector3(Mathf.Cos(a), -0.001f, Mathf.Sin(a));
                points[6 + i] = new Vector3(0.84f * Mathf.Cos(a), -0.055f, 0.84f * Mathf.Sin(a));
            }

            points[12] = new Vector3(0.16f, -0.004f, -0.12f);
            int[] sides = new int[18 * 3];
            byte[] what = new byte[18 * 2], bright = new byte[18 * 3];
            int n = 0;
            void Facet(int a, int b, int c, int ra, int rc)
            {
                sides[3 * n] = a;
                sides[3 * n + 1] = b;
                sides[3 * n + 2] = c;
                what[2 * n] = 3;
                what[2 * n + 1] = 255;
                bright[3 * n] = (byte)ra;
                bright[3 * n + 2] = (byte)rc;
                n++;
            }

            for (int i = 0; i < 6; i++)
            {
                int j = (i + 1) % 6;
                Facet(12, j, i, 255, 0);
                Facet(i, j, 6 + j, 0, 255);
                Facet(i, 6 + j, 6 + i, 0, 0);
            }

            tri = sides;
            facet = what;
            ridge = bright;
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (table == null) return;
            shape = new Texture2D(Wide, height, TextureFormat.RGBAFloat, false, true) { name = "PersonShapes", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            shape.SetPixelData(table, 0);
            shape.Apply(false, true);
            table = null;
            for (int n = 0; n < Nets; n++)
            {
                Cut c = cuts[n];
                mesh[n] = new Mesh { name = "PersonNet" + n, indexFormat = IndexFormat.UInt16 };
                mesh[n].SetVertices(c.Corners);
                mesh[n].SetUVs(0, c.About);
                mesh[n].SetUVs(1, c.Across);
                mesh[n].SetUVs(2, c.Ridges);
                mesh[n].subMeshCount = c.Glass.Length > 0 ? 2 : 1;
                mesh[n].SetTriangles(c.Solid, 0, false);
                if (c.Glass.Length > 0) mesh[n].SetTriangles(c.Glass, 1, false);
                mesh[n].bounds = new Bounds(new Vector3(0, 1, 0), new Vector3(4, 4, 4));
                mesh[n].UploadMeshData(true);
                cuts[n] = null;
            }

            Shader shader = Shader.Find("Why/PnBody");
            Material One(string name, int queue, BlendMode src, BlendMode dst, bool depth, CullMode cull, int kind)
            {
                Material m = new Material(shader) { name = name, renderQueue = (int)RenderQueue.Geometry + queue };
                m.SetTexture(ShapeId, shape);
                m.SetFloat(SrcId, (float)src);
                m.SetFloat(DstId, (float)dst);
                m.SetFloat(DepthId, depth ? 1 : 0);
                m.SetFloat(CullId, (float)cull);
                m.SetFloat(GlassId, kind);
                return m;
            }

            solid = One("PersonFacets", 10, BlendMode.One, BlendMode.Zero, true, CullMode.Back, 0);
            // the far side of a skull first: it shows faintly through the near one and hides what comes after behind the head
            hollow = One("PersonGlassBack", 14, BlendMode.One, BlendMode.One, true, CullMode.Front, 2);
            glass = One("PersonGlass", 19, BlendMode.One, BlendMode.OneMinusSrcAlpha, false, CullMode.Back, 1);
            PersonMind.Make();
            Now = this;
        }

        /// <summary>Somebody more, who is not there yet.</summary>
        public PersonFigure Add(string name, int net, Transform under)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(under, false);
            MeshRenderer r = Renderer(go, net);
            bool hand = net == Hand || net == HandCoarse;
            PersonFigure figure = new PersonFigure(this, go, r, net);
            if (!hand)
            {
                GameObject slab = new GameObject("Slab");
                slab.transform.SetParent(go.transform, false);
                figure.Slab = Renderer(slab, Slab);
                figure.Mind = new PersonMind(go.transform);
            }

            go.SetActive(false);
            return figure;
        }

        MeshRenderer Renderer(GameObject go, int net)
        {
            go.AddComponent<MeshFilter>().sharedMesh = mesh[net];
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            // a third material draws the glass of the head once more
            r.sharedMaterials = mesh[net].subMeshCount > 1 ? new[] { solid, hollow, glass } : new[] { solid };
            Plain(r);
            return r;
        }

        internal static void Plain(MeshRenderer r)
        {
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        internal void Draw(PersonFigure of, int net) => of.Renderer.GetComponent<MeshFilter>().sharedMesh = mesh[net];

        internal int Row(int net, int pose) => first[net] + rows[net] * pose;

        internal Vector4 Footing(int net, int pose) => ground[net][net == Child ? 0 : pose];

        internal Vector3 Joint(int net, int pose, PersonJoint j) => joints[net == Child ? joints.Length - 1 : pose][(int)j];

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }

    /// <summary>Somebody on the stage: where they stand, in what pose, how bright. Written to its renderers once a frame while it is seen.</summary>
    public sealed class PersonFigure
    {
        static readonly int RowsId = Shader.PropertyToID("_Rows"), MixId = Shader.PropertyToID("_Mix"), LookId = Shader.PropertyToID("_Look"),
            HeartId = Shader.PropertyToID("_Heart"), HereId = Shader.PropertyToID("_Here");

        readonly PersonBodies of;
        readonly GameObject go;
        public readonly MeshRenderer Renderer;
        public int Net { get; private set; }

        /// <summary>The slab they stand on and the mind in their head; a hand has neither.</summary>
        internal MeshRenderer Slab;

        public PersonMind Mind { get; internal set; }

        /// <summary>Where they stand, metres of the stage (y up from the water: someone on the ground beside it stands at -.93); degrees turned to the right.</summary>
        public Vector3 Place = new Vector3(0, -PersonLaw.Belt, 0);

        public float Yaw;

        /// <summary>A hand is turned every way, and the left one is the right one's mirror image.</summary>
        public Quaternion Turn = Quaternion.identity;

        public bool Left;

        /// <summary>As large as a grown person (1), or smaller.</summary>
        public float Size = 1;

        /// <summary>Four poses and how much of each.</summary>
        public readonly int[] Pose = new int[4];

        public Vector4 Mix = new Vector4(1, 0, 0, 0);

        /// <summary>
        /// How bright; the edge; how much is there (below 1 the facets come together one after another); how far the facets stand apart (somebody
        /// who only could be there); the radius of the light of what stays, of the gold in its middle, and how much it shines.
        /// </summary>
        public float Light = 1, Edge = 1, Here = 1, Apart, Pool, Gold, Inner = 1;

        public bool Shown;

        /// <summary>Goes dark toward the ground: whoever only stands by.</summary>
        public bool Dusk;
        public float Seed;

        internal PersonFigure(PersonBodies of, GameObject go, MeshRenderer renderer, int net)
        {
            this.of = of;
            this.go = go;
            Renderer = renderer;
            Net = net;
        }

        /// <summary>Draws them with a finer or a coarser net.</summary>
        public void Use(int net)
        {
            if (net == Net) return;
            Net = net;
            of.Draw(this, net);
        }

        public void Stand(PersonPose pose)
        {
            Pose[0] = (int)pose;
            Mix = new Vector4(1, 0, 0, 0);
        }

        /// <summary>A joint in metres of the body, y from its ground.</summary>
        public Vector3 Own(PersonJoint j)
        {
            Vector3 p = Vector3.zero;
            for (int k = 0; k < 4; k++)
            {
                if (Mix[k] > 0.001f) p += Mix[k] * of.Joint(Net, Pose[k], j);
            }

            return p;
        }

        /// <summary>A joint in metres of the stage.</summary>
        public Vector3 At(PersonJoint j) => Place + Quaternion.Euler(0, Yaw, 0) * (Own(j) * Size);

        /// <summary>How their head is turned, in the body: its +z is where they look. The head itself is level a little above the line to the eye.</summary>
        Quaternion Looking()
        {
            Vector3 head = Own(PersonJoint.Head), up = (Own(PersonJoint.Top) - head).normalized, to = Own(PersonJoint.Eye) - head;
            to = (to - up * Vector3.Dot(to, up)).normalized;
            Quaternion level = Quaternion.AngleAxis(-9, Vector3.Cross(up, to));
            return Quaternion.LookRotation(level * to, level * up);
        }

        /// <summary>Where they look, on the stage, of length 1.</summary>
        public Vector3 Forward => Quaternion.Euler(0, Yaw, 0) * (Looking() * Vector3.forward);

        /// <summary>The middle of their brow, metres of the stage: there what they think of leaves them.</summary>
        public Vector3 Brow => Place + Quaternion.Euler(0, Yaw, 0) * ((Own(PersonJoint.Head) + Looking() * new Vector3(0, 0.046f, 0.090f)) * Size);

        /// <summary>The way something of them faces, on the stage.</summary>
        public Vector3 Way(PersonJoint j) => Quaternion.Euler(0, Yaw, 0) * Own(j).normalized;

        /// <summary>It is drawn at the moment.</summary>
        public bool Seen => go.activeSelf;

        internal void Write(float breath)
        {
            bool on = Shown && Light > 0.002f && Here > 0.002f;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            bool hand = Slab == null;
            Vector3 heart = hand ? new Vector3(0, 0.004f, 0) : Own(PersonJoint.Heart);
            int poses = Net == PersonBodies.Child ? 0 : 1;
            if (Place != place || Yaw != yaw || Size != size || Turn != turn || Left != left)
            {
                Transform t = go.transform;
                t.localPosition = place = Place;
                yaw = Yaw;
                turn = Turn;
                t.localRotation = hand ? Turn : Quaternion.Euler(0, yaw, 0);
                size = Size;
                left = Left;
                t.localScale = new Vector3(Left ? -Size : Size, Size, Size);
            }

            Vector4 rows = new Vector4(of.Row(Net, Pose[0] * poses), of.Row(Net, Pose[1] * poses), of.Row(Net, Pose[2] * poses), of.Row(Net, Pose[3] * poses));
            body.Tell(0, RowsId, rows);
            body.Tell(1, MixId, Mix);
            body.Tell(2, LookId, new Vector4(Light, Edge, Pool / Size, Inner));
            body.Tell(3, HeartId, new Vector4(heart.x, heart.y, heart.z, hand ? 2 : Dusk ? 1 : 0));
            body.Tell(4, HereId, new Vector4(Here, Seed, Apart, breath));
            body.Write(Renderer);
            if (hand) return;

            Vector4 foot = default;
            for (int k = 0; k < 4; k++)
            {
                if (Mix[k] > 0.001f) foot += Mix[k] * of.Footing(Net, Pose[k]);
            }

            if (foot != stood)
            {
                stood = foot;
                Transform s = Slab.transform;
                // somebody who lies has a longer one than somebody who stands
                float broad = Mathf.Max(0.30f, 1.14f * foot.z + 0.07f), deep = Mathf.Max(0.24f, 1.14f * foot.w + 0.09f);
                s.localPosition = new Vector3(foot.x, 0, foot.y);
                s.localScale = new Vector3(broad, 1, deep);
            }

            int flat = of.Row(PersonBodies.Slab, 0);
            slab.Tell(0, RowsId, new Vector4(flat, flat, flat, flat));
            slab.Tell(1, MixId, new Vector4(1, 0, 0, 0));
            slab.Tell(2, LookId, new Vector4(Light, Edge, 0, 0));
            slab.Tell(3, HeartId, Vector4.zero);
            slab.Tell(4, HereId, new Vector4(Here, Seed + 0.5f, Apart, 0));
            slab.Write(Slab);
            Mind.Write(Own(PersonJoint.Head), Looking(), Net == PersonBodies.Child ? 0.70f : 1, Size, Pool, Gold, Inner * Here, Light * Here * (1 - 0.6f * Apart), Seed);
        }

        Vector3 place = new Vector3(float.NaN, 0, 0);
        float yaw, size;
        Quaternion turn;
        bool left;
        Vector4 stood;
        readonly Told body = new Told(), slab = new Told();

        /// <summary>Only what has changed goes to the renderer: most of those who are there stand still.</summary>
        sealed class Told
        {
            readonly Vector4[] was = new Vector4[5];
            readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
            int spoken;
            bool news;

            public void Tell(int k, int id, Vector4 v)
            {
                if (was[k] == v && spoken > k) return;
                was[k] = v;
                spoken = Mathf.Max(spoken, k + 1);
                block.SetVector(id, v);
                news = true;
            }

            public void Write(MeshRenderer r)
            {
                if (!news) return;
                news = false;
                r.SetPropertyBlock(block);
            }
        }
    }
}
