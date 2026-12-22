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
    /// The nets of the bodies: eleven poses of one grown body in three sizes, a child, a hand. Every pose lies in one table the shader reads
    /// (PnBody.shader), so a mesh knows only the numbers of its points and a body glides from pose to pose. Everybody who is there is a
    /// <see cref="PersonFigure"/>.
    /// </summary>
    public sealed class PersonBodies : GraphLayer
    {
        const string Path = "Data/frontier/person-bodies";

        public override int Order => 83;

        public override IEnumerable<string> RequiredBytes => new[] { Path };

        public static PersonBodies Now { get; private set; }

        /// <summary>The nets: three sizes of the grown body, the child, the hand in two sizes.</summary>
        public const int Fine = 0, Middle = 1, Coarse = 2, Child = 3, Hand = 4, HandCoarse = 5, Nets = 6;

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
        const int Wide = 1024;

        /// <summary>First row of a net's first pose, rows of one pose.</summary>
        readonly int[] first = new int[Nets], rows = new int[Nets];
        readonly Vector3[][] points = new Vector3[Nets][];
        readonly int[][] triangles = new int[Nets][];
        Vector4[] table;
        int height;

        /// <summary>Joints of each pose, then of the child, metres from the ground.</summary>
        Vector3[][] joints;

        /// <summary>Joints of the hand by name for each of its poses (open, shut, limp).</summary>
        public Dictionary<string, Vector3>[] HandJoints { get; private set; }

        Texture2D shape;
        readonly Mesh[] mesh = new Mesh[Nets];
        Shader shader;
        static readonly int ShapeId = Shader.PropertyToID("_PnShape");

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

            List<Vector4> all = new List<Vector4>(Wide * 260);
            string[] tri = { "tri0", "tri1", "tri2", "childTri", "handTri0", "handTri1" }, pos = { "pos0", "pos1", "pos2", "childPos", "handPos0", "handPos1" },
                nrm = { "nrm0", "nrm1", "nrm2", "childNrm", "handNrm0", "handNrm1" }, tier = { "tier0", "tier1", "tier2", "childTier", "handAlong0", "handAlong1" },
                part = { "part0", "part1", "part2", null, "handFold0", "handFold1" };
            for (int n = 0; n < Nets; n++)
            {
                Part t = head.arrays[tri[n]], p = head.arrays[pos[n]], m = head.arrays[nrm[n]], h = head.arrays[tier[n]], g = part[n] != null ? head.arrays[part[n]] : null;
                float[][] box = n >= Hand ? head.hand.box : head.box;
                Vector3 low = new Vector3(box[0][0], box[0][1], box[0][2]), high = new Vector3(box[1][0], box[1][1], box[1][2]), size = (high - low) / 65535f;
                bool posed = p.shape.Length == 3;
                int poses = posed ? p.shape[0] : 1, count = posed ? p.shape[1] : p.shape[0], corners = t.shape[0] * 3;
                triangles[n] = new int[corners];
                for (int i = 0; i < corners; i++) triangles[n][i] = BitConverter.ToUInt16(file, start + t.at + 2 * i);
                points[n] = new Vector3[count];
                for (int i = 0; i < count; i++) points[n][i] = new Vector3(i, file[start + h.at + i] / 255f, g != null ? file[start + g.at + i] / 255f : 0);
                first[n] = all.Count / Wide;
                rows[n] = (count + Wide - 1) / Wide;
                for (int q = 0; q < poses; q++)
                {
                    for (int i = 0; i < rows[n] * Wide; i++)
                    {
                        if (i >= count)
                        {
                            all.Add(default);
                            continue;
                        }

                        int a = start + p.at + 6 * (q * count + i), b = start + m.at + 3 * (q * count + i);
                        float packed = ((sbyte)file[b] + 128) * 65536f + ((sbyte)file[b + 1] + 128) * 256f + ((sbyte)file[b + 2] + 128);
                        all.Add(new Vector4(low.x + size.x * BitConverter.ToUInt16(file, a), low.y + size.y * BitConverter.ToUInt16(file, a + 2), low.z + size.z * BitConverter.ToUInt16(file, a + 4), packed));
                    }
                }
            }

            table = all.ToArray();
            height = table.Length / Wide;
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
                mesh[n] = new Mesh { name = "PersonNet" + n, indexFormat = IndexFormat.UInt16 };
                mesh[n].SetVertices(points[n]);
                mesh[n].SetTriangles(triangles[n], 0, false);
                mesh[n].bounds = new Bounds(new Vector3(0, 1, 0), new Vector3(4, 4, 4));
                mesh[n].UploadMeshData(true);
                points[n] = null;
                triangles[n] = null;
            }

            shader = Shader.Find("Why/PnBody");
            Now = this;
        }

        /// <summary>Somebody more, who is not there yet.</summary>
        public PersonFigure Add(string name, int net, Transform under)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(under, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh[net];
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            Material m = new Material(shader) { name = name };
            m.SetTexture(ShapeId, shape);
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            go.SetActive(false);
            return new PersonFigure(this, go, m, net);
        }

        internal void Draw(PersonFigure of, int net) => of.Renderer.GetComponent<MeshFilter>().sharedMesh = mesh[net];

        internal int Row(int net, int pose) => first[net] + rows[net] * pose;

        internal Vector3 Joint(int net, int pose, PersonJoint j) => joints[net == Child ? joints.Length - 1 : pose][(int)j];

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }

    /// <summary>Somebody on the stage: where they stand, in what pose, how bright. Written into its material once a frame while it is seen.</summary>
    public sealed class PersonFigure
    {
        static readonly int RowsId = Shader.PropertyToID("_Rows"), MixId = Shader.PropertyToID("_Mix"), RestId = Shader.PropertyToID("_Rest"), LookId = Shader.PropertyToID("_Look"),
            HeartId = Shader.PropertyToID("_Heart"), FromId = Shader.PropertyToID("_From"), HereId = Shader.PropertyToID("_Here");

        readonly PersonBodies of;
        readonly GameObject go;
        public readonly Material Material;
        public readonly MeshRenderer Renderer;
        public int Net { get; private set; }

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

        /// <summary>How bright; the edge; how much is there (it falls apart into its specks); the radius of what stays and how much of it shines from within.</summary>
        public float Light = 1, Edge = 1, Here = 1, Pool, Inner = 1;

        public Vector3 From = new Vector3(0.35f, 0.45f, 1);
        public bool Wet = true, Shown;

        /// <summary>Goes dark toward the ground: whoever only stands by.</summary>
        public bool Dusk;
        public float Seed;

        /// <summary>Metres one cell of a speck measures.</summary>
        public float Speck = 0.0078f;

        internal PersonFigure(PersonBodies of, GameObject go, Material material, int net)
        {
            this.of = of;
            this.go = go;
            Material = material;
            Renderer = go.GetComponent<MeshRenderer>();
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

        /// <summary>The way something of them faces, on the stage.</summary>
        public Vector3 Way(PersonJoint j) => Quaternion.Euler(0, Yaw, 0) * Own(j).normalized;

        /// <summary>It is drawn at the moment.</summary>
        public bool Seen => go.activeSelf;

        internal void Write(float breath)
        {
            bool on = Shown && Light > 0.002f && Here > 0.002f;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on) return;
            bool hand = Net >= PersonBodies.Hand;
            Vector3 heart = hand ? new Vector3(0, 0.004f, 0) : Own(PersonJoint.Heart), from = hand ? Quaternion.Inverse(Turn) * From : Quaternion.Euler(0, -Yaw, 0) * From;
            int poses = Net == PersonBodies.Child ? 0 : 1;
            if (Place != place || Yaw != yaw || Size != size || Turn != turn)
            {
                Transform t = go.transform;
                t.localPosition = place = Place;
                yaw = Yaw;
                turn = Turn;
                t.localRotation = hand ? Turn : Quaternion.Euler(0, yaw, 0);
                size = Size;
                t.localScale = new Vector3(Size, Size, Size);
            }

            Tell(0, RowsId, new Vector4(of.Row(Net, Pose[0] * poses), of.Row(Net, Pose[1] * poses), of.Row(Net, Pose[2] * poses), of.Row(Net, Pose[3] * poses)));
            Tell(1, MixId, Mix);
            // the specks are counted off on the skin as it lies at rest; with the arms behind the back it is stretched where they hang down else
            bool owns = Pose[0] == (int)PersonPose.Own || Pose[3] == (int)PersonPose.Own;
            Tell(2, RestId, new Vector4(of.Row(Net, Net < PersonBodies.Child ? (int)(owns ? PersonPose.Own : PersonPose.Stand) : 0), hand ? 1 : 0, Left ? 1 : 0, 0));
            Tell(3, LookId, new Vector4(Light, Edge, Pool / Size, Inner));
            Tell(4, HeartId, new Vector4(heart.x, heart.y, heart.z, Speck));
            Tell(5, FromId, new Vector4(from.x, from.y, from.z, Wet ? 1 : Dusk ? 0.25f : 0));
            Tell(6, HereId, new Vector4(Here, Seed, -Place.y / Size, breath));
        }

        readonly Vector4[] told = new Vector4[7];
        Vector3 place = new Vector3(float.NaN, 0, 0);
        float yaw, size;
        Quaternion turn;

        /// <summary>Only what has changed goes to the material: most of those who are there stand still.</summary>
        void Tell(int k, int id, Vector4 v)
        {
            if (told[k] == v && spoken > k) return;
            told[k] = v;
            spoken = Mathf.Max(spoken, k + 1);
            Material.SetVector(id, v);
        }

        int spoken;
    }
}
