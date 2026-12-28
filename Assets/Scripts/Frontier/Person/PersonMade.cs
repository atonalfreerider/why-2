using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Rendering;

namespace Why.Frontier
{
    /// <summary>
    /// What one did differently, seen. Something made once and sold often leaves the brow and stands before it, a small cut stone, and
    /// copies of it go out along the river, one after the other, while nobody moves. Whatever was switched on, the road that got broader
    /// shows its old edge as a dark line for a few seconds, and the sentence says how many of a hundred keep twice as much now, and how many
    /// did before: both from the same lives, worked out with it and without it.
    /// </summary>
    public sealed class PersonMade
    {
        const int Copies = 6, Cuts = 24, Steps = 24, Facets = (Copies + 1) * Cuts, Lines = 2 * Steps;

        /// <summary>Seconds it takes to leave the brow, between one copy and the next, and how long a copy is on its way.</summary>
        const float Leaves = 1.1f, Apart = 1.1f, Way = Copies * Apart, Half = 0.105f;

        /// <summary>How long the old edge stays, seconds.</summary>
        const float Edge = 3.0f;

        /// <summary>For whoever names it (PersonAgents): the thing stands before the brow, how far it has left it, and a place on the way of its copies.</summary>
        internal static bool Stands, Copied;

        internal static Vector3 At, CopyAt;

        internal static float Grown;

        /// <summary>The output that was switched on, and of 100 who keep twice as much after ten years, with it and without; -1: not worked out.</summary>
        static int added = -1, with_ = -1, without = -1, saidWith, saidWithout;

        static string said;

        /// <summary>
        /// The heading after one thing more was switched on: a few words for what it is, and the numbers of the lives. Null: nothing was, or
        /// they are not worked out yet.
        /// </summary>
        internal static string Says(PersonSelf s)
        {
            int i = PersonState.Touched;
            if (s == null || i < 0 || i != added || with_ < 0 || !s.Does[i]) return null;
            if (said == null || saidWith != with_ || saidWithout != without)
            {
                saidWith = with_;
                saidWithout = without;
                said = Words(PersonState.Net.Outputs[i].id) + "\n<b><cspace=-0.04em><color=#FFFFFF>" + (with_ == without ? $"In ten years still \u2248 {with_} of 100\nkeep twice as much." : $"In ten years \u2248 {with_} of 100 would{(PersonRoot.Upright ? " " : "\n")}keep twice as much, not {without}.") + "</color></cspace></b>";
            }

            return said;
        }

        static string Words(string output)
        {
            switch (output)
            {
                case "made-once": return "Made once, sold often.";
                case "craft": return "A craft, sold directly.";
                case "hours": return "More hours, each sold once.";
                case "capital": return "Savings put to work.";
                case "money-lent": return "Savings lent out.";
                case "business": return "A firm with others in it.";
                case "founder-share": return "A share of a young firm.";
                case "teaching": return "One thing, taught to others.";
                case "kin-care": return "Care for one's own.";
                case "content": return "Posts that others see.";
                case "good-name": return "A name others trust.";
                case "votes-and-time": return "A vote and an evening.";
                case "own-learning": return "Years put into learning.";
                case "rented-home": return "A home rented out.";
                default: return "One thing more.";
            }
        }

        readonly LifeRates rates;
        readonly GameObject go;
        readonly Mesh mesh;
        readonly Vector3[] place = new Vector3[Facets * 3 + Lines * 4];
        readonly Vector4[] first = new Vector4[Facets * 3 + Lines * 4], second = new Vector4[Facets * 3 + Lines * 4];
        readonly Color[] colour = new Color[Facets * 3 + Lines * 4];
        readonly Vector3[] stone = new Vector3[Cuts * 3];
        float since = -1, edged = -1;
        int asked = -1, askedOf = -1, of = -1;
        Task work;
        PersonLives now, was;
        readonly PersonRoads roads = new PersonRoads(), old = new PersonRoads();
        int broader = -1;
        bool drawn;

