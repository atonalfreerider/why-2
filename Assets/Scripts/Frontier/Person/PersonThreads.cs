using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What made somebody, and the ways of money outside the river. The five causes are roots: cut limbs like those of the Tree, each as thick
    /// as its share, that come up from below and behind them into the foot of the neck; quiet until one asks, then lit, with their names. The
    /// ways of money are thin strips of light (PN_THREADS in PnRiver.shader).
    /// </summary>
    public sealed class PersonThreads : GraphLayer
    {
        public override int Order => 87;

        public static PersonThreads Now { get; private set; }

        const int Ways = 64, Rows = 6, Pieces = 44;

        /// <summary>What explains how far somebody gets, from top to bottom: its part of 96, and what it is made of.</summary>
        static readonly (string name, int part, int tier)[] made = { ("luck", 27, 2), ("schooling", 8, 2), ("genes", 24, 1), ("parents", 10, 0), ("birthplace", 27, 0) };

        public const int Causes = 5;

        public static string Cause(int i) => made[i].name;

        readonly Vector4[] table = new Vector4[Ways * Rows];
        Texture2D texture;
        Material material;
        MeshRenderer drawn;
        int ways, used;
        static readonly int ThreadId = Shader.PropertyToID("_PnThread");

        /// <summary>Where each root ends, on the stage, for its name; and for words that must not lie on them, how brightly they show.</summary>
        internal readonly Vector3[] End = new Vector3[Causes];

        /// <summary>Where the side twig of each ends: names keep off these too.</summary>
        internal readonly Vector3[] Twig = new Vector3[Causes];

        internal float Shows { get; private set; }

        /// <summary>How far the one who stands there has been asked about, 0 to 1.</summary>
        internal float Asked => shown;

        /// <summary>Whether what made them was asked for, how far it has come, and for whom it was asked.</summary>
        bool asked;
        float shown;
        PersonSelf whose;

        /// <summary>A press on the name of what made them: it comes, or goes again.</summary>
        public void Press() => asked = !asked;

        Vector3[] place;
        Vector4[] first, second;
        Color[] colour;
        readonly float[] lit = new float[Causes];
        readonly int[] from = new int[Causes + 1];
        Transform roots;
        Mesh rootMesh;

        /// <summary>The way to the upper left of the first view, level: from where the Tree stands.</summary>
        static readonly Vector3 Back = new Vector3(0.53f, 0, -0.85f);

        /// <summary>Where all of them go into the neck, from the middle of the mind of a grown one.</summary>
        public static readonly Vector3 Into = new Vector3(0.02f, -0.64f, -0.10f);

        public override void Prepare(GraphContext ctx)
        {
            List<Vector3> at = new List<Vector3>();
            List<Vector4> a = new List<Vector4>(), b = new List<Vector4>();
            void Face(Vector3 p, Vector3 q, Vector3 r, Vector3 turns, float chance)
            {
                at.Add(p);
                at.Add(q);
                at.Add(r);
                a.Add(new Vector4(1, 0, 0, 0.25f));
                a.Add(new Vector4(0, 1, 0, 0.25f));
                a.Add(new Vector4(0, 0, 1, 0.25f));
                Vector4 t = new Vector4(turns.x, turns.y, turns.z, chance);
                b.Add(t);
                b.Add(t);
                b.Add(t);
            }

            // a limb along a curve, six flat sides, thinner toward its far end
            void Limb(Vector3 p0, Vector3 p1, Vector3 p2, Vector3 p3, float thick, float tip, int pieces, int seed)
            {
                const int sides = 6;
                Vector3[] last = new Vector3[sides], ring = new Vector3[sides];
                for (int k = 0; k <= pieces; k++)
                {
                    float t = k / (float)pieces, u = 1 - t;
                    Vector3 c = u * u * u * p0 + 3 * u * u * t * p1 + 3 * u * t * t * p2 + t * t * t * p3;
                    Vector3 way = (3 * u * u * (p1 - p0) + 6 * u * t * (p2 - p1) + 3 * t * t * (p3 - p2)).normalized;
                    // cut wood does not run smoothly: a kink at every joint
                    if (k > 0 && k < pieces) c += 0.6f * thick * new Vector3(PersonLaw.Bell(PersonLaw.Chance(seed * 31 + k, 5)), PersonLaw.Bell(PersonLaw.Chance(seed * 31 + k, 6)), 0);
                    Vector3 x = Vector3.Cross(way, Vector3.right).normalized, y = Vector3.Cross(way, x);
                    float r = Mathf.Lerp(tip, thick, t * t * (3 - 2 * t));
                    for (int j = 0; j < sides; j++)
                    {
                        float turn = (j + 0.25f * k) * 2 * Mathf.PI / sides;
                        ring[j] = c + r * (Mathf.Cos(turn) * x + Mathf.Sin(turn) * y);
                    }

                    if (k > 0)
                    {
                        for (int j = 0; j < sides; j++)
                        {
                            int n = (j + 1) % sides;
                            float own = PersonLaw.Chance(seed * 97 + k * 7 + j, 9);
                            Face(last[j], last[n], ring[j], new Vector3(0, 1, 0), own);
                            Face(last[n], ring[n], ring[j], new Vector3(0, 0, 1), own);
                        }
                    }

                    ring.CopyTo(last, 0);
                }
            }

            for (int i = 0; i < Causes; i++)
            {
                from[i] = at.Count;
                float share = made[i].part / 96f, thick = 0.012f + 0.21f * share * 0.72f;
                float down = Mathf.Deg2Rad * (2 + 14 * i), reach = i % 2 == 0 ? 1.12f : 0.90f;
                Vector3 far = Into + reach * (Mathf.Cos(down) * Back + Mathf.Sin(down) * Vector3.down);
                // each ends just under the cut of the neck, coming up to it: no end of one bulges out behind the neck
                Vector3 end = Into + new Vector3(0.022f * (i - 2), -thick - 0.02f * (i % 2), 0.012f * (2 - i));
                Vector3 near = end + new Vector3(0, -0.22f, -0.03f), middle = Vector3.Lerp(far, Into, 0.42f) + new Vector3(0, -0.08f, 0);
                Limb(far, middle, near, end, 0.8f * thick, 0.25f * thick, 9, i);
                // one rootlet off each
                Vector3 off = Vector3.Lerp(far, middle, 0.75f);
                Twig[i] = off + new Vector3(0, -0.13f, 0) + 0.22f * Back;
                Limb(Twig[i], off + new Vector3(0, -0.08f, 0) + 0.12f * Back, off + new Vector3(0, -0.03f, 0), off, 0.50f * thick, 0.10f * thick, 5, i + 11);
                End[i] = far;
                lit[i] = -1;
            }

            from[Causes] = at.Count;
            place = at.ToArray();
            first = a.ToArray();
            second = b.ToArray();
            colour = new Color[place.Length];
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (PersonRoot.Stage == null) return;
            Vector3[] v = new Vector3[Ways * Pieces * 2];
            int[] tri = new int[Ways * (Pieces - 1) * 6];
            int t = 0;
            for (int i = 0; i < Ways; i++)
            {
                for (int k = 0; k < Pieces; k++)
                {
                    int at = (i * Pieces + k) * 2;
                    v[at] = new Vector3(i, k / (Pieces - 1f), -1);
                    v[at + 1] = new Vector3(i, k / (Pieces - 1f), 1);
                    if (k == Pieces - 1) continue;
                    tri[t++] = at;
                    tri[t++] = at + 1;
                    tri[t++] = at + 2;
                    tri[t++] = at + 2;
                    tri[t++] = at + 1;
                    tri[t++] = at + 3;
                }
            }

            Mesh m = new Mesh { name = "PersonThreads", indexFormat = IndexFormat.UInt16 };
            m.SetVertices(v);
            m.SetTriangles(tri, 0, false);
            m.bounds = new Bounds(new Vector3(0, 0, 3), new Vector3(60, 30, 60));
            m.UploadMeshData(true);
            texture = new Texture2D(Ways, Rows, TextureFormat.RGBAFloat, false, true) { name = "PersonThreads", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            material = new Material(Shader.Find("Why/PnRiver")) { name = "Threads" };
            material.EnableKeyword("PN_THREADS");
            material.SetTexture(ThreadId, texture);
            GameObject go = new GameObject("Threads");
            go.transform.SetParent(PersonRoot.Stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = m;
            drawn = go.AddComponent<MeshRenderer>();
            drawn.sharedMaterial = material;
            drawn.shadowCastingMode = ShadowCastingMode.Off;
            drawn.receiveShadows = false;
            rootMesh = new Mesh { name = "PersonRoots", indexFormat = IndexFormat.UInt32 };
            rootMesh.MarkDynamic();
            rootMesh.SetVertices(place);
            rootMesh.SetUVs(0, first);
            rootMesh.SetUVs(1, second);
            rootMesh.SetColors(colour);
            int[] all = new int[place.Length];
            for (int i = 0; i < all.Length; i++) all[i] = i;
            rootMesh.SetTriangles(all, 0, false);
            rootMesh.bounds = new Bounds(Vector3.zero, new Vector3(20, 20, 20));
            Material wood = new Material(Shader.Find("Why/PnAgent")) { name = "PersonRoots", renderQueue = (int)RenderQueue.Geometry + 17 };
            wood.SetFloat("_Src", (float)BlendMode.One);
            wood.SetFloat("_Dst", (float)BlendMode.Zero);
            wood.SetFloat("_Depth", 1);
            GameObject under = new GameObject("Roots");
            under.transform.SetParent(PersonRoot.Stage, false);
            under.AddComponent<MeshFilter>().sharedMesh = rootMesh;
            MeshRenderer wooden = under.AddComponent<MeshRenderer>();
            wooden.sharedMaterial = wood;
            PersonRoot.Plain(wooden);
            roots = under.transform;
            roots.gameObject.SetActive(false);
            asked = false;
            shown = 0;
            // for pictures: causes=1 is a press on the name
            FrontierShots.Setting("causes", v => (asked, whose) = (v != "0", PersonState.Self));
            Now = this;
        }

        /// <summary>One more way for this frame, bent by its two middle places: money that runs along it from the first to the last. upto: how far it has come, 0 to 1.</summary>
        public void Way(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, float light, float thick, float chance, float upto = 1.1f, float kind = 1f)
        {
            if (ways >= Ways || light <= 0.002f) return;
            Set(ways++, a, b, c, d, colour, light, thick, kind, chance, upto);
        }

        void Set(int i, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, float light, float thick, float kind, float chance, float upto)
        {
            table[i] = a;
            table[Ways + i] = b;
            table[2 * Ways + i] = c;
            table[3 * Ways + i] = d;
            table[4 * Ways + i] = new Vector4(colour.r, colour.g, colour.b, light);
            table[5 * Ways + i] = new Vector4(thick, kind, chance, upto);
        }

        /// <summary>The roots under the one: where they stand, and how much light is in each.</summary>
        void Roots(PersonCast.One o, float on, float quiet)
        {
            roots.localPosition = o.Up.Place;
            bool news = false;
            for (int i = 0; i < Causes; i++)
            {
                // they light one after the other as they are asked for
                // upright their names have room only where one looks at who stands here: elsewhere they stay quiet
                float asks = PersonRoot.Upright && FrontierState.Lens != Lens.People ? 0 : Mathf.SmoothStep(0, 1, Mathf.Clamp01(shown * 1.6f - 0.12f * i));
                float light = Mathf.Round(on * Mathf.Lerp(quiet, 1, asks) * 128) / 128;
                if (lit[i] == light) continue;
                lit[i] = light;
                news = true;
                int tier = made[i].tier;
                Color c = (tier == 0 ? GraphStyle.Matter : tier == 1 ? GraphStyle.Life : GraphStyle.Humans) * 0.92f + new Color(0.04f, 0.04f, 0.04f);
                c.a = light;
                for (int v = from[i]; v < from[i + 1]; v++) colour[v] = c;
            }

            if (news) rootMesh.SetColors(colour);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null || PersonCast.Now == null || !PersonRoot.Stage.gameObject.activeSelf) return;
            PersonCast.One o = PersonCast.Now.Two[0];
            // another one stands there: nothing has been asked about them
            if (whose != PersonState.Self) (asked, whose) = (false, PersonState.Self);
            shown = Mathf.MoveTowards(shown, asked ? 1 : 0, GraphTime.Delta / 1.2f);
            // there from the first, quiet; where one looks elsewhere they step back
            float on = o.Self == null || !o.Self.Work.Person || PersonDrivesLayer.CleanMode ? 0 : o.There * PersonRoot.Came(2.2f, 3.4f) * PersonRoot.At(1, 0.35f, 0.25f, 0.2f, 0.6f) * (1 - 0.5f * Mathf.SmoothStep(0, 1, o.Asleep))
                * (1 - PersonRoot.Two) * PersonRoot.Ground * PersonRoot.Show.x;
            Shows = on * shown;
            if (roots.gameObject.activeSelf != on > 0.01f) roots.gameObject.SetActive(on > 0.01f);
            if (on > 0.01f) Roots(o, on, 0.22f);
            if (drawn.enabled != ways > 0) drawn.enabled = ways > 0;
            if (ways > 0 || used > 0)
            {
                for (int i = ways; i < Ways; i++) table[4 * Ways + i] = Vector4.zero;
                texture.SetPixelData(table, 0);
                texture.Apply(false, false);
            }

            used = ways;
            ways = 0;
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
