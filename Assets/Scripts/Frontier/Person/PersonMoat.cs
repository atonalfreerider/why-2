using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What keeps others from somebody's place, as a thing one can see: a flat ring round each wrist with upright blades on it, open toward the
    /// hand, so that the arm is seen through between them (PnCup.shader). Three blades where a newcomer would need a year, nine from seven years
    /// on, in the colours of what the protection is made of. Where something wears it, a blade or two stand broken. Whoever owns has the same
    /// ring round the thing they own; where anyone could step in the wrists are bare.
    /// </summary>
    public sealed class PersonMoat
    {
        const int Most = 9, Fewest = 3, Flats = 18, MostYears = 15;

        sealed class Cup
        {
            public GameObject Go;
            public Material Material;
            public Vector4 At, Stands, Side, Size, Look;
            public Vector3 Rim;
        }

        readonly Cup[] cups = new Cup[4];
        readonly float[] rows = new float[2];
        readonly ChainField.Moat[] of = new ChainField.Moat[2];
        readonly Color[] rim = { GraphStyle.Humans, GraphStyle.Humans };

        static readonly int AtId = Shader.PropertyToID("_At"), UpId = Shader.PropertyToID("_Up"), SideId = Shader.PropertyToID("_Side"), SizeId = Shader.PropertyToID("_Size"), LookId = Shader.PropertyToID("_Look"),
            RowsId = Shader.PropertyToID("_Rows"), C0Id = Shader.PropertyToID("_C0"), C1Id = Shader.PropertyToID("_C1"), C2Id = Shader.PropertyToID("_C2");

        /// <summary>What a kind of protection is made of, in the colours of the whole app.</summary>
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
            Mesh mesh = Blades();
            Shader shader = Shader.Find("Why/PnCup");
            for (int i = 0; i < cups.Length; i++)
            {
                GameObject go = new GameObject("Cup");
                go.transform.SetParent(stage, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                MeshRenderer r = go.AddComponent<MeshRenderer>();
                Material m = new Material(shader) { name = "Cup" };
                r.sharedMaterial = m;
                r.shadowCastingMode = ShadowCastingMode.Off;
                r.receiveShadows = false;
                r.lightProbeUsage = LightProbeUsage.Off;
                r.reflectionProbeUsage = ReflectionProbeUsage.Off;
                go.SetActive(false);
                cups[i] = new Cup { Go = go, Material = m };
            }
        }

        /// <summary>
        /// Nine blades and the flat ring they stand on. A corner says only which blade or piece of the ring, which of its points and which of its
        /// three facet corners it is; the shader finds the place.
        /// </summary>
        static Mesh Blades()
        {
            List<Vector3> at = new List<Vector3>();
            List<Vector4> corner = new List<Vector4>(), turns = new List<Vector4>();
            void Facet(int which, int part, int i, int j, int k, float a, float b, float c)
            {
                int[] points = { i, j, k };
                for (int n = 0; n < 3; n++)
                {
                    at.Add(new Vector3(which, points[n], part));
                    corner.Add(new Vector4(n == 0 ? 1 : 0, n == 1 ? 1 : 0, n == 2 ? 1 : 0, 0));
                    turns.Add(new Vector4(a, b, c, 0));
                }
            }

            // a blade: the two corners of its foot, two of its shoulders, its point; lit is its outline
            for (int i = 0; i < Most; i++)
            {
                Facet(i, 0, 0, 1, 3, 1, 0, 1);
                Facet(i, 0, 0, 3, 2, 0, 1, 0);
                Facet(i, 0, 2, 3, 4, 1, 1, 0);
            }

            // the ring: inner and outer edge
            for (int i = 0; i < Flats; i++)
            {
                Facet(i, 1, 0, 1, 3, 1, 0, 0);
                Facet(i, 1, 0, 3, 2, 0, 0, 1);
            }

            int[] t = new int[at.Count];
            for (int i = 0; i < t.Length; i++) t[i] = i;
            Mesh mesh = new Mesh { name = "PersonMoat" };
            mesh.SetVertices(at);
            mesh.SetUVs(0, corner);
            mesh.SetUVs(1, turns);
            mesh.SetTriangles(t, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(20, 20, 20));
            mesh.UploadMeshData(true);
            return mesh;
        }

        /// <summary>Whether something keeps others out there.</summary>
        public bool Stands(int who) => rows[who] > 0.3f;

        /// <summary>The middle of the rim at the left hand (0) or the right one (1), and how broad it is, metres.</summary>
        public Vector3 Rim(int who, int hand) => cups[2 * who + hand].Rim;

        public float Breadth(int who, int hand) => cups[2 * who + hand].Size.x;

        /// <summary>The colour of the strongest protection.</summary>
        public Color Strongest(int who) => rim[who];

        public void Tick(PersonCast cast, float dt)
        {
            for (int who = 0; who < 2; who++)
            {
                PersonCast.One o = cast.Two[who];
                PersonSelf s = o.Self;
                bool has = s != null && s.MoatIs != "none" && s.Work.id != "giant-founder";
                float want = has ? Mathf.Clamp(Mathf.Round(s.MoatYears), 1, MostYears) : 0;
                rows[who] = Mathf.Abs(want - rows[who]) < 0.02f ? want : Mathf.Lerp(rows[who], want, 1 - Mathf.Exp(-4 * dt));
                bool on = s != null && Stands(who) && o.There > 0.02f;
                if (s != null && of[who] != s.Work.Moat) Colour(who, s.Work.Moat);
                float there = on ? o.There * PersonRoot.Came(2.8f, 3.8f) * (s.Owns ? 1 : 1 - Mathf.SmoothStep(0, 1, o.Asleep * 2)) * (1 - 0.7f * PersonRoot.Door(Lens.Attention)) : 0;
                float mine = who == 0 ? cast.Mine.On : 0;
                for (int h = 0; h < 2; h++)
                {
                    Cup c = cups[2 * who + h];
                    bool drawn = there > 0.02f && !(s.Owns && h == 1);
                    if (c.Go.activeSelf != drawn) c.Go.SetActive(drawn);
                    if (!drawn) continue;
                    Vector3 end, along, side;
                    float high, broad, many = Mathf.Clamp(rows[who] + 2, Fewest, Most);
                    if (s.Owns)
                    {
                        // round the ring of blades of what they own, open toward them
                        (along, side) = (Vector3.back, Vector3.right);
                        broad = 1.16f * o.RingRadius;
                        high = 0.34f * o.RingRadius;
                        end = o.Ring + along * (0.5f * high);
                    }
                    else
                    {
                        end = o.Up.At(h == 0 ? PersonJoint.LeftWrist : PersonJoint.RightWrist);
                        along = (end - o.Up.At(h == 0 ? PersonJoint.LeftElbow : PersonJoint.RightElbow)).normalized;
                        Vector3 palm = o.Up.Way(h == 0 ? PersonJoint.LeftNormal : PersonJoint.RightNormal);
                        if (mine > 0)
                        {
                            Vector3 wrist = cast.Mine.Out(h, new Vector3(0, -0.006f, -0.056f));
                            along = Vector3.Slerp(along, (wrist - cast.Mine.Out(h, new Vector3(0, -0.012f, -0.30f))).normalized, mine);
                            end = Vector3.Lerp(end, wrist, mine);
                            palm = Vector3.Slerp(palm, cast.Mine.Up(h), mine);
                        }

                        side = Vector3.Cross(along, palm).normalized;
                        // clear of the arm on every side; from far off a little larger, so that the blades can still be counted
                        broad = Mathf.Lerp(0.050f, 0.047f, mine);
                        high = Mathf.Lerp(0.082f, 0.036f, mine);
                    }

                    // the points of the blades reach the wrist, the ring lies behind them
                    c.Rim = end;
                    Vector3 at = end - along * high;
                    float worn = s.Work.Moat.by == "nothing" ? 0 : rows[who] > 3 ? 2 : 1;
                    Tell(c, ref c.At, AtId, new Vector4(at.x, at.y, at.z, many));
                    Tell(c, ref c.Stands, UpId, new Vector4(along.x, along.y, along.z, high));
                    Tell(c, ref c.Side, SideId, new Vector4(side.x, side.y, side.z, 2 * who + h));
                    // they flare, so that seen from the end of the arm they still stand round it as blades
                    // near one's own eye they are small and narrow, or they would hide the arm
                    Tell(c, ref c.Size, SizeId, new Vector4((s.Owns ? 1.36f : Mathf.Lerp(2.25f, 1.40f, mine)) * broad, broad, s.Owns ? 1 : Mathf.Lerp(1, 0.6f, mine), 0));
                    Tell(c, ref c.Look, LookId, new Vector4(Mathf.Lerp(1.1f, 0.8f, mine), worn, h == 0 ? 0.36f : 0.14f, there));
                }
            }
        }

        static void Tell(Cup c, ref Vector4 was, int id, Vector4 v)
        {
            if (was == v) return;
            was = v;
            c.Material.SetVector(id, v);
        }

        /// <summary>Which blades are made of what: the strongest protection has most of them.</summary>
        void Colour(int who, ChainField.Moat m)
        {
            of[who] = m;
            // whoever pulls the fingers closed where nothing protects gets there by learning
            string[] kinds = m.kinds.Length > 0 ? m.kinds : new[] { "know-how" };
            int k = Mathf.Min(3, kinds.Length);
            float first = k == 1 ? 1 : k == 2 ? 0.6f : 0.5f, second = k < 3 ? 1 : 0.8f;
            rim[who] = Made(kinds[0]);
            for (int h = 0; h < 2; h++)
            {
                Material c = cups[2 * who + h].Material;
                c.SetVector(RowsId, new Vector4(first, second, 0, 0));
                c.SetVector(C0Id, rim[who]);
                c.SetVector(C1Id, Made(kinds[Math.Min(1, k - 1)]));
                c.SetVector(C2Id, Made(kinds[k - 1]));
            }
        }
    }
}
