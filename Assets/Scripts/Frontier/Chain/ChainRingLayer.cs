using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The golden ring over the tree: who owns all this (<see cref="ChainOwners"/>), and inside it those who steer. It lies level
    /// over the crown, its rich end on the far side from wherever one looks, and closes last when the tree has come, from the thread
    /// round to the flame. Its light falls on the leaves beneath. A click on it takes the camera up to it. When the year turns, every
    /// grain of it goes along the ring to whoever owned it then, the flame sinks or rises, and others take the seats. This layer
    /// draws it (Why/ChRing), decides how bright each part of the wealth over the tree is (<see cref="ChainRing"/>), and lets it be
    /// pointed at.
    /// </summary>
    public sealed class ChainRingLayer : GraphLayer
    {
        public override int Order => 72;

        /// <summary>
        /// Grains: the body, each the same part of all wealth; the flame, its heart and the sparks that leave it; the thread all the
        /// way round; a ring nobody looked up; those who steer; the breath of light round all of it.
        /// </summary>
        const int Body = 18000, Burning = 3600, Hearts = 90, Sparks = 70, Thread = 3400, Loose = 2200, Seated = 6400, Around = 230, Clasp = 72;

        /// <summary>The kinds of grain the shader knows.</summary>
        const int IsBody = 0, IsFlame = 1, IsThread = 2, IsSpark = 3, IsLoose = 4, IsMark = 5, IsBead = 6, IsGlow = 7, IsHeart = 8;

        /// <summary>The radius of a grain, in units: from near it is a grain, from afar a point of light.</summary>
        const float Fine = 0.0072f;

        /// <summary>Seconds until the ring is closed, until the flame stands, and how many times quicker it opens again.</summary>
        const float Closes = 1.4f, Kindles = 0.9f, Opens = 4f;

        /// <summary>
        /// How much larger the ring is while one looks at it from near, how far it hangs over the crown from afar and from near, and how
        /// high its flame is: from afar on a screen held upright, where the ring is seen more from its side, and on a wide one, and from near.
        /// </summary>
        const float Wider = 0.10f, Hangs = 0.08f, Lifts = 0.30f, Low = 0.86f, LowWide = 1.12f, High = 1.30f;

        /// <summary>
        /// From afar the ring is larger than the form gives it room for, on a screen held upright still more, and hangs a little lower, clear
        /// of the tabs; its body is so many times as thick and as bright as from near, or one would see a thread all the way round.
        /// </summary>
        const float Afar = 1.18f, AfarTall = 1.34f, Lower = 0.12f, Fuller = 2.2f, FullerTall = 1.9f, Brighter = 1.7f;

        /// <summary>Between which tilts one may turn the ring in its own view: from under it, and from over it.</summary>
        static readonly Vector2 Tilts = new Vector2(-16, 40);

        /// <summary>Seconds in which its rich end follows whoever walks round the tree.</summary>
        const float Follows = 0.8f;

        /// <summary>The table by which it is drawn (WhyRing.hlsl): its steps, and the numbers in each.</summary>
        const int Steps = 1024, Wide = 4;

        /// <summary>The radius of the ring while there is no form yet that says it, and seconds until the gold has gone to those who owned it in another year.</summary>
        const float Radius = 2.35f, Flows = 2.2f;

        /// <summary>What the ring is called.</summary>
        static string Title => ChainRing.Then ? "Who owned, who steered" : "Who owns, who steers";

        const string Unknown = "Who owned it then\nwas not looked up", UnknownTall = "Who owned\nit then was\nnot looked up";

        static readonly int BandId = Shader.PropertyToID("_HaBand"), MidId = Shader.PropertyToID("_HaMid"), TurnId = Shader.PropertyToID("_HaTurn"),
            ShowId = Shader.PropertyToID("_HaShow"), PickId = Shader.PropertyToID("_HaPick"), CutId = Shader.PropertyToID("_HaCut"),
            BeadId = Shader.PropertyToID("_HaBead"), LitId = Shader.PropertyToID("_HaLit"), YearId = Shader.PropertyToID("_HaYear");

        ChainNet net;
        ChainOwners[] years;

        /// <summary>Of the year shown; and those who sit in the ring: they are gone before others come.</summary>
        ChainOwners owners, seated;

        /// <summary>The table of each year (null: nobody looked it up), what is drawn this moment, and what was drawn when the year turned.</summary>
        float[][] tables;

        readonly float[] table = new float[Wide * Steps], tableWas = new float[Wide * Steps];
        Texture2D band;

        /// <summary>How far the gold is on its way to those of the year shown; what the flame holds beside that of today, now and when the year turned.</summary>
        float gone = 1, burns = 1, burnt = 1;

        /// <summary>The largest who ever sits on each seat: for so many there are grains.</summary>
        readonly float[] largestOn = new float[ChainOwners.Crowd];

        Vector3[] at, ball;
        Vector4[] more;
        Vector2[] whose;
        int[] index, ballIndex;
        readonly Vector4[] beads = new Vector4[ChainOwners.Crowd + 5], lit = new Vector4[ChainOwners.Crowd + 5];
        readonly float[] bright = new float[ChainOwners.Crowd];

        /// <summary>
        /// The largest of those who steer are named when one asks who holds power: not more than five, on a phone three. Of a year
        /// before today so many always are: they are what is known of it.
        /// </summary>
        const int Largest = 5, LargestTall = 3, LargestThen = 4, LargestThenTall = 2;

        CameraRig rig;

        /// <summary>What one reads first at the ring: whose the thread is, and whose the flame (on a narrow screen in two halves, with the flame between them).</summary>
        LabelSpec thread, flame, few;
        readonly LabelSpec[] largest = new LabelSpec[Largest];
        readonly List<LabelSpec> named = new List<LabelSpec>();
        readonly List<(int node, string line)> spokenOf = new List<(int, string)>();
        object spoken;
        float since, loose, near, wide = Afar, others = 1;
        ChainOwners.Part looked;
        ChainOwners.Bead pointed;
        bool came, back, turned, through, flew, stands, waits, strayed, let;
        int left, turnedAt;

        /// <summary>For so many seconds the camera is still on the way on which this layer has sent it.</summary>
        float ours;

        /// <summary>Where the crown is over which it hangs; where that was when the tree began to move; and how far the tree had come.</summary>
        Vector3 crown, crownWas;
        float settled = 1;

        /// <summary>How far it leans over that crown, for the crown and the shape of the screen it was reckoned for.</summary>
        float leans, shape;
        Vector3 leant;

        /// <summary>In the first view one sees it at least so far from below, height by depth.</summary>
        const float Open = 0.15f;

        // ---- what it is made of

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            if (net == null) return;
            years = new ChainOwners[net.Moments.Count];
            tables = new float[years.Length][];
            int crowd = 0;
            for (int m = 0; m < years.Length; m++)
            {
                years[m] = new ChainOwners(net, m, Radius);
                crowd = Mathf.Max(crowd, years[m].Beads.Length);
                foreach (ChainOwners.Bead b in years[m].Beads) largestOn[b.Index] = Mathf.Max(largestOn[b.Index], b.Size);
            }

            for (int m = 0; m < years.Length; m++) tables[m] = Table(years[m], years[years.Length - 1]);
            Grind(years[years.Length - 1], crowd, Application.isMobilePlatform ? 3 : 1);
            Cast(crowd);
        }

        /// <summary>How thick the ring is at each of its places, whose each dollar is, and with whom a dollar of profit lands: as WhyRing.hlsl reads it.</summary>
        static float[] Table(ChainOwners o, ChainOwners today)
        {
            if (!o.Known) return null;
            // from one year to another one must see the difference, which the root of a share all but hides: beside what it is within the
            // year, the foot of the flame is thicker or thinner than today's as the share of the top hundredth is, and the thread as
            // that of the poorer half
            float foot = 1, thread = 1;
            if (today.Known)
            {
                foot = o.Owned(0.01f) / Mathf.Max(1e-6f, today.Owned(0.01f));
                thread = Mathf.Clamp(Mathf.Sqrt(Mathf.Max(0, 1 - o.Owned(0.5f)) / Mathf.Max(1e-6f, 1 - today.Owned(0.5f))), 0.55f, 1.8f);
            }

            float[] table = new float[Wide * Steps];
            for (int i = 0; i < Steps; i++)
            {
                float at = i / (Steps - 1f);
                float part = at * at * at;
                table[Wide * i] = o.Thick(part) * Mathf.Lerp(foot, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.08f, 0.45f, part)))
                                  * Mathf.Lerp(1, thread, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.35f, 0.6f, part)));
                table[Wide * i + 1] = Mathf.Pow(o.Whose(Mathf.Lerp(o.Burning, 1, at)), 1 / 3f);
                table[Wide * i + 2] = Mathf.Pow(o.Lands(at), 1 / 3f);
            }

            return table;
        }

        sealed class Grains
        {
            public readonly List<Vector3> At = new List<Vector3>();
            public readonly List<Vector4> More = new List<Vector4>();
            readonly System.Random chance = new System.Random(7);

            public float U => (float)chance.NextDouble();

            public float Side => 2 * U - 1;

            public float Normal => Mathf.Sqrt(-2 * Mathf.Log(1 - U)) * Mathf.Cos(6.2831853f * U);

            /// <param name="place">Where along the ring (below 0: on its left side), in its body whose dollar, or round the flame, or who.</param>
            /// <param name="up">How high in it, 0 to 1.</param>
            /// <param name="side">To the inner or the outer side, -1 to 1.</param>
            public void Add(int kind, float place, float up, float side, float light, float size)
            {
                Vector4 rest = new Vector4(side, light, U, size);
                for (int k = 0; k < 3; k++)
                {
                    At.Add(new Vector3(4 * kind + k, place, up));
                    More.Add(rest);
                }
            }
        }

        /// <summary>The grains. Those of its body are dollars: where each lies says the table of the year.</summary>
        void Grind(ChainOwners o, int crowd, int fewer)
        {
            Grains g = new Grains();
            if (o.Known)
            {
                // the breath of light: wide and faint round the flame, close round all of it; it thins out with the ring
                for (int i = 0; i < 6; i++) g.Add(IsGlow, 0, 0.05f + 0.85f * i / 6f, 0, Mathf.Lerp(0.150f, 0.050f, i / 5f), Mathf.Lerp(0.24f, 0.10f, i / 5f));
                g.Add(IsGlow, 0, 0.04f, 0, 0.150f, 0.55f);
                g.Add(IsGlow, 0, 0.10f, 0, 0.055f, 1.40f);
                for (int i = 0; i < Around; i++) g.Add(IsGlow, 2 * (i + 0.5f) / Around - 1, 0, 0, 1, 1);
                for (int i = 0; i < Body / fewer; i++)
                {
                    float dollar = Mathf.Max(1e-5f, g.U), up = Mathf.Pow(g.U, 1.25f);
                    g.Add(IsBody, g.U < 0.5f ? -dollar : dollar, up, g.Side, 0.28f + 0.85f * Mathf.Pow(g.U, 3), 1.15f);
                }

                for (int i = 0; i < Burning / fewer; i++) g.Add(IsFlame, Mathf.Floor(7 * g.U) / 7 + 0.05f * g.Normal, g.U, Mathf.Sqrt(g.U), 0.35f + 0.5f * g.U, 0.95f);
                for (int i = 0; i < Hearts / fewer; i++) g.Add(IsHeart, 0.020f * g.Normal, 0.020f * g.Normal, 0.020f * g.Normal, 0.9f, 1.4f);
                for (int i = 0; i < Sparks / fewer; i++) g.Add(IsSpark, 0, g.U, g.Normal, 0.75f, 1.0f);
                for (int i = 0; i < Thread / fewer; i++) g.Add(IsThread, 2 * (i + g.U) * fewer / Thread - 1, 0, 0, 1.15f + 0.80f * g.U, 1.0f);
                for (int c = 0; c + 1 < o.Parts.Length; c++)
                {
                    for (int j = 0; j < Clasp; j++) g.Add(IsMark, (j % 2 == 0 ? -1 : 1) * o.Parts[c].To, j / 2 / (Clasp / 2f), 0, 0.30f, 0.85f);
                }
            }

            // on those who steer: as many everywhere as they are large
            float all = 0;
            foreach (float size in largestOn) all += size * size;
            for (int k = 0; k < crowd; k++)
            {
                int n = Mathf.RoundToInt(Seated / fewer * largestOn[k] * largestOn[k] / all);
                for (int i = 0; i < n; i++) g.Add(IsBead, k, g.U, g.Side, 0.55f + 0.9f * g.U, 0.85f);
                g.Add(IsGlow, 0, 0, k + 1, 0.055f, 2.2f);
            }

            for (int i = 0; i < Loose / fewer; i++) g.Add(IsLoose, 2 * (i + g.U) * fewer / Loose - 1, g.Normal, Mathf.Clamp(g.Normal, -2, 2), 0.20f + 0.3f * g.U, 1.0f);
            at = g.At.ToArray();
            more = g.More.ToArray();
            index = new int[at.Length];
            for (int i = 0; i < index.Length; i++) index[i] = i;
        }

        /// <summary>The dark balls under the light of those who steer.</summary>
        void Cast(int many)
        {
            const int Round = 7, Rows = 4;
            List<Vector3> v = new List<Vector3>();
            List<Vector2> of = new List<Vector2>();
            List<int> t = new List<int>();
            for (int i = 0; i < many; i++)
            {
                int first = v.Count;
                for (int r = 0; r <= Rows; r++)
                {
                    float up = Mathf.PI * r / Rows;
                    for (int k = 0; k <= Round; k++)
                    {
                        float a = 2 * Mathf.PI * k / Round;
                        v.Add(new Vector3(Mathf.Sin(up) * Mathf.Cos(a), Mathf.Cos(up), Mathf.Sin(up) * Mathf.Sin(a)));
                        of.Add(new Vector2(i, 0));
                    }
                }

                for (int r = 0; r < Rows; r++)
                {
                    for (int k = 0; k < Round; k++)
                    {
                        int a = first + r * (Round + 1) + k, b = a + Round + 1;
                        t.AddRange(new[] { a, a + 1, b, a + 1, b + 1, b });
                    }
                }
            }

            ball = v.ToArray();
            whose = of.ToArray();
            ballIndex = t.ToArray();
        }

        public override void Upload(GraphContext ctx)
        {
            ChainRing.Reset();
            if (net == null || ChainForm.Now == null) return;
            transform.SetParent(ChainRoot.Transform, false);
            for (int m = 0; m < years.Length && ChainForm.Now.RingRadius != Radius; m++) years[m] = new ChainOwners(net, m, ChainForm.Now.RingRadius);
            ChainRing.Years = years;
            owners = seated = ChainRing.Owners;
            band = new Texture2D(Steps, 1, TextureFormat.RGBAFloat, false, true) { name = "RingTable", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
            Lay(1);
            Shader.SetGlobalTexture(BandId, band);
            Material body = new Material(Shader.Find("Why/ChRing")) { name = "Ring", renderQueue = 2011 }, grains = new Material(body) { name = "RingGrains", renderQueue = 3262 };
            body.SetShaderPassEnabled("SRPDefaultUnlit", false);
            grains.SetShaderPassEnabled("UniversalForward", false);
            if (ball.Length > 0) AddMesh("Ring", Balls(), body);
            AddMesh("RingGrains", Points(), grains);
            (at, more, index, ball, whose, ballIndex) = (null, null, null, null, null, null);
            Point();
            thread = Word(158, () => PartPick(ChainRing.Owners.Parts.Length - 1));
            flame = Word(157, () => PartPick(0));
            few = Word(157, () => PartPick(0));
            for (int k = 0; k < Largest; k++)
            {
                int me = k;
                largest[k] = new LabelSpec
                {
                    Text = k < owners.Beads.Length ? ChainOwners.Called(owners.Beads[k].Holder) : "", Fixed = true, Hidden = true, OnTop = true, SizePx = 14, Priority = 150 - k, Color = GraphStyle.Text, Candidates = false,
                    Fallbacks = k < 2 ? new Vector2[1] : null,
                    OnClick = () =>
                    {
                        if (seated == owners && me < owners.Beads.Length) FrontierState.Picked = BeadPick(owners.Beads[me]);
                    }
                };
                named.Add(largest[k]);
            }

            ctx.Labels.Replace(this, named);
            ChainState.BodyLight.Add(n => !ChainRing.Near ? null : ChainRing.Bead != null ? Holds(ChainRing.Bead, n) ? 0.95f : 0.30f : n.gold > 0 || n.level > net.TopNow - 1.5f ? 0.85f : 0.45f);
            ChainState.StreamLight.Add(l => !ChainRing.Near ? null : (ChainRing.Bead != null ? 0.20f : 0.38f) * ChainForm.Now.Quiet(l));
            // before the lens: who has gone up to the ring reads of the ring
            ChainWords.Before.Insert(0, ChainOwnerWords.Sentence);
            ChainOwnerWords.Forget();
            FrontierCards.Register("holder", p => p.Data is ChainNet.Holder h && ChainRing.Owners.BeadOf(h.id) is ChainOwners.Bead b ? ChainOwnerWords.Card(b) : null);
            FrontierState.PickedChanged += Looked;
            // every lens asks its question of the whole tree
            FrontierState.LensChanged += lens => Leave();
            ChainState.Turned += () =>
            {
                // from one year that is known to another it stays closed
                stands &= owners.Known && ChainRing.Known;
                turnedAt = Time.frameCount;
                Point();
                Follow();
            };
            ChainState.ShockChanged += () =>
            {
                if (ChainState.Shock != null) Leave();
            };
            FrontierMode.Changed += mode =>
            {
                // the tree is entered from the front again, not from under the ring
                if (mode != Mode.Why && (ChainRing.Near || ChainRing.Bead != null)) FrontierMode.Forget(Mode.Why);
            };
            FrontierShots.Setting("ring", v => FrontierState.Picked = v == "none" ? null : int.TryParse(v, out int c) && c > 0 ? PartPick(c - 1) : Whole);
            FrontierShots.Setting("holder", v =>
            {
                ChainOwners.Bead b = ChainRing.Owners.BeadOf(v);
                if (b != null) FrontierState.Picked = BeadPick(b);
                else Debug.LogError($"[Why] frontier shots: nobody in the ring is called '{v}'");
            });
        }

        /// <summary>One of the two words at the ring from afar: a click on it shows of whom it speaks.</summary>
        LabelSpec Word(float priority, Func<Pick> of)
        {
            LabelSpec l = new LabelSpec
            {
                Text = Unknown, Fixed = true, Hidden = true, OnTop = true, SizePx = 16.5f, Priority = priority, Color = Color.Lerp(Color.white, FrontierLaw.Capital, 0.22f), Candidates = false,
                OnClick = () =>
                {
                    if (ChainRing.Known) FrontierState.Picked = of();
                }
            };
            named.Add(l);
            return l;
        }

        static bool Holds(ChainOwners.Bead b, ChainNet.Node n)
        {
            foreach (ChainNet.Held h in b.Holder.holds)
            {
                if (h.node == n.Index) return true;
            }

            return false;
        }

        Mesh Points()
        {
            Mesh m = new Mesh { name = "RingGrains", indexFormat = IndexFormat.UInt32 };
            m.SetVertices(at);
            m.SetUVs(0, more);
            m.SetIndices(index, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }

        Mesh Balls()
        {
            Mesh m = new Mesh { name = "Ring" };
            m.SetVertices(ball);
            m.SetUVs(0, whose);
            m.SetIndices(ballIndex, MeshTopology.Triangles, 0, false);
            m.bounds = ChainGpu.Stage;
            return m;
        }

        // ---- what can be pointed at

        /// <summary>Places along the ring that can be hit: from afar all of it is one thing, near each class is one.</summary>
        const int Spots = 56;

        /// <summary>What can be hit of the ring of the year shown.</summary>
        void Point()
        {
            ChainOwners owners = ChainRing.Owners;
            FrontierPicks.Clear(this);
            Whole = new Pick { Kind = "ring", Id = "ring", Name = Title, Stand = () => ChainRoot.ToWorld(ChainRing.Middle), Reach = () => 0 };
            if (!owners.Known) return;
            // however faint a question leaves it, it answers; not where another thing is looked at
            bool There() => ChainRing.Known && ChainRing.Closed > 1 && ChainRing.Light > 0.02f && Unlit;
            for (int k = 0; k < Spots; k++)
            {
                float place = 1 - 2f * k / Spots;
                Hit(new Pick { Kind = "ring", Id = "ring", Name = Title, Stand = () => ChainRoot.ToWorld(ChainRing.At(place)) }, 15, () => !ChainRing.Near && There());
                Hit(PartPick(PartAt(owners, Mathf.Abs(place)), () => ChainRing.At(place)), Miss, () => ChainRing.Near && There());
            }

            foreach (float up in new[] { 0f, 0.3f, 0.6f, 0.9f })
            {
                Hit(new Pick { Kind = "ring", Id = "ring", Name = Title, Stand = () => ChainRoot.ToWorld(ChainRing.At(0, 0, up * ChainRing.High)) }, 15, () => !ChainRing.Near && There());
                Hit(PartPick(0, () => ChainRing.At(0, 0, up * ChainRing.High)), Miss, () => ChainRing.Near && There());
            }

            foreach (ChainOwners.Bead b in owners.Beads)
            {
                Hit(BeadPick(b), 10, () => !ChainRing.Near && There() && ChainRing.Hands > 0.3f);
                Hit(BeadPick(b), 0.6f * Miss, () => ChainRing.Near && There() && ChainRing.Hands > 0.3f);
            }
        }

        /// <summary>In its own view whoever misses the ring by so many pixels has still hit it: a click beside everything leads back.</summary>
        const float Miss = 40;

        void Hit(Pick pick, float radius, Func<bool> when) => FrontierPicks.Add(this, pick, radius, 0, float.PositiveInfinity, when, Mode.Why);

        static int PartAt(ChainOwners owners, float place)
        {
            int k = 0;
            while (k < owners.Parts.Length - 1 && place > owners.Parts[k].To) k++;
            return k;
        }

        /// <summary>The ring as a pick: it takes the camera up there; one class of owners; one who steers.</summary>
        internal static Pick Whole { get; private set; }

        internal static Pick PartPick(int part, Func<Vector3> stand = null)
        {
            ChainOwners.Part[] parts = ChainRing.Owners.Parts;
            ChainOwners.Part p = parts[Mathf.Clamp(part, 0, parts.Length - 1)];
            stand ??= () => ChainRing.At(Mathf.Lerp(p.From, p.To, 0.5f));
            return new Pick { Kind = "ring", Id = "ring-" + p.Index, Name = p.Name, Data = p, Stand = () => ChainRoot.ToWorld(stand()), Named = () => ChainRing.Worded && p.Named };
        }

        internal static Pick BeadPick(ChainOwners.Bead b) => new Pick
        {
            Kind = "holder", Id = b.Holder.id, Name = ChainOwners.Called(b.Holder), Data = b.Holder, Stand = () => ChainRoot.ToWorld(ChainRing.Seat(b)), Reach = () => b.Size * ChainRing.Large,
            Named = () => ChainRing.Worded && b.Named
        };

        /// <summary>Back to the whole tree at once, not step by step.</summary>
        void Leave()
        {
            back = false;
            if (!ChainRing.Near || FrontierMode.Now != Mode.Why) return;
            FrontierState.Picked = null;
            back = false;
        }

        /// <summary>
        /// The year has turned while one looks at the ring: one looks at the same in the other year, or at all of the ring where who
        /// was picked held nothing then. The camera goes with the ring (<see cref="Stand"/>); only what someone holds lies elsewhere.
        /// </summary>
        void Follow()
        {
            if (!ChainRing.Near) return;
            // the camera was on its way to where the ring hung before
            bool flies = turned || rig != null && rig.Flying;
            if (!ChainRing.Known)
            {
                Leave();
                return;
            }

            bool one = ChainRing.Bead != null;
            ChainOwners.Bead b = one ? ChainRing.Owners.BeadOf(ChainRing.Bead.Holder.id) : null;
            FrontierState.Picked = b != null ? BeadPick(b) : !one && ChainRing.Part >= 0 ? PartPick(ChainRing.Part) : Whole;
            turned = waits = one || flies;
        }

        /// <summary>Something was picked, or nothing any more: on the ring, someone in it, or something else.</summary>
        void Looked(Pick p)
        {
            bool was = ChainRing.Near, one = ChainRing.Part >= 0 || ChainRing.Bead != null, why = FrontierMode.Now == Mode.Why;
            bool here = p != null && (p.Kind == "ring" || p.Kind == "holder" && p.Data is ChainNet.Holder of && ChainRing.Owners.BeadOf(of.id) != null) && why;
            ChainRing.Near = here;
            ChainRing.Part = here && p.Data is ChainOwners.Part part ? part.Index : -1;
            ChainRing.Bead = here && p.Data is ChainNet.Holder h ? ChainRing.Owners.BeadOf(h.id) : null;
            turned = here || was;
            waits |= here && ChainState.Settled01 < 1;
            left = 0;
            // from one class a step back is the ring, and from the ring the tree; who steers may have been picked in either
            if (here) through = was && through || ChainRing.Bead == null;
            flew = rig != null && rig.Flying;
            back = p == null && was && one && through && why && !(flew && UI.HudKit.PointerOverUi());
        }

        // ---- where one looks from

        static readonly List<Vector3> corners = new List<Vector3>();

        /// <summary>The ring as it will be when one has come near it: the camera aims at that.</summary>
        static Vector3 Nearby(float part, float up = 0)
        {
            float a = Mathf.PI * part, r = ChainForm.Now.RingRadius * (1 + Wider);
            return ChainForm.Now.Crown + new Vector3(r * Mathf.Sin(a), Lifts + up, r * Mathf.Cos(a));
        }

        static void Round()
        {
            corners.Clear();
            for (int k = 0; k < 8; k++) corners.Add(Nearby(k / 4f));
            corners.Add(Nearby(0, High));
        }

        /// <summary>
        /// The ring's own view, from a little below: the poorer half passes overhead, the flame stands at the back, and under it the
        /// crown on which most of the money rains.
        /// </summary>
        static CameraPose View()
        {
            Round();
            corners.Add(ChainForm.Now.Crown - new Vector3(0, ChainRoot.Upright ? 2.2f : 2.75f, 0));
            return About(ChainRoot.Frame(corners, ChainRoot.Upright ? new Rect(0.07f, 0.47f, 0.86f, 0.32f) : new Rect(0.24f, 0.13f, 0.52f, 0.70f), ChainRoot.Upright ? -12 : -9, 0));
        }

        /// <summary>The same picture, but what it turns about when somebody turns it lies on the axis of the ring.</summary>
        static CameraPose About(CameraPose pose)
        {
            Vector3 ahead = Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * Vector3.forward;
            float further = (ChainRoot.Still(ChainForm.Now.Crown).z - pose.Target.z) / ahead.z;
            pose.Target += further * ahead;
            pose.Distance += further;
            return pose;
        }

        /// <summary>One who steers, and what lies in their hands: clear of the card.</summary>
        static CameraPose View(ChainOwners.Bead b)
        {
            Round();
            int n = 0;
            foreach (ChainNet.Held h in b.Holder.holds)
            {
                ChainNet.Node node = ChainState.Net.Nodes[h.node];
                if (n < ChainPlumesLayer.Threads && node.Here && ++n > 0) corners.Add(ChainForm.Now.Stand(node) - new Vector3(0, 0.3f, 0));
            }

            if (n == 0) corners.Add(ChainForm.Now.Crown - new Vector3(0, 2.4f, 0));
            return About(ChainRoot.Frame(corners, ChainRoot.Upright ? new Rect(0.05f, 0.42f, 0.90f, 0.38f) : new Rect(0.10f, 0.14f, 0.62f, 0.77f), -4, 0));
        }

        void Fly()
        {
            if (back)
            {
                // the cross on a card and Escape only let go; "All" has sent the camera home as well
                back = false;
                if (flew || !rig.Flying) FrontierState.Picked = Whole;
                else turned = false;
                return;
            }

            // another year has to stand first
            waits &= Time.frameCount < turnedAt + 3 || ChainState.Settled01 < 1;
            if (!turned || waits || FrontierMode.Now != Mode.Why || ChainRoot.Shown < 0.97f) return;
            if (ChainRing.Near)
            {
                turned = false;
                if (ChainRing.Known) Send(ChainRing.Bead != null ? View(ChainRing.Bead) : View(), 1.9f);
                return;
            }

            // whoever let go may already have sent the camera somewhere; that it was still on its way up to the ring does not count
            if (rig.Flying && left == 0 && ours <= 0) turned = false;
            else if (++left > 2)
            {
                turned = false;
                Send(ChainRoot.Opening(), 1.6f);
            }
        }

        void Send(CameraPose to, float seconds)
        {
            rig.FlyTo(to, seconds);
            ours = seconds;
        }

        // ---- every frame

        bool turnsOurs;

        public override void Tick(GraphContext ctx, CameraRig camera)
        {
            if (owners == null || !ChainRoot.Ready) return;
            rig = camera;
            // only while its own ring is near, and let go once on leaving: others turn their own bodies the same way
            bool turning = ChainRing.Near && FrontierMode.Now == Mode.Why;
            if (turning) rig.Turns = Tilts;
            else if (turnsOurs) rig.Turns = null;
            turnsOurs = turning;
            ours = rig.Flying ? ours - GraphTime.Delta : 0;
            Year();
            Home();
            if (ChainRoot.Shown <= 0.002f)
            {
                if (!came) return;
                came = false;
                ChainRing.Closed = ChainRing.Light = ChainRing.Hands = ChainRing.Rising = ChainRing.Raining = loose = since = near = 0;
                Give();
                Name(ctx, null);
                Largests(ctx);
                Speak();
                return;
            }

            Stand();
            came = true;
            Close();
            Light();
            Look();
            Fly();
            Give();
            Name(ctx, ChainRing.Staged?.Words == true && ChainRing.Closed > 1.5f ? Reads() : Say());
            Largests(ctx);
            Speak();
        }

        /// <summary>Whoever has pulled the tree away by hand is brought back by Escape, once nothing is picked any more.</summary>
        void Home()
        {
            Keyboard kb = Keyboard.current;
            bool free = FrontierMode.Now == Mode.Why && FrontierState.Picked == null && Unlit && ChainRing.Staged == null && !FrontierWalk.Running && !FrontierState.Placing;
            strayed = free && !rig.Flying && (strayed || rig.UserActive);
            if (free && let && strayed && kb != null && kb.escapeKey.wasPressedThisFrame && !HudKit.TypingInField()) rig.FlyTo(ChainRoot.Opening(), 1.4f);
            let = free;
        }

        /// <summary>
        /// The year has turned: every dollar goes along the ring to whoever owned it then, and the flame sinks or rises. What it does
        /// not know it does not show: the ring of such a year is a loose one (<see cref="Close"/>).
        /// </summary>
        void Year()
        {
            if (owners != ChainRing.Owners)
            {
                owners = ChainRing.Owners;
                Array.Copy(table, tableWas, table.Length);
                burnt = burns;
                gone = owners.Known ? 0 : 1;
            }

            if (gone >= 1) return;
            gone = came ? Mathf.MoveTowards(gone, 1, GraphTime.Delta / Flows) : 1;
            Lay(Mathf.SmoothStep(0, 1, gone));
        }

        /// <summary>The table between the year before and the one shown.</summary>
        void Lay(float part)
        {
            float[] to = tables[net.Now];
            if (to == null) return;
            for (int i = 0; i < table.Length; i++) table[i] = Mathf.LerpUnclamped(tableWas[i], to[i], part);
            band.SetPixelData(table, 0);
            band.Apply(false);
            burns = Mathf.Lerp(burnt, owners.Burning / Mathf.Max(1e-6f, years[years.Length - 1].Burning), part);
            ChainRing.Tall = Mathf.Pow(burns, 0.6f);
            ChainRing.Bright = Mathf.Pow(burns, 0.4f);
        }

        /// <summary>The crown of a smaller tree lies lower: the ring comes down to it and is lifted from it with the highest crowns, and who looks at it goes along.</summary>
        void Hang()
        {
            Vector3 to = ChainForm.Now.Crown, from = crown;
            float now = ChainState.Settled01;
            if (now < settled) crownWas = crown;
            settled = now;
            crown = !came || now >= 1 ? to : Vector3.Lerp(crownWas, to, Mathf.SmoothStep(0, 1, Mathf.Clamp01((now - 0.35f) / 0.65f)));
            if (!came || !ChainRing.Near || rig.Flying || crown == from) return;
            CameraPose pose = rig.Pose;
            pose.Target += ChainRoot.Still(crown) - ChainRoot.Still(from);
            rig.SetPose(pose);
        }

        /// <summary>Over the crown, its rich end on the far side; when one comes near it lifts off a little and its flame grows.</summary>
        void Stand()
        {
            Hang();
            float to = rig.Pose.Yaw - ChainRoot.Turned, now = ChainRing.Turn * Mathf.Rad2Deg;
            now = came ? now + Mathf.DeltaAngle(now, to) * (1 - Mathf.Exp(-GraphTime.Delta / Follows)) : to;
            ChainRing.Turn = Mathf.Repeat(now + 180, 360) * Mathf.Deg2Rad - Mathf.PI;
            near = Mathf.MoveTowards(near, ChainRing.Near && ChainRing.Known ? 1 : 0, GraphTime.Delta / 1.7f);
            float n = Mathf.SmoothStep(0, 1, near), above = Mathf.Clamp01((rig.Pose.Pitch - ChainRoot.Pitch) / 40);
            // from above the flame stands behind the ring and would leave the picture: there it is lower; and on a wide screen, where the
            // tabs stand over it, the ring from afar is lower and narrower as well, clear of them and of the names under it
            float under = ChainRoot.Upright ? 0 : above;
            // on a narrow screen the white cloud needs the room beside it
            wide = ChainRoot.Upright ? Mathf.Lerp(AfarTall, 1, ChainPlumesLayer.White) : Afar;
            ChainRing.Middle = crown + new Vector3(0, Mathf.Lerp(Hangs - (ChainRoot.Upright ? 0 : Lower) - 0.32f * under, Lifts, n), 0);
            ChainRing.Radius = ChainForm.Now.RingRadius * Mathf.Lerp(wide * (1 - 0.10f * under), 1 + Wider, n);
            if (leant != crown || shape != ScreenLayout.Aspect)
            {
                (leant, shape) = (crown, ScreenLayout.Aspect);
                Vector3 way = crown + new Vector3(0, Hangs - (ChainRoot.Upright ? 0 : Lower), 0) - ChainRoot.EyeOf(ChainRoot.Opening());
                leans = Mathf.Clamp(Open - way.y / Mathf.Sqrt(way.x * way.x + way.z * way.z), 0, 1.6f * Open);
            }

            ChainRing.Lean = leans * (1 - n);
            ChainRing.Large = 1 + 0.12f * n;
            ChainRing.Full = Mathf.Lerp(ChainRoot.Upright ? FullerTall : Fuller, 1, Mathf.Max(n, ChainPlumesLayer.White));
            float afar = ChainRoot.Upright ? Low * (1 - 0.70f * above) : LowWide * Mathf.Max(0.2f, 1 - 1.1f * above);
            ChainRing.High = ChainRing.Tall * Mathf.Lerp(afar, High * (1 - 0.70f * above), n);
        }

        /// <summary>It closes when the tree stands, and opens first when all of it leaves or a year comes nobody looked up; not when somebody lets go of something.</summary>
        void Close()
        {
            float dt = GraphTime.Delta;
            bool there = FrontierMode.Now == Mode.Why && ChainRoot.Shown > 0.96f;
            stands = there && (stands || Time.frameCount > turnedAt + 2 && (ChainState.Settled01 >= 1 && ChainState.Running01 > 0.5f || !Unlit));
            bool here = there && stands;
            float want = here && ChainRing.Known ? ChainRing.Staged?.Closed ?? 2 : 0, closed = ChainRing.Closed;
            float speed = want < closed ? Opens : closed < 1 ? 1 / Closes : 1 / Kindles;
            ChainRing.Closed = Mathf.MoveTowards(closed, closed < 1 && want > 1 ? 1 : want, speed * dt);
            since = here && ChainRing.Closed >= 1.9f || here && !ChainRing.Known ? since + dt : 0;
            loose = Mathf.MoveTowards(loose, !ChainRing.Known && ChainState.Settled01 > 0.5f && ChainRoot.Shown > 0.9f && Unlit ? 1 : 0, 1.4f * dt);
        }

        /// <summary>Nothing of the tree is picked, and nothing has stopped.</summary>
        static bool Unlit => ChainState.Main == null && ChainState.Land < 0 && ChainState.Shock == null;

        void Light()
        {
            float ring = 1, hands = 1, rising = 1, raining = 1;
            if (ChainRing.Staged is RingStage s) (ring, hands, rising, raining) = (s.Ring, s.Hands, s.Rising, s.Raining);
            // something else is looked at: a faint ring over it, and none where it would stand behind the interface
            else if (!Unlit && ChainRoot.OnScreen(ChainRing.At(0, 0, ChainRing.High), rig.Pose).y > (!ChainRoot.Upright ? 0.43f : ChainState.Shock != null ? Mathf.Min(0.31f, ChainStopLayer.Top) : 0.31f)) ring = hands = rising = raining = 0;
            else if (ChainState.Shock != null) (ring, hands, rising, raining) = (0.10f, 0, 0.6f, 0);
            else if (!Unlit) (ring, hands, rising, raining) = (0.10f, 0, 0, 0);
            else if (ChainRing.Bead != null) (ring, hands, rising, raining) = (0.45f, 1.15f, 0, 0);
            else if (ChainRing.Part >= 0) (hands, rising, raining) = (0.35f, 0.35f, 0.2f);
            else if (ChainRing.Near) (ring, hands, rising, raining) = (1, 1.1f, 1.1f, 1.1f);
            else
            {
                switch (FrontierState.Lens)
                {
                    case Lens.Power:
                        (ring, hands, rising, raining) = (0.40f, 1.5f, 0.15f, 0.15f);
                        break;
                    case Lens.Attention:
                        (ring, hands, rising, raining) = (0.035f, 0.05f, 0, 0);
                        break;
                    case Lens.Future:
                        (ring, hands, rising, raining) = (0.6f, 0.6f, 0.6f, 0.6f);
                        break;
                }
            }

            // what was poured back in a year before today nobody looked up
            if (!net.Today) raining = 0;
            // another year is coming: first those who sit there leave and what is in the air has arrived, then the others come
            bool turns = ChainState.Running01 < 0.98f;
            if (!ChainRing.Known || turns || seated != owners) hands = 0;
            if (turns) rising = raining = 0;
            float step = 1.8f * GraphTime.Delta, fades = turns ? 2 * step : step;
            ChainRing.Light = Mathf.MoveTowards(ChainRing.Light, ring, step);
            ChainRing.Hands = Mathf.MoveTowards(ChainRing.Hands, since > 0 ? hands : 0, fades);
            ChainRing.Rising = Mathf.MoveTowards(ChainRing.Rising, since > 0.4f || ChainState.Shock != null || ChainRing.Staged != null ? rising : 0, fades);
            ChainRing.Raining = Mathf.MoveTowards(ChainRing.Raining, since > 0.9f ? raining : 0, fades);
            if (seated == owners || ChainRing.Hands > 0.01f) return;
            seated = owners;
            Array.Clear(bright, 0, bright.Length);
        }

        /// <summary>Which class of owners is lit before the others: the one that was picked, else the one the pointer is on; and who of those who steer.</summary>
        void Look()
        {
            object on = ChainRing.Pointed ?? FrontierPicks.Hovered?.Data;
            pointed = !ChainRing.Near ? null : on as ChainOwners.Bead ?? (on is ChainNet.Holder h ? owners.BeadOf(h.id) : null);
            ChainOwners.Part want = ChainRing.Part >= 0 ? owners.Parts[ChainRing.Part] : ChainRing.Near && ChainRing.Bead == null ? on as ChainOwners.Part : null;
            // one after the other: first all is as bright again
            float to = looked != want || want == null ? 1 : ChainRing.Part >= 0 ? 0.22f : 0.55f;
            others = Mathf.MoveTowards(others, to, 2.4f * GraphTime.Delta);
            if (others >= 1) looked = want;
        }

        void Give()
        {
            Vector3 m = ChainRing.Middle;
            float shown = Mathf.Clamp01(ChainRing.Closed - 1);
            Shader.SetGlobalVector(MidId, new Vector4(m.x, m.y, m.z, ChainRing.Radius));
            Shader.SetGlobalVector(TurnId, new Vector4(Mathf.Cos(ChainRing.Turn), Mathf.Sin(ChainRing.Turn), ChainRing.Large, ChainRing.High));
            Shader.SetGlobalVector(YearId, new Vector4(ChainRing.Bright, ChainRing.Full, Mathf.Lerp(Brighter, 1, near) * (1 - 0.6f * ChainPlumesLayer.White), ChainRing.Lean));
            Shader.SetGlobalVector(ShowId, new Vector4(ChainRing.Light, ChainRing.Closed, ChainRing.Light * shown * ChainRoot.Shown, near));
            Shader.SetGlobalVector(PickId, new Vector4(looked == null || looked.Index == 0 ? -1 : looked.From, looked?.To ?? 2, others, loose));
            Vector4 cut = new Vector4(-1, -1, -1, Fine);
            for (int i = 0; i < 3 && i + 1 < owners.Parts.Length; i++) cut[i] = owners.Parts[i].To;
            Shader.SetGlobalVector(CutId, cut);
            // from afar those who steer are small lights, from near one sees how large each is
            float size = Mathf.Lerp(0.74f, 1, near) * ChainRing.Large, light = Mathf.Lerp(1.5f, 1, near) * ChainRing.Hands;
            for (int i = 0; i < ChainOwners.Crowd; i++)
            {
                if (i >= seated.Beads.Length)
                {
                    lit[i].x = 0;
                    continue;
                }

                ChainOwners.Bead b = seated.Beads[i];
                beads[i] = new Vector4(b.Place, b.In, b.Size * size, b.State ? 1 : 0);
                float of = ChainRing.Bead == null ? pointed == b ? 1.7f : 1 : ChainRing.Bead == b ? 1.6f : pointed == b ? 0.8f : 0.30f, part = b.Size / largestOn[i];
                if (words.width > 0 && words.Contains(Seen(ChainRing.Seat(b)))) of = 0.12f;
                bright[i] = Mathf.MoveTowards(bright[i], of * b.Light, 2.5f * GraphTime.Delta);
                lit[i] = new Vector4(bright[i] * light, part * part, 0, 0);
            }

            Shader.SetGlobalVectorArray(BeadId, beads);
            Shader.SetGlobalVectorArray(LitId, lit);
        }

        /// <summary>What stands beside the ring at the first glance; null: nothing.</summary>
        string Say()
        {
            if (ChainRing.Near || !Unlit || ChainRing.Staged != null || ChainScene.Before) return null;
            bool tall = ChainRoot.Upright, then = !net.Today;
            if (!ChainRing.Known) return loose > 0.6f ? tall ? UnknownTall : Unknown : null;
            if (ChainRing.Closed < 1.9f || seated != owners || FrontierState.Lens == Lens.Attention || FrontierState.Lens == Lens.Power && !then) return null;
            return Reads();
        }

        /// <summary>Whose the thread is: with that one knows how to read the ring.</summary>
        string Reads() => ChainRing.Known ? owners.Parts[owners.Parts.Length - 1].Afar : null;

        /// <summary>
        /// The two words stand clear of the ring from wherever one looks, and only while it is large enough for them: that of the flame
        /// beside it, in the dark between the body and the thread, that of the thread at the right end of the ring. On a narrow screen
        /// the flame stands in the middle of its own line, and in a year before today the word of the thread over it, where the smaller
        /// tree leaves room. A ring nobody looked up has one word, beside it.
        /// </summary>
        void Name(GraphContext ctx, string say)
        {
            bool tall = ChainRoot.Upright, known = ChainRing.Known, over = tall && known && ChainRing.Then;
            words = default;
            float end = Rightmost();
            Vector2 rich = default, side = default, poor = default;
            if (say != null)
            {
                (poor, side, rich) = (Seen(ChainRing.At(1)), Seen(ChainRing.At(end)), Seen(ChainRing.At(0)));
                if (known && 2 * Mathf.Abs(side.x - rich.x) < (tall ? RoomyTall : Roomy)) say = null;
            }

            bool two = known && say != null;
            string[] line = two && tall ? owners.Parts[0].Narrow : null;
            float px = thread.SizePx, half = 0.6f * px * (tall ? 1 : 2), body = two ? 1.6f * Drawn(0.02f) * ChainRoot.PixelsAtOne / (LabelSystem.UiScale * Mathf.Max(0.05f, deep)) : 0, open = poor.y - rich.y;
            // in the dark between them; seen so far from the side that there is none, clear over both
            float high = open - body > 2 * half + 6 ? 0.5f * (body + open) : Mathf.Max(body, open) + half + 5;
            bool changed = Word(ctx, thread, two && tall && !over ? owners.Parts[owners.Parts.Length - 1].Narrow[0] : say, ChainRing.At(over ? 1 : end), over ? new Vector2(0, 1.2f * px + 9) : new Vector2(tall ? 10 : 18, 0),
                over ? TextAlignmentOptions.Center : TextAlignmentOptions.Left);
            changed |= Word(ctx, flame, line != null ? line[1] : two ? owners.Parts[0].Afar : null, ChainRing.At(0), new Vector2(tall ? 11 : 14, high), TextAlignmentOptions.Left);
            changed |= Word(ctx, few, line?[0], ChainRing.At(0), new Vector2(-11, high), TextAlignmentOptions.Right);
            if (two) words = Room(flame, rich);
            if (line != null) words.xMin = Room(few, rich).xMin;
            if (changed) ctx.Labels.MarkDirty();
        }

        /// <summary>
        /// The place of the ring that lies furthest to the right for whoever looks: a little nearer to them than its side, and another
        /// one as long as its rich end still follows them.
        /// </summary>
        float Rightmost()
        {
            Vector3 way = ChainRing.Middle - ChainRoot.EyeOf(rig.Pose);
            float far = Mathf.Max(0.01f, Mathf.Sqrt(way.x * way.x + way.z * way.z)), to = Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg - ChainRoot.Turned;
            return 0.5f + (Mathf.Asin(Mathf.Min(0.9f, ChainRing.Radius / far)) * Mathf.Rad2Deg + Mathf.DeltaAngle(ChainRing.Turn * Mathf.Rad2Deg, to)) / 180;
        }

        /// <summary>Half the breadth of the ring at a place as it is drawn (HaThick in WhyRing.hlsl).</summary>
        float Drawn(float place)
        {
            float bare = owners.Thick(place);
            return ChainRing.Large * bare * Mathf.Lerp(ChainRing.Full, 1, Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.012f, 0.11f, bare)));
        }

        /// <summary>So broad the ring is on the screen at least while the two words stand at it (label units).</summary>
        const float Roomy = 400, RoomyTall = 240;

        /// <summary>Where the words of the flame stand (label units): nobody's light shines through them.</summary>
        Rect words;

        /// <summary>How far the ring is from the eye.</summary>
        float deep = 1;

        /// <summary>Where a place of the chain is on the screen, in label units from its lower left corner.</summary>
        Vector2 Seen(Vector3 chain)
        {
            Vector3 p = rig.Cam.WorldToScreenPoint(ChainRoot.ToWorld(chain));
            deep = p.z;
            return new Vector2(p.x, p.y) / LabelSystem.UiScale;
        }

        /// <summary>The room of a word that stands at this place of the screen.</summary>
        static Rect Room(LabelSpec l, Vector2 at)
        {
            Vector2 half = new Vector2(0.5f * l.Width, 0.62f * l.Lines * l.SizePx), mid = at + l.PixelOffset + new Vector2(l.Align == TextAlignmentOptions.Left ? half.x : l.Align == TextAlignmentOptions.Right ? -half.x : 0, 0);
            return new Rect(mid - half, 2 * half);
        }

        /// <summary>Whether something of it is another than before.</summary>
        static bool Word(GraphContext ctx, LabelSpec l, string says, Vector3 stands, Vector2 off, TextAlignmentOptions side)
        {
            bool show = says != null, changed = l.Hidden == show;
            l.Hidden = !show;
            if (!show) return changed;
            if (l.Text != says) ctx.Labels.SetText(l, says);
            ChainLetters.Set(ctx, l, side, 16.5f);
            changed |= (l.PixelOffset - off).sqrMagnitude > 0.01f;
            l.PixelOffset = off;
            stands = ChainRoot.ToWorld(stands);
            if ((stands - l.Data).sqrMagnitude <= 1e-9f) return changed;
            l.Data = stands;
            return true;
        }

        /// <summary>The names of the largest who steer, under them, between the ring and the crowns: in the lens "Power", and of a year before today.</summary>
        void Largests(GraphContext ctx)
        {
            bool show = came && !ChainScene.Before && ChainRing.Known && ChainRing.Hands > 0.5f && ChainRing.Closed > 1.9f && ChainRing.Staged == null && !ChainRing.Near && Unlit && seated == owners;
            bool changed = false, few = ChainRoot.Upright, then = !net.Today;
            show &= FrontierState.Lens == Lens.Power || then && FrontierState.Lens != Lens.Attention;
            int most = then ? few ? LargestThenTall : LargestThen : few ? LargestTall : Largest;
            for (int k = 0; k < Largest; k++)
            {
                LabelSpec l = largest[k];
                bool on = show && k < seated.Beads.Length && k < most;
                if (l == null) continue;
                changed |= l.Hidden == on;
                l.Hidden = !on;
                if (!on) continue;
                ChainOwners.Bead b = seated.Beads[k];
                string says = then ? ChainLetters.InTwo(ChainOwners.Called(b.Holder)) : ChainOwners.Called(b.Holder);
                if (l.Text != says) ctx.Labels.SetText(l, says);
                l.Color = b.State ? Color.Lerp(GraphStyle.Text, FrontierLaw.State, 0.3f) : Color.Lerp(GraphStyle.Text, FrontierLaw.Capital, 0.35f);
                // the two next to the flame straight under it, the others drawn outward, clear of them; on a narrow screen all are
                bool straight = k < 2 && !few;
                ChainLetters.Set(ctx, l, straight ? TextAlignmentOptions.Center : b.Place < 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Left, 14);
                l.PixelOffset = new Vector2(straight ? 0 : (b.Place < 0 ? 1 : -1) * (then ? 3 : 14), -5 - (says.IndexOf('\n') > 0 ? 1.2f : 0.6f) * l.SizePx);
                // clear of the body of the ring, which is seen under them
                Vector3 under = ChainRing.At(b.Place, 0, -0.35f * Drawn(b.Place));
                // where a name of the tree stands under one next to the flame, it is named over it
                if (l.Fallbacks != null) l.Fallbacks[0] = new Vector2(0, Seen(ChainRing.Seat(b, 0, b.Size)).y - Seen(under).y + 0.6f * l.Lines * l.SizePx + 5);
                Vector3 to = ChainRoot.ToWorld(under);
                if ((to - l.Data).sqrMagnitude < 1e-9f) continue;
                l.Data = to;
                changed = true;
            }

            if (changed) ctx.Labels.MarkDirty();
        }

        /// <summary>
        /// The names in the tree while one looks at the ring: none of the ring itself, whose own words speak of its crowns; of one who
        /// steers the firms they hold, with how much of each. Afterwards all is as it was.
        /// </summary>
        void Speak()
        {
            object now = !came || !ChainRing.Near || !ChainRing.Known ? null : ChainRing.Bead != null ? (object)ChainRing.Bead.Holder : this;
            if (ReferenceEquals(now, spoken)) return;
            spoken = now;
            ChainLentNames.GiveBack(this);
            if (now == null) return;
            spokenOf.Clear();
            if (now is ChainNet.Holder h)
            {
                List<ChainNet.Held> held = new List<ChainNet.Held>(h.holds);
                held.Sort((a, b) => ChainOwnerWords.Weight(b).CompareTo(ChainOwnerWords.Weight(a)));
                for (int k = 0; k < held.Count && k < (ChainRoot.Upright ? ChainOwnerWords.Firms : ChainPlumesLayer.Threads); k++) spokenOf.Add((held[k].node, ChainOwnerWords.Part(held[k])));
            }

            ChainLentNames.Take(this, spokenOf);
        }
    }
}
