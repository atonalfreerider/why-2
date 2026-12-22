using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What keeps others from somebody's place, as a thing one can see: a cup of overlapping scales round each wrist, right under the hand, as
    /// the things of the Tree have it round their neck, right under the crown (PnCup.shader). One row for each year a newcomer would need, in the
    /// colours of what it is made of. What stays runs down through it. Whoever owns has it round the thing they own; where anyone could step in
    /// the wrists are bare.
    /// </summary>
    public sealed class PersonMoat
    {
        const int Up = 30, Round = 72, MostRows = 15;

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
            RowsId = Shader.PropertyToID("_Rows"), C0Id = Shader.PropertyToID("_C0"), C1Id = Shader.PropertyToID("_C1"), C2Id = Shader.PropertyToID("_C2"), LiesId = Shader.PropertyToID("_Lies");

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
            Vector3[] v = new Vector3[(Up + 1) * (Round + 1)];
            int[] t = new int[Up * Round * 6];
            int n = 0;
            for (int u = 0; u <= Up; u++)
            {
                // closer together at the foot, where the wall bends most
                for (int r = 0; r <= Round; r++) v[u * (Round + 1) + r] = new Vector3(Mathf.Pow(u / (float)Up, 1.5f), r / (float)Round, 0);
            }

            for (int u = 0; u < Up; u++)
            {
                for (int r = 0; r < Round; r++)
                {
                    int a = u * (Round + 1) + r, b = a + Round + 1;
                    t[n++] = a;
                    t[n++] = b;
                    t[n++] = a + 1;
                    t[n++] = a + 1;
                    t[n++] = b;
                    t[n++] = b + 1;
                }
            }

            Mesh mesh = new Mesh { name = "PersonCup" };
            mesh.SetVertices(v);
            mesh.SetTriangles(t, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, new Vector3(20, 20, 20));
            mesh.UploadMeshData(true);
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
                float want = has ? Mathf.Clamp(Mathf.Round(s.MoatYears), 1, MostRows) : 0;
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
                    float high, broad, foot, thick;
                    if (s.Owns)
                    {
                        // round the wheel, along the stream
                        (along, side, high, thick) = (Vector3.up, Vector3.forward, 0.0125f, 0.60f);
                        broad = 0.205f + 0.003f * rows[who];
                        foot = 0.80f * broad;
                        end = o.Shift + new Vector3(0, -0.012f + high * rows[who], PersonRiver.Catch.z);
                    }
                    else
                    {
                        // from far away a row is higher, so that one still sees how many there are: the deeper, the further it reaches up the arm
                        high = Mathf.Lerp(0.0125f, 0.0076f, mine);
                        end = o.Up.At(h == 0 ? PersonJoint.LeftWrist : PersonJoint.RightWrist);
                        along = (end - o.Up.At(h == 0 ? PersonJoint.LeftElbow : PersonJoint.RightElbow)).normalized;
                        Vector3 palm = o.Up.Way(h == 0 ? PersonJoint.LeftNormal : PersonJoint.RightNormal);
                        if (mine > 0)
                        {
                            Vector3 wrist = cast.Mine.Out(h, new Vector3(0, -0.006f, -0.082f));
                            along = Vector3.Slerp(along, (wrist - cast.Mine.Out(h, new Vector3(0, -0.012f, -0.30f))).normalized, mine);
                            end = Vector3.Lerp(end, wrist, mine);
                            palm = Vector3.Slerp(palm, cast.Mine.Up(h), mine);
                        }

                        side = Vector3.Cross(along, palm).normalized;
                        // the foot lies in the arm, which is flatter than it is broad
                        foot = Mathf.Lerp(0.020f, 0.0245f, mine);
                        broad = Mathf.Lerp(0.043f, 0.042f, mine) + 0.0011f * rows[who];
                        thick = Mathf.Lerp(0.92f, 0.80f, mine);
                    }

                    c.Rim = end;
                    Vector3 at = end - along * (high * rows[who]);
                    float worn = s.Work.Moat.by == "nothing" ? 0 : Mathf.Min(1.9f, 0.45f + 0.16f * rows[who]);
                    Tell(c, ref c.At, AtId, new Vector4(at.x, at.y, at.z, rows[who]));
                    Tell(c, ref c.Stands, UpId, new Vector4(along.x, along.y, along.z, high));
                    Tell(c, ref c.Side, SideId, new Vector4(side.x, side.y, side.z, thick));
                    Tell(c, ref c.Size, SizeId, new Vector4(broad, foot, Mathf.Clamp(Mathf.Round(2 * Mathf.PI * broad / (high * 2.7f)), 9, s.Owns ? 30 : 19), 3 + 2 * who + h));
                    Tell(c, ref c.Look, LookId, new Vector4(1.2f, worn, h == 0 ? 0.36f : 0.14f, there));
                }
            }
        }

        static void Tell(Cup c, ref Vector4 was, int id, Vector4 v)
        {
            if (was == v) return;
            was = v;
            c.Material.SetVector(id, v);
        }

        /// <summary>Which rows are made of what: the strongest protection holds most of them and is the rim, as on the Tree.</summary>
        void Colour(int who, ChainField.Moat m)
        {
            of[who] = m;
            // whoever pulls the fingers closed where nothing protects gets there by learning
            string[] kinds = m.kinds.Length > 0 ? m.kinds : new[] { "know-how" };
            int k = Mathf.Min(3, kinds.Length), all = Mathf.Clamp(Mathf.RoundToInt(m.years), 1, MostRows);
            float first = k == 1 ? 1 : k == 2 ? 0.6f : 0.5f, second = k < 3 ? 1 : 0.8f;
            int top = Math.Max(1, Mathf.RoundToInt(first * all)), upper = Math.Max(top, Mathf.RoundToInt(second * all));
            rim[who] = Made(kinds[0]);
            for (int h = 0; h < 2; h++)
            {
                Material c = cups[2 * who + h].Material;
                c.SetVector(RowsId, new Vector4(all - upper, all - top, 0, 0));
                c.SetVector(C0Id, rim[who]);
                c.SetVector(C1Id, Made(kinds[Math.Min(1, k - 1)]));
                c.SetVector(C2Id, Made(kinds[k - 1]));
                c.SetVector(LiesId, GraphStyle.Humans);
            }
        }
    }
}
