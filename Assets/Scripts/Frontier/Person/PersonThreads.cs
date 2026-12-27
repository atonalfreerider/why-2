using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// Ways of light outside the river, drawn as thin strips (PN_THREADS in PnRiver.shader): what made somebody, five bundles that come from
    /// behind and end in the nape, one fibre a part of a hundred; and money that goes its own way to a heart, or out of a machine to many.
    /// What made somebody is not water of the river: it is not there at the first glance and comes with a press on its name.
    /// </summary>
    public sealed class PersonThreads : GraphLayer
    {
        public override int Order => 87;

        public static PersonThreads Now { get; private set; }

        const int Causes = 96, Ways = 48, All = Causes + Ways, Rows = 6, Pieces = 44;

        /// <summary>What explains how far somebody gets, from top to bottom: how many of the fibres, and what it is made of. Luck, schooling, genes, parents, birthplace.</summary>
        static readonly (int fibres, int tier)[] made = { (27, 2), (8, 2), (24, 1), (10, 0), (27, 0) };

        readonly Vector4[] table = new Vector4[All * Rows];
        readonly Vector2[] off = new Vector2[Causes];
        Texture2D texture;
        Material material;
        MeshRenderer drawn;
        int ways;
        static readonly int ThreadId = Shader.PropertyToID("_PnThread");

        /// <summary>For words that must not lie on them: the middle of what made somebody, four places from far behind to the nape, and how brightly it shows.</summary>
        internal readonly Vector3[] Middle = new Vector3[4];

        internal float Shows { get; private set; }

        /// <summary>Whether what made them was asked for, how far it has come, and for whom it was asked.</summary>
        bool asked;
        float shown;
        PersonSelf whose;

        /// <summary>A press on the name of what made them: it comes, or goes again.</summary>
        public void Press() => asked = !asked;

        public override void Prepare(GraphContext ctx)
        {
            int i = 0;
            foreach ((int fibres, int tier) in made)
            {
                float share = fibres / (float)Causes, middle = 0.5f - (i + 0.5f * fibres) / Causes;
                for (int k = 0; k < fibres; k++, i++) off[i] = new Vector2(middle * 0.34f + 0.055f * (0.5f + share) * PersonLaw.Bell(PersonLaw.Chance(i, 61)), 0.10f * PersonLaw.Bell(PersonLaw.Chance(i, 62)));
            }
        }

        public override void Upload(GraphContext ctx)
        {
            Now = null;
            if (PersonRoot.Stage == null) return;
            Vector3[] v = new Vector3[All * Pieces * 2];
            int[] tri = new int[All * (Pieces - 1) * 6];
            int t = 0;
            for (int i = 0; i < All; i++)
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
            texture = new Texture2D(All, Rows, TextureFormat.RGBAFloat, false, true) { name = "PersonThreads", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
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
            asked = false;
            shown = 0;
            // for pictures: causes=1 is a press on the name
            FrontierShots.Setting("causes", v => (asked, whose) = (v != "0", PersonState.Self));
            Now = this;
        }

        /// <summary>One more way for this frame, bent by its two middle places: money that runs along it from the first to the last. upto: how far it has come, 0 to 1.</summary>
        public void Way(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, float light, float thick, float chance, float upto = 1.1f)
        {
            if (ways >= Ways || light <= 0.002f) return;
            Set(Causes + ways++, a, b, c, d, colour, light, thick, 1, chance, upto);
        }

        void Set(int i, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color colour, float light, float thick, float kind, float chance, float upto)
        {
            table[i] = a;
            table[All + i] = b;
            table[2 * All + i] = c;
            table[3 * All + i] = d;
            table[4 * All + i] = new Vector4(colour.r, colour.g, colour.b, light);
            table[5 * All + i] = new Vector4(thick, kind, chance, upto);
        }

        static Color Tier(int t) => (t == 0 ? GraphStyle.Matter : t == 1 ? GraphStyle.Life : GraphStyle.Humans) * 0.92f + new Color(0.04f, 0.04f, 0.04f);

        /// <summary>Where the causes come from: far to near. At the first glance from the left edge; before the field of what may come from behind, so that what was lies on one side and what may come on the other.</summary>
        static readonly Vector3[] glance = { new Vector3(-4.65f, 1.05f, 1.18f), new Vector3(-2.88f, 0.85f, 1.00f), new Vector3(-1.36f, 0.59f, 0.60f) },
            upright = { new Vector3(-1.92f, 0.51f, 1.53f), new Vector3(-1.19f, 0.53f, 1.05f), new Vector3(-0.54f, 0.50f, 0.53f) },
            behind = { new Vector3(-1.10f, 0.78f, -4.3f), new Vector3(-0.62f, 0.76f, -2.5f), new Vector3(-0.22f, 0.63f, -1.05f) };

        void Made(float on)
        {
            Vector3 nape = PersonCast.Now.Two[0].Up.Nape;
            Vector3[] from = PersonRoot.Upright ? upright : glance;
            float turned = PersonRoot.Door(Lens.Future), come = Mathf.SmoothStep(0, 1, shown) * 1.05f;
            Vector3 w0 = Vector3.Lerp(from[0], behind[0], turned), w1 = Vector3.Lerp(from[1], behind[1], turned), w2 = Vector3.Lerp(from[2], behind[2], turned);
            Vector3 deep = Vector3.Lerp(Vector3.forward, Vector3.right, turned);
            // whoever owns stands beside the river: what made them comes to them there
            Vector3 beside = new Vector3(PersonCast.Now.Two[0].Up.Place.x, 0, PersonCast.Now.Two[0].Up.Place.z);
            (w0, w1, w2) = (w0 + beside, w1 + beside, w2 + beside);
            (Middle[0], Middle[1], Middle[2], Middle[3]) = (w0, w1, w2, nape);
            int i = 0;
            foreach ((int fibres, int tier) in made)
            {
                Color c = Tier(tier);
                for (int k = 0; k < fibres; k++, i++)
                {
                    Vector3 o = Vector3.up * off[i].x + deep * off[i].y, a = w0 + o, b = w1 + 0.79f * o, e = w2 + 0.53f * o, z = nape + 0.10f * o;
                    // the cubic that runs through all four
                    Set(i, a, (-5 * a + 18 * b - 9 * e + 2 * z) / 6, (2 * a - 9 * b + 18 * e - 5 * z) / 6, z, c, 0.62f * on, 0.0010f, 0, PersonLaw.Chance(i, 63), come);
                }
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (Now == null || PersonCast.Now == null || !PersonRoot.Stage.gameObject.activeSelf) return;
            PersonCast.One o = PersonCast.Now.Two[0];
            // another one stands there: nothing has been asked about them
            if (whose != PersonState.Self) (asked, whose) = (false, PersonState.Self);
            shown = Mathf.MoveTowards(shown, asked ? 1 : 0, GraphTime.Delta / 1.2f);
            float on = o.Self == null || !o.Self.Work.Person || shown <= 0 ? 0 : PersonRoot.At(1, 0.25f, 0, 0.12f, 1.0f) * (1 - Mathf.SmoothStep(0, 1, o.Asleep * 2)) * (1 - PersonRoot.Two) * (1 - Mathf.SmoothStep(0, 1, PersonRoot.Near * 1.4f));
            Shows = on;
            bool any = on > 0.002f || ways > 0;
            if (drawn.enabled != any) drawn.enabled = any;
            if (any)
            {
                if (on > 0.002f) Made(on);
                else for (int i = 0; i < Causes; i++) table[4 * All + i] = Vector4.zero;
                for (int i = ways; i < Ways; i++) table[4 * All + Causes + i] = Vector4.zero;
                texture.SetPixelData(table, 0);
                texture.Apply(false, false);
            }

            ways = 0;
        }

        void OnDestroy()
        {
            if (Now == this) Now = null;
        }
    }
}