        public PersonMade(Transform stage, LifeRates rates)
        {
            this.rates = rates;
            added = with_ = without = -1;
            Stands = Copied = false;
            said = null;
            Stone();
            int[] solid = new int[Facets * 3], lines = new int[Lines * 6];
            for (int i = 0; i < solid.Length; i++) solid[i] = i;
            for (int i = 0; i < Lines; i++)
            {
                int v = Facets * 3 + 4 * i, t = 6 * i;
                lines[t] = v;
                lines[t + 1] = v + 1;
                lines[t + 2] = v + 2;
                lines[t + 3] = v + 2;
                lines[t + 4] = v + 1;
                lines[t + 5] = v + 3;
            }

            mesh = new Mesh { name = "PersonMade" };
            mesh.MarkDynamic();
            mesh.subMeshCount = 2;
            mesh.SetVertices(place);
            mesh.SetUVs(0, first);
            mesh.SetUVs(1, second);
            mesh.SetColors(colour);
            mesh.SetTriangles(solid, 0, false);
            mesh.SetTriangles(lines, 1, false);
            mesh.bounds = new Bounds(new Vector3(0, 0, 6), new Vector3(80, 40, 80));

            Shader shader = Shader.Find("Why/PnAgent");
            Material body = new Material(shader) { name = "PersonMade", renderQueue = (int)RenderQueue.Geometry + 17 };
            body.SetFloat("_Src", (float)BlendMode.One);
            body.SetFloat("_Dst", (float)BlendMode.Zero);
            body.SetFloat("_Depth", 1);
            // the old edge is dark, not light: it takes the place of what lies under it
            Material dark = new Material(body) { name = "PersonOldEdge", renderQueue = (int)RenderQueue.Geometry + 19 };
            dark.SetFloat("_Depth", 0);
            go = new GameObject("Made");
            go.transform.SetParent(stage, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = new[] { body, dark };
            PersonRoot.Plain(r);
            go.SetActive(false);
        }

        /// <summary>A cut body: two points and two rings of six, a little turned against each other; 24 flat facets, half a metre tall before it is sized.</summary>
        void Stone()
        {
            Vector3 On(int k, float y, float r, float turn) => new Vector3(r * Mathf.Sin((k + turn) * Mathf.PI / 3), y, r * Mathf.Cos((k + turn) * Mathf.PI / 3));
            Vector3 top = new Vector3(0, 1, 0), foot = new Vector3(0, -1, 0);
            int n = 0;
            void F(Vector3 a, Vector3 b, Vector3 c)
            {
                stone[n++] = a;
                stone[n++] = b;
                stone[n++] = c;
            }

            for (int k = 0; k < 6; k++)
            {
                Vector3 a = On(k, 0.46f, 0.60f, 0), b = On(k + 1, 0.46f, 0.60f, 0), c = On(k, -0.46f, 0.52f, 0.5f), d = On(k + 1, -0.46f, 0.52f, 0.5f), before = On(k - 1, -0.46f, 0.52f, 0.5f);
                F(top, a, b);
                F(a, c, b);
                F(a, before, c);
                F(foot, d, c);
            }
        }

        public void Tick(PersonCast cast, float dt)
        {
            PersonSelf s = PersonState.Self;
            PersonNet net = PersonState.Net;
            PersonCast.One o = cast.Two[0];
            bool alone = s != null && o.Self != null && PersonState.Beside == null && !PersonState.Choosing && s.Work.Person;
            Count(s, alone);
            int made = net.Out("made-once")?.Index ?? -1;
            float door = PersonRoot.At(1, 0, 0, 0, 1) * PersonRoot.Came(4.0f, 5.0f);
            bool stands = alone && made >= 0 && s.Does[made] && !PersonState.Agents && door > 0.01f;
            if (!stands) since = -1;
            else since = since < 0 ? (PersonState.Touched == made ? 0 : Leaves) : since + dt;
            if (edged >= 0) edged += dt;
            if (edged > Edge) edged = -1;
            float line = edged < 0 || !alone ? 0 : PersonRoot.Door(Lens.Future) * Mathf.Clamp01(edged / 0.2f) * Mathf.Clamp01((Edge - edged) / 0.5f);
            Stands = stands;
            if (!stands) Copied = false;
            bool any = stands || line > 0.01f;
            if (go.activeSelf != any) go.SetActive(any);
            if (!any) return;
            System.Array.Clear(place, 0, place.Length);
            if (stands) Goods(cast, o, door);
            if (line > 0.01f) Old(line);
            drawn = true;
            mesh.SetVertices(place, 0, place.Length, MeshUpdateFlags.DontRecalculateBounds);
            mesh.SetUVs(0, first);
            mesh.SetUVs(1, second);
            mesh.SetColors(colour);
        }

        /// <summary>The one that has left the brow, and its copies on their way up the river to those who pay.</summary>
        void Goods(PersonCast cast, PersonCast.One o, float door)
        {
            float future = PersonRoot.Door(Lens.Future);
            Vector3 hand = o.Brow;
            // it leaves the brow and stands ahead of it and a little over it; where one asks what may come, higher, clear of the roads
            Vector3 stand = hand + new Vector3(0.10f, 0.12f + 0.42f * future, 0.40f);
            float out_ = Mathf.SmoothStep(0, 1, since / Leaves), turn = FlowClock.Wrapped * 0.5f;
            Vector3 at = Vector3.Lerp(hand + new Vector3(0, 0.05f, 0), stand, out_) + new Vector3(0, 0.08f * Mathf.Sin(Mathf.PI * out_), 0);
            // a thing of the mind, in its blue: paler or larger it reads as lumps of stone or ice over the head
            Color white = Color.Lerp(GraphStyle.Humans, Color.white, 0.08f) * 1.15f;
            At = at;
            Grown = out_;
            // the first copy has to be well away before the copies are named
            Copied = since > Leaves + 0.3f * Way;
            Body(0, at, 0.8f * Half * (0.35f + 0.65f * out_), turn, white, door);
            cast.Light(PersonGlow.Shine, at, 0.26f, GraphStyle.Humans, 0.16f * door * out_, -0.1f);
            Vector3 head = o.Head;
            Vector3 River(float u)
            {
                PersonRiverLayer.Way(u, head.x, 0, out Vector3 p, out _, out _, out _);
                p = PersonRiverLayer.OnStage(p, u, head.z);
                p.y += 0.04f;
                return p;
            }

            // where the copies are named: among the roads nearer to them, clear of the chances that hang further up
            CopyAt = River(Mathf.Lerp(3.6f, 2.1f, future));
            for (int k = 0; k < Copies; k++)
            {
                float t = since - Leaves - Apart * k;
                if (t < 0) continue;
                t = Mathf.Repeat(t, Way) / Way;
                Vector3 where;

                if (t < 0.22f)
                {
                    float a = t / 0.22f;
                    Vector3 to = River(1.8f), over = 0.5f * (stand + to) + new Vector3(0.20f, 0.22f, 0);
                    where = Vector3.Lerp(Vector3.Lerp(stand, over, a), Vector3.Lerp(over, to, a), a);
                }
                else where = River(Mathf.Lerp(1.8f, 13, (t - 0.22f) / 0.78f));

                Body(k + 1, where, Half * 0.45f * Mathf.Clamp01((1 - t) / 0.12f), turn + 1.3f * k, white, door * Mathf.Lerp(0.85f, 0.5f, t));
            }
        }

        void Body(int which, Vector3 at, float half, float turn, Color tint, float light)
        {
            Quaternion q = Quaternion.Euler(0, turn * Mathf.Rad2Deg, 14);
            for (int j = 0; j < Cuts; j++)
            {
                int v = (which * Cuts + j) * 3;
                float chance = PersonLaw.Chance(j, 77);
                for (int i = 0; i < 3; i++)
                {
                    place[v + i] = at + q * stone[3 * j + i] * half;
                    first[v + i] = new Vector4(i == 0 ? 1 : 0, i == 1 ? 1 : 0, i == 2 ? 1 : 0, 0.25f);
                    second[v + i] = new Vector4(1, 1, 1, chance);
                    colour[v + i] = new Color(tint.r, tint.g, tint.b, light * PersonRoot.Show.x);
                }
            }
        }

        /// <summary>The breadth the road had before, as two dark lines on it as it is now; a road to a side from where it has left the broad one.</summary>
        void Old(float on)
        {
            PersonFieldLayer field = PersonFieldLayer.Now;
            if (field == null || broader < 0) return;
            float dot = Mathf.Max(1, Screen.height / 1080f), far = PersonLaw.Ahead(20) - PersonLaw.Ahead(0);
            Color tint = new Color(0.015f, 0.02f, 0.035f, 1);
            for (int e = 0; e < 2; e++)
            {
                Vector3 last = default;
                bool from = false;
                for (int k = 0; k <= Steps; k++)
                {
                    float z = Mathf.Lerp(0.05f, far, (float)k / Steps);
                    if (!field.Road(broader, z, out Vector3 p, out _) || !field.Road(PersonRoads.Main, z, out Vector3 main, out float broad)) return;
                    old.At(broader, z, out _, out float half);
                    Vector3 point = p + new Vector3((e == 0 ? -1 : 1) * half, 0.03f, 0);
                    bool clear = broader == PersonRoads.Main || Mathf.Abs(p.x - main.x) > broad || Mathf.Abs(p.y - main.y) > 0.08f;
                    if (from && clear)
                    {
                        int v = Facets * 3 + (e * Steps + k - 1) * 4;
                        for (int i = 0; i < 4; i++)
                        {
                            place[v + i] = i < 2 ? last : point;
                            first[v + i] = new Vector4(i % 2 == 0 ? -1 : 1, 3.2f * on * dot, 0, 1);
                            second[v + i] = point - last;
                            colour[v + i] = tint;
                        }
                    }

                    last = point;
                    from = clear;
                }
            }
        }

        /// <summary>
        /// When something has been switched on, the lives are worked out with it and without it, off the main thread; and the road whose
        /// breadth it changed most is found.
        /// </summary>
        void Count(PersonSelf s, bool alone)
        {
            int i = PersonState.Touched;
            if (!alone || rates == null || i < 0 || !s.Does[i])
            {
                added = with_ = without = -1;
                asked = -1;
                return;
            }

            if (work != null)
            {
                if (!work.IsCompleted) return;
                bool failed = work.IsFaulted;
                if (failed) Debug.LogException(work.Exception);
                work = null;
                if (!failed && asked == i && askedOf == PersonState.Version) Found(i);
            }

            if (asked == i && of == PersonState.Version) return;
            PersonNet net = PersonState.Net;
            PersonAsk ask = PersonFieldLayer.Ask(net, s), before = PersonFieldLayer.Ask(net, s);
            before.Does[i] = false;
            string[] ids = new string[net.Outputs.Count];
            for (int k = 0; k < ids.Length; k++) ids[k] = net.Outputs[k].id;
            now = now ?? new PersonLives(rates);
            was = was ?? new PersonLives(rates);
            PersonLives a = now, b = was;
            asked = i;
            of = askedOf = PersonState.Version;
            work = Task.Run(() =>
            {
                a.Run(ask, ids);
                b.Run(before, ids);
            });
        }

        void Found(int i)
        {
            added = i;
            with_ = now.More;
            without = was.More;
            roads.Lay(now);
            old.Lay(was);
            broader = -1;
            float most = 0.012f;
            for (int w = 0; w < PersonRoads.Ways; w++)
            {
                roads.At(w, 1.0f, out _, out float a);
                old.At(w, 1.0f, out _, out float b);
                if (a - b <= most) continue;
                most = a - b;
                broader = w;
            }

            if (PersonState.Touched == i && GraphTime.Now - PersonState.TouchedAt < 3) edged = 0;
        }
    }
}
