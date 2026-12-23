using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What rises from somebody and is counted in points (PnVapour.shader): money no body can hold, as golden points in a ring over the head;
    /// what they post, as vapour that climbs to its views and rains back; and, where one asks who sees them, the sky of everybody who is seen.
    /// </summary>
    public sealed class PersonSkyLayer : GraphLayer
    {
        public override int Order => 87;

        public static PersonSkyLayer Now { get; private set; }

        /// <summary>Points in the one mesh all of these are drawn with.</summary>
        const int Points = 46000, PointsPhone = 15400, Worn = 2600, WornPhone = 1000;

        /// <summary>A golden ring needs up to four times the mesh, the sky five times.</summary>
        const int GoldParts = 4, SkyParts = 5;

        sealed class Part
        {
            public MeshRenderer Drawn;
            public Material Material;
            public Vector4 At, Src, Look, More;

            public void Show(bool on)
            {
                if (Drawn.enabled != on) Drawn.enabled = on;
                if (!on) return;
                Material.SetVector(AtId, At);
                Material.SetVector(SrcId, Src);
                Material.SetVector(LookId, Look);
                Material.SetVector(MoreId, More);
            }
        }

        static readonly int AtId = Shader.PropertyToID("_At"), SrcId = Shader.PropertyToID("_Src"), LookId = Shader.PropertyToID("_Look"), MoreId = Shader.PropertyToID("_More"), FameId = Shader.PropertyToID("_PnFame"), HueId = Shader.PropertyToID("_Hue"), RimRId = Shader.PropertyToID("_RimR"), RimLId = Shader.PropertyToID("_RimL"), TipId = Shader.PropertyToID("_PnTip");
        readonly Vector4[] tips = new Vector4[10];

        readonly Part[] gold = new Part[2 * GoldParts], sky = new Part[SkyParts];
        Part plume, post, wear, haze;
        Mesh mesh;
        int points;
        float many;
        readonly float[] shown = new float[2];

        /// <summary>For words that must not lie on it: the middle of the golden ring over the first of two, and its radius; 0 without one.</summary>
        internal Vector3 GoldAt { get; private set; }
        internal float GoldRadius { get; private set; }

        /// <summary>One point stands for so many accounts.</summary>
        public static int Each => PersonRoot.Phone ? 3000 : 1000;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (PersonRoot.Stage == null) return;
            points = PersonRoot.Phone ? PointsPhone : Points;
            mesh = Loose(points);
            for (int i = 0; i < gold.Length; i++) gold[i] = Make("Gold", "PN_RING");
            for (int i = 0; i < sky.Length; i++) sky[i] = Make("Seen", "PN_STARS");
            plume = Make("Posts", "PN_POST");
            post = Make("Post", "PN_POST");
            wear = Make("Wear", "PN_WEAR");
            wear.Drawn.GetComponent<MeshFilter>().sharedMesh = Loose(PersonRoot.Phone ? WornPhone : Worn);
            haze = Make("Haze", "PN_HAZE");
            haze.Drawn.GetComponent<MeshFilter>().sharedMesh = Loose(2);
            Fame();
            shown[0] = shown[1] = 0;
            Now = this;
        }

        /// <summary>So many loose points: each corner knows only its number.</summary>
        static Mesh Loose(int many)
        {
            Vector3[] v = new Vector3[many * 3];
            int[] t = new int[many * 3];
            for (int i = 0; i < v.Length; i++)
            {
                v[i] = new Vector3(i / 3, i % 3, 0);
                t[i] = i;
            }

            Mesh m = new Mesh { name = "PersonPoints", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(v);
            m.SetTriangles(t, 0, false);
            m.bounds = new Bounds(new Vector3(0, 3, 2), new Vector3(60, 40, 60));
            m.UploadMeshData(true);
            return m;
        }

        Part Make(string name, string what)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(PersonRoot.Stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            Material m = new Material(Shader.Find("Why/PnVapour")) { name = name };
            m.EnableKeyword(what);
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = m;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.enabled = false;
            return new Part { Drawn = r, Material = m };
        }

        /// <summary>How many accounts have more followers than so many, as the shader reads it: from the most to the fewest, one step beyond the counted ones.</summary>
        void Fame()
        {
            double[][] a = PersonState.Net.Seen.accounts;
            Vector4[] t = new Vector4[12];
            int n = Mathf.Min(a.Length, 10);
            for (int i = 0; i < n; i++)
            {
                double[] x = a[a.Length - 1 - i];
                t[i + 1] = new Vector4((float)System.Math.Log10(x[1] / Each), (float)System.Math.Log10(x[0]), 0, 0);
            }

            many = (float)(a[0][1] / Each);

            // above the last count the same slope goes on to one tenth of a point
            float slope = (t[1].y - t[2].y) / (t[1].x - t[2].x);
            t[0] = new Vector4(-1, t[1].y + slope * (-1 - t[1].x), 0, 0);
            for (int i = n + 1; i < 12; i++) t[i] = t[n] + new Vector4(0.001f * (i - n), 0, 0, 0);
            foreach (Part p in sky) p.Material.SetVectorArray(FameId, t);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null || PersonCast.Now == null || !PersonRoot.Stage.gameObject.activeSelf) return;
            float dt = GraphTime.Delta, yaw = rig.Pose.Yaw * Mathf.Deg2Rad;
            for (int i = 0; i < 2; i++) Ring(i, PersonCast.Now.Two[i], new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw)), dt);
            Posts();
            Wears();
            Sky();
        }

        /// <summary>What wears the moat down, seen at work on both hands: where one asks why so much stays, and a little of it from close by.</summary>
        void Wears()
        {
            PersonCast cast = PersonCast.Now;
            PersonCast.One o = cast.Two[0];
            ChainField.Moat m = o.Self?.Work.Moat;
            int by = m == null || !o.Self.Work.Person || o.Self.Owns ? 0 : m.by == "technology" ? 1 : m.by == "environment" ? 2 : m.by == "rivals" ? 3 : m.by == "rules" ? 4 : 0;
            float on = by == 0 || PersonState.Beside != null || PersonState.Choosing ? 0 : (0.95f * PersonRoot.Door(Lens.Power) + 0.40f * cast.Mine.On) * o.There * PersonRoot.Came(3.2f, 4.4f) * (1 - o.Asleep);
            if (on > 0.01f)
            {
                float mine = cast.Mine.On;
                Vector3 r = o.Up.At(PersonJoint.RightPalm), l = o.Up.At(PersonJoint.LeftPalm);
                if (mine > 0)
                {
                    r = Vector3.Lerp(r, cast.Mine.Palm(1), mine);
                    l = Vector3.Lerp(l, cast.Mine.Palm(0), mine);
                }

                for (int f = 0; f < 10; f++)
                {
                    Vector3 tip = o.Up.At(PersonJoint.LeftTip0 + f);
                    if (mine > 0) tip = Vector3.Lerp(tip, cast.Mine.Finger(f / 5, (f + 1) % 5, 0), mine);
                    tips[f] = tip;
                }

                Vector3 rimR = cast.Moat.Rim(0, 1), rimL = cast.Moat.Rim(0, 0);
                wear.At = new Vector4(r.x, r.y, r.z, by);
                wear.Src = new Vector4(l.x, l.y, l.z, cast.Moat.Stands(0) ? 1 : 0);
                wear.Look = new Vector4(Mathf.Lerp(0.0022f, 0.0012f, mine), on, 1, 0);
                wear.More = new Vector4(Mathf.Lerp(0.50f, 0.26f, mine), Mathf.Lerp(0.115f, 0.075f, mine), 1.2f, 0);
                wear.Material.SetVector(HueId, by == 4 ? FrontierLaw.State : cast.Moat.Strongest(0));
                wear.Material.SetVector(RimRId, new Vector4(rimR.x, rimR.y, rimR.z, cast.Moat.Breadth(0, 1)));
                wear.Material.SetVector(RimLId, new Vector4(rimL.x, rimL.y, rimL.z, cast.Moat.Breadth(0, 0)));
                wear.Material.SetVectorArray(TipId, tips);
            }

            wear.Show(on > 0.01f);
        }

        /// <summary>Beyond what a body holds one golden point for what a cashier keeps in a year: a few stand like beads, many are a ring of fire.</summary>
        void Ring(int which, PersonCast.One o, Vector2 right, float dt)
        {
            double keeps = o.Self != null ? o.Keeps : 0;
            int n = PersonLaw.Points(keeps);
            // near the owner of a giant, on a wide screen, the ring reaches behind the sentence at the top: less of its light there
            // where somebody's slice is shown that is the one thing: the ring of their money waits until one asks about the money
            bool sliced = o.Self != null && o.Self.Work.Parts > 0;
            float near = 1 - PersonRoot.Hands, door = PersonRoot.At(sliced ? 0 : 1, !PersonRoot.Upright && o.Self != null && o.Self.Owns && PersonLaw.Breadth(o.Self.Flows) > 3.3f ? 0.5f : 1, sliced ? 0 : 0.55f, sliced ? 0 : 0.12f, sliced ? 0 : n < 60 ? 0.8f * (1 - PersonRoot.Two) : 0.8f);
            shown[which] = Mathf.MoveTowards(shown[which], n > 0 && o.There > 0.5f ? 1 : 0, dt / 1.6f);
            bool on = o.Self != null && n > 0 && shown[which] > 0 && near > 0.01f;
            float f = on ? Mathf.Log10(1 + n) / Mathf.Log10((float)PersonLaw.MostPoints) : 0, radius = 0.22f + 0.40f * f;
            if (which == 0) GoldRadius = on ? radius : 0;
            for (int k = 0; k < GoldParts; k++)
            {
                Part p = gold[which * GoldParts + k];
                int first = k * points;
                bool here = on && first < n;
                if (here)
                {
                    PersonFigure body = o.Body;
                    Vector3 head = body.At(PersonJoint.Head), heart = body.At(PersonJoint.Heart);
                    // an owner lies down with their river, but what nobody can hold stays where it was
                    p.At = new Vector4(head.x, (o.Self.Owns ? o.Up.At(PersonJoint.Head).y : head.y) + 0.12f + 0.30f + 0.62f * f, head.z, radius);
                    p.Src = new Vector4(heart.x, heart.y + 0.10f, heart.z, Mathf.Min(n, GoldParts * points));
                    if (which == 0) GoldAt = p.At;
                    float each = n < 60 ? 0.0075f : Mathf.Min(0.030f, Mathf.Sqrt(0.45f * 2 * Mathf.PI * radius * 0.075f / (n * Mathf.PI)));
                    // a ring of fire is thin and half as bright: it stands behind what is said of them
                    p.Look = new Vector4(each, (n < 60 ? 0.95f : 0.2f) * o.There * near * door * (PersonState.Choosing ? 0.1f : 1), PersonRoot.Came(2.8f, 4.4f) * Mathf.SmoothStep(0, 1, shown[which]) * 1.01f, first);
                    p.More = new Vector4(right.x, right.y, o.Self.Owns ? 0 : o.Asleep, 0);
                }

                p.Show(here);
            }
        }

        /// <summary>Where a cloud of their posts stands: over the light of that output.</summary>
        void Posts()
        {
            PersonSelf s = PersonState.Self;
            PersonNet.Output o = PersonState.Net.Out("content");
            PersonCast.One one = PersonCast.Now.Two[0];
            // vapour rises all the time only where posts are what this person makes; elsewhere one sees it where one sends one (at Attention)
            bool does = s != null && o != null && s.Does[o.Index] && one.Self != null && PersonState.Beside == null && s.Work.First == o.id;
            float small = does ? PersonRoot.At(0.85f, 0, 0, 0, 0.5f) * PersonRoot.Came(4.4f, 6.0f) * (1 - Mathf.SmoothStep(0, 1, PersonRoot.Near * 1.6f)) * (PersonState.Choosing ? 0.1f : 1) : 0;
            if (small > 0.01f)
            {
                // a little of it all the time: out of the head, up over its own light, and back as rain
                Vector3 from = one.Body.At(PersonJoint.Head), at = PersonWords.Light(o.Index);
                plume.At = new Vector4(at.x - from.x, 0, at.z - from.z, at.y + 0.24f);
                plume.Src = new Vector4(from.x, from.y + 0.03f, from.z, 0.40f);
                plume.Look = new Vector4(0.0016f, 0.115f * small * (1 - 0.8f * one.Asleep), 1, 0);
                plume.More = new Vector4(-1, 13, 0.50f, 0);
            }

            plume.Show(small > 0.01f);
            Part p = post;
            float since = GraphTime.Now - PersonState.PostedAt;
            float lasts = PersonSeen.Lasts;
            bool sent = s != null && one.Self != null && since > 0.7f && since < lasts + 2.6f && PersonRoot.Door(Lens.Attention) > 0.3f;
            if (sent)
            {
                Vector3 from = one.Up.At(PersonJoint.RightPalm);
                p.At = new Vector4(1.25f, 0, 0.25f, PersonLaw.Height(PersonSeen.Views));
                p.Src = new Vector4(from.x, from.y + 0.05f, from.z, 0.38f);
                p.Look = new Vector4(0.0024f, 1.1f, 1, 0);
                p.More = new Vector4(since - 0.7f, lasts, 1.9f, 0);
            }

            p.Show(sent);
        }

        /// <summary>The sky stands as broad as the picture, and a little beyond, wherever the camera has moved for them.</summary>
        void Sky()
        {
            float on = PersonRoot.Door(Lens.Attention), half = PersonRoot.SkyWide + 0.9f, middle = PersonRoot.SkyAt;
            Vector4 stands = new Vector4(middle - half, middle + half, -0.35f, 0.35f);
            for (int k = 0; k < SkyParts; k++)
            {
                bool here = on > 0.01f;
                if (here)
                {
                    sky[k].At = stands;
                    sky[k].Src = new Vector4(0, 0, 0.6f, 40);
                    sky[k].Look = new Vector4(many, on, 1, k * points);
                }

                sky[k].Show(here);
            }

            if (on > 0.01f)
            {
                haze.At = stands;
                haze.Src = new Vector4(PersonLaw.Height(35), PersonLaw.Height(180000), 0, 0);
                haze.Look = new Vector4(0, on * (PersonState.Choosing ? 0.1f : 1), 1, 0);
            }

            haze.Show(on > 0.01f);
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
