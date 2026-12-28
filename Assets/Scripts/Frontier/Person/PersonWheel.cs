using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What somebody owns, as it stands in their river: a ring of blades cut from facets, round the stream like the wheel of a turbine
    /// (PnRing.shader). The river runs through it and the blades catch their share; it turns by day and by night. Where it is said of how
    /// many parts in a hundred they own, it is the firm as it stands in the Tree instead: a crown, here of a hundred plates, that opens
    /// toward whoever looks, their plates side by side in gold and a little out of it, and from these alone a gold band into their head.
    /// </summary>
    public sealed class PersonWheel
    {
        const int Blades = 18, Catches = 16;

        /// <summary>Turns in a second.</summary>
        const float Turns = 0.035f;

        /// <summary>The crown: how far their plates stand out of it (parts of its radius), how far its top leans back and how far it sways (degrees).</summary>
        const float Pulled = 1f / 6, Leans = 33, Sways = 4;

        /// <summary>The gold band into the head: its strands, and its breadth where it leaves their plates and where it goes in, metres.</summary>
        const int Banded = 8;

        static readonly Color BandGold = new Color(1.0f, 0.60f, 0.08f);

        const float BandWide = 0.16f, BandIn = 0.085f;

        readonly GameObject go;
        readonly Material material;
        readonly MeshFilter filter;
        readonly Mesh blades;
        Mesh dial;
        int dialOf = -1;
        readonly Vector4[] caught = new Vector4[Catches];
        Vector4 at, look, tiers;
        static readonly int AtId = Shader.PropertyToID("_At"), LookId = Shader.PropertyToID("_Look"), TiersId = Shader.PropertyToID("_Tiers"), CatchId = Shader.PropertyToID("_PnCatch");

        readonly Band band;

        public PersonWheel(Transform stage, Mesh mesh)
        {
            go = new GameObject("Ring");
            go.transform.SetParent(stage, false);
            filter = go.AddComponent<MeshFilter>();
            filter.sharedMesh = blades = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            material = new Material(Shader.Find("Why/PnRing")) { name = "Ring" };
            r.sharedMaterial = material;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = false;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            PersonRoot.Alone(r);
            go.SetActive(false);
            band = new Band(stage, "SliceBand", Banded, (int)RenderQueue.Geometry + 12, true);
        }

        /// <summary>
        /// Stands with its middle at this place of the stage, so large. here: how much of it is there, 0 to 1; of: what the work it is a share
        /// of is made of; river: the one that runs through it, whose caught strands light their blades.
        /// </summary>
        public void Stand(Vector3 middle, float radius, float here, float[] of, PersonRiver river)
        {
            bool on = here > 0.01f;
            if (go.activeSelf != on) go.SetActive(on);
            band.Show(false);
            if (!on) return;
            if (filter.sharedMesh != blades)
            {
                filter.sharedMesh = blades;
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
            }

            Vector4 a = new Vector4(middle.x, middle.y, middle.z, radius), l = new Vector4(here, Turns, 0, 0);
            Tell(a, l, of);
            int n = 0;
            for (int i = 0; river != null && i < PersonLaw.Strands && n < Catches; i++)
            {
                float k = river.Caught(i, out Vector2 from);
                if (k > 0.02f) caught[n++] = new Vector4(from.x / radius, from.y / radius, k, 0);
            }

            for (int i = n; i < Catches; i++) caught[i] = default;
            material.SetVectorArray(CatchId, caught);
        }

        void Tell(Vector4 a, Vector4 l, float[] of)
        {
            Vector4 t = new Vector4(of[0], of[0] + of[1], 0, 0);
            if (a != at) material.SetVector(AtId, at = a);
            if (l != look) material.SetVector(LookId, look = l);
            if (t != tiers) material.SetVector(TiersId, tiers = t);
        }

        /// <summary>
        /// The crown of a hundred stands with its middle at this place of the stage, so large, open toward the eye and leaning back a little,
        /// the plates that are theirs toward the head, and the band from these into the head. here: how much of it is there, 0 to 1.
        /// </summary>
        public void Cake(Vector3 middle, float radius, float here, float[] of, int parts, Vector3 head)
        {
            bool on = here > 0.01f;
            if (go.activeSelf != on) go.SetActive(on);
            if (!on)
            {
                band.Show(false);
                return;
            }

            if (dialOf != parts)
            {
                if (dial != null) Object.Destroy(dial);
                dial = Crown(dialOf = parts);
            }

            if (filter.sharedMesh != dial) filter.sharedMesh = dial;
            // it grows out of nothing; the light of it is that of the stage
            float grown = Mathf.SmoothStep(0, 1, here);
            Tell(new Vector4(0, 0, 0, 1), new Vector4(1, 0, parts, Pulled), of);

            Vector3 away = (middle - PersonRoot.Eye).normalized, right = Vector3.Cross(Vector3.up, away).normalized, up = Vector3.Cross(away, right);
            float lean = Leans * Mathf.Deg2Rad;
            Vector3 deep = Mathf.Cos(lean) * away - Mathf.Sin(lean) * up;
            Vector3 toward = Vector3.ProjectOnPlane(head - middle, deep).normalized;
            // it sways a few degrees to and fro, in some ten seconds
            float sway = Sways * Mathf.Sin(2 * Mathf.PI * FlowClock.Wrapped * (410f / 4096));
            toward = Quaternion.AngleAxis(sway, deep) * toward;
            Quaternion turned = Quaternion.LookRotation(deep, toward);
            Transform tr = go.transform;
            tr.localPosition = middle;
            tr.localRotation = turned;
            tr.localScale = Vector3.one * (radius * grown);

            // from the rim of their plates, the part nearest to them, into the middle of their head
            Vector3 from = middle + turned * (new Vector3(0, 1 + Pulled - 0.03f, -0.06f) * (radius * grown)), way = head - from;
            float far = way.magnitude;
            band.Lay(from, from + toward * (0.40f * far), head - way.normalized * (0.30f * far) + new Vector3(0, 0.05f * far, 0), head, BandWide * grown, BandIn, BandGold, grown, Mathf.Clamp01(here * 1.5f - 0.5f), far);
        }

        // ---------------------------------------------------------------- the net

        static readonly List<Vector3> v = new List<Vector3>();
        static readonly List<Vector4> corner = new List<Vector4>(), turns = new List<Vector4>();
        static readonly List<int> t = new List<int>();
        static int facets;

        /// <summary>
        /// The ring as one net of flat facets, of radius 1 round the z axis: eighteen blades that sweep outward, each four facets with a crease
        /// across its middle, a thin rim outside and a thinner one inside. No corner is shared: each facet knows which of its sides turn.
        /// </summary>
        public static Mesh Build()
        {
            v.Clear();
            corner.Clear();
            turns.Clear();
            t.Clear();
            facets = 0;
            for (int k = 0; k < Blades; k++)
            {
                float a = 2 * Mathf.PI * k / Blades;
                Vector3 On(float r, float by, float z) => new Vector3(r * Mathf.Sin(a + by), r * Mathf.Cos(a + by), z);
                Vector3 rootIn = On(0.58f, 0, -0.08f), rootOut = On(0.58f, 0.24f, 0.08f), midIn = On(0.80f, 0.14f, -0.135f), midOut = On(0.80f, 0.45f, 0.06f), tipIn = On(1.0f, 0.34f, -0.09f), tipOut = On(1.0f, 0.62f, 0.05f);
                // the sides that turn, each opposite its corner: the outline and the crease across the middle, never the two that only divide
                Facet(rootIn, rootOut, midIn, new Vector3(0, 1, 1), k);
                Facet(rootOut, midOut, midIn, new Vector3(1, 0, 1), k);
                Facet(midIn, midOut, tipIn, new Vector3(0, 1, 1), k);
                Facet(midOut, tipOut, tipIn, new Vector3(1, 0, 1), k);
            }

            Rim(1.00f, 1.13f, 0.10f);
            Mesh m = new Mesh { name = "PersonRing" };
            m.SetVertices(v);
            m.SetUVs(0, corner);
            m.SetUVs(1, turns);
            m.SetTriangles(t, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(20, 20, 20));
            m.UploadMeshData(true);
            return m;
        }

        /// <summary>
        /// A firm as it stands in the Tree: a crown, a flat bowl of cut plates, here of a hundred, all of one size: radius 1, its opening toward
        /// -z. So many of them, side by side round +y, are theirs and stand a little out of it. Each plate is a face and the four slants
        /// round it; the outermost have an outside too. A corner knows where in its facet it is; a plate has its own place in the order of colours.
        /// </summary>
        static Mesh Crown(int gold)
        {
            v.Clear();
            corner.Clear();
            turns.Clear();
            t.Clear();
            // as many plates in each ring as its area asks for
            int[] round = { 8, 14, 20, 26, 32 };
            List<(float off, int ring, int k)> order = new List<(float, int, int)>();
            for (int j = 0; j < round.Length; j++)
            for (int k = 0; k < round[j]; k++)
                order.Add((Mathf.Abs(Mathf.DeltaAngle(0, 360f * k / round[j])) + 0.01f * j + (k > round[j] / 2 ? 0.001f : 0), j, k));
            order.Sort((x, y) => x.off.CompareTo(y.off));
            HashSet<(int, int)> own = new HashSet<(int, int)>();
            for (int i = 0; i < gold && i < order.Count; i++) own.Add((order[i].ring, order[i].k));

            const float gap = 0.013f, slant = 0.030f, high = 0.040f;
            int before = 0, plate = 0;
            for (int j = 0; j < round.Length; j++)
            {
                float inner = j == 0 ? 0.075f : Mathf.Sqrt(before / 100f), outer = Mathf.Sqrt((before + round[j]) / 100f);
                before += round[j];
                for (int k = 0; k < round[j]; k++)
                {
                    bool theirs = own.Contains((j, k));
                    float mid = 2 * Mathf.PI * k / round[j], half = Mathf.PI / round[j], share = Mathf.Repeat(plate++ * 0.618034f, 1);
                    Vector3 pull = theirs ? new Vector3(0, Pulled, -0.05f) : Vector3.zero;
                    // a bowl: deepest in the middle. Within is how far a corner is drawn in from the edge of its plate, up how far it stands toward the eye
                    Vector3 On(float r, float side, float within, float up)
                    {
                        r += r < 0.5f * (inner + outer) ? within : -within;
                        float at = mid + side * Mathf.Max(0.02f, half - within / Mathf.Max(r, 0.05f));
                        return new Vector3(r * Mathf.Sin(at), r * Mathf.Cos(at), 0.40f * (1 - r * r) - up) + pull;
                    }

                    float g = 0.5f * gap, w = g + slant;
                    Vector3 a = On(inner, -1, g, 0), b = On(outer, -1, g, 0), c = On(outer, 1, g, 0), d = On(inner, 1, g, 0);
                    Vector3 e = On(inner, -1, w, high), f = On(outer, -1, w, high), h = On(outer, 1, w, high), i = On(inner, 1, w, high);
                    float what = theirs ? 3 : 2;
                    Piece(e, f, h, i, share, what);
                    Piece(a, b, f, e, share, what);
                    Piece(b, c, h, f, share, what);
                    Piece(c, d, i, h, share, what);
                    Piece(d, a, e, i, share, what);
                    if (j < round.Length - 1 && !theirs) continue;
                    // the outside of the bowl, and of what stands out of it
                    Vector3 back = new Vector3(0, 0, 0.09f), b1 = Vector3.Scale(b - pull, new Vector3(0.93f, 0.93f, 1)) + pull + back, c1 = Vector3.Scale(c - pull, new Vector3(0.93f, 0.93f, 1)) + pull + back;
                    Piece(b1, c1, c, b, share, what);
                }
            }

            Mesh m = new Mesh { name = "PersonCrown" };
            m.SetVertices(v);
            m.SetUVs(0, corner);
            m.SetUVs(1, turns);
            m.SetTriangles(t, 0, false);
            m.bounds = new Bounds(Vector3.zero, new Vector3(20, 20, 20));
            m.UploadMeshData(true);
            return m;
        }

        /// <summary>A four-sided facet of the crown: two triangles, whose shared side is no edge.</summary>
        static void Piece(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float share, float what)
        {
            void Half(Vector3 x, Vector3 y, Vector3 z, Vector3 turned)
            {
                for (int k = 0; k < 3; k++)
                {
                    t.Add(v.Count);
                    v.Add(k == 0 ? x : k == 1 ? y : z);
                    corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, share));
                    turns.Add(new Vector4(turned.x, turned.y, turned.z, what));
                }
            }

            // the side opposite its corner: a-c is the shared one
            Half(a, b, c, new Vector3(1, 0, 1));
            Half(a, c, d, new Vector3(1, 1, 0));
        }

        /// <summary>A thin band of the shape of a roof, so many straight pieces round.</summary>
        static void Rim(float inner, float outer, float deep)
        {
            for (int k = 0; k < Blades; k++)
            {
                float a = 2 * Mathf.PI * (k + 0.34f) / Blades, b = 2 * Mathf.PI * (k + 1.34f) / Blades;
                Vector3 On(float r, float at, float z) => new Vector3(r * Mathf.Sin(at), r * Mathf.Cos(at), z);
                Vector3 i0 = On(inner, a, 0), i1 = On(inner, b, 0), o0 = On(outer, a, 0), o1 = On(outer, b, 0), r0 = On(0.5f * (inner + outer), a, -deep), r1 = On(0.5f * (inner + outer), b, -deep);
                Facet(i0, i1, r0, new Vector3(1, 0, 1), -1);
                Facet(i1, r1, r0, new Vector3(1, 0, 0), -1);
                Facet(r0, r1, o0, new Vector3(0, 0, 1), -1);
                Facet(r1, o1, o0, new Vector3(1, 0, 0), -1);
            }
        }

        static void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 turned, int blade) => Facet(a, b, c, turned, blade < 0 ? -1 : (blade + 0.5f) / Blades, blade >= 0 ? facets : facets * 7);

        static void Facet(Vector3 a, Vector3 b, Vector3 c, Vector3 turned, float where, int order)
        {
            // where the facet stands in the order of all colours: evenly spread, so that each tier gets its true share of facets
            float share = Mathf.Repeat(order * 0.618034f, 1);
            for (int k = 0; k < 3; k++)
            {
                t.Add(v.Count);
                v.Add(k == 0 ? a : k == 1 ? b : c);
                corner.Add(new Vector4(k == 0 ? 1 : 0, k == 1 ? 1 : 0, k == 2 ? 1 : 0, share));
                turns.Add(new Vector4(turned.x, turned.y, turned.z, where));
            }

            facets++;
        }

        // ---------------------------------------------------------------- a band of light

        /// <summary>
        /// A band of so many strands side by side along a bent way (PnBand.shader): the gold from somebody's plates into their head, a line from one place of
        /// a chart to another. Its two ends and the two places that bend it are told each time; no corner of its mesh ever changes.
        /// </summary>
        public sealed class Band
        {
            const int Pieces = 40;

            static readonly int P0 = Shader.PropertyToID("_P0"), P1 = Shader.PropertyToID("_P1"), P2 = Shader.PropertyToID("_P2"), P3 = Shader.PropertyToID("_P3"),
                WideId = Shader.PropertyToID("_Wide"), HueId = Shader.PropertyToID("_Hue");

            readonly GameObject go;
            readonly Material material;

            public Band(Transform under, string name, int strands, int queue, bool depth)
            {
                Vector3[] p = new Vector3[strands * (Pieces + 1) * 2];
                int[] tri = new int[strands * Pieces * 6];
                int n = 0, m = 0;
                for (int s = 0; s < strands; s++)
                {
                    for (int i = 0; i <= Pieces; i++)
                    {
                        for (int side = -1; side <= 1; side += 2) p[n++] = new Vector3(s, i / (float)Pieces, side);
                        if (i == Pieces) continue;
                        int a = n - 2;
                        int[] q = { a, a + 1, a + 2, a + 2, a + 1, a + 3 };
                        foreach (int k in q) tri[m++] = k;
                    }
                }

                Mesh mesh = new Mesh { name = name, indexFormat = IndexFormat.UInt16 };
                mesh.SetVertices(p);
                mesh.SetTriangles(tri, 0, false);
                mesh.bounds = new Bounds(Vector3.zero, new Vector3(400, 400, 400));
                mesh.UploadMeshData(true);
                go = new GameObject(name);
                go.transform.SetParent(under, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                material = new Material(Shader.Find("Why/PnBand")) { name = name, renderQueue = queue };
                material.SetFloat("_Strands", strands);
                material.SetFloat("_Test", (float)(depth ? CompareFunction.LessEqual : CompareFunction.Always));
                r.sharedMaterial = material;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                go.SetActive(false);
            }

            public void Show(bool on)
            {
                if (go.activeSelf != on) go.SetActive(on);
            }

            /// <summary>In the space of what it hangs under. upto: how far it has come, 0 to 1; long_: its length in metres, by which light runs along it.</summary>
            public void Lay(Vector3 a, Vector3 b, Vector3 c, Vector3 d, float wide, float wideAtEnd, Color hue, float light, float upto, float long_)
            {
                Show(upto > 0.001f && light > 0.002f);
                material.SetVector(P0, a);
                material.SetVector(P1, b);
                material.SetVector(P2, c);
                material.SetVector(P3, d);
                material.SetVector(WideId, new Vector4(wide, wideAtEnd, upto, long_));
                material.SetVector(HueId, new Vector4(hue.r, hue.g, hue.b, light));
            }
        }
    }
}
