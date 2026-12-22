using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// "Who is seen?" Being seen is not money: it does not flow, it evaporates. A white mist comes off the crowns through which the
    /// world looks at others, dense at first, soon torn and gone; a very little condenses into money, and a little drifts to a thin
    /// white cloud beside the golden ring: the most followed people alive, each a light, the higher the more follow them. It comes
    /// apart at its rim as it is fed from below. It touches neither sap nor gold, and all that is golden steps back meanwhile. A click
    /// on a name or on the cloud says who that is and how soon a look is gone; the picture stays where it is. Drawn by Why/ChVapour
    /// with the wealth in the air.
    /// </summary>
    public sealed class ChainSeenLayer : GraphLayer
    {
        public override int Order => 74;

        const string WebPath = "Data/frontier/web";

        /// <summary>Grains of the mist, of what goes up into the cloud, of the drops that condense, and soft lights that make a cloud of it.</summary>
        const int Mist = 4200, Stays = 700, Drops = 60, Haze = 300, Cloudy = 90;

        /// <summary>How dense the mist over television is beside what is judged of it: nobody counted that, so it stays in the background.</summary>
        const float Fainter = 0.45f;

        /// <summary>Grains that leave the cloud at its rim.</summary>
        const int Gone = 520;

        /// <summary>The kinds of mark the shader knows.</summary>
        const int IsMist = 5, IsStay = 6, IsLight = 7, IsDrop = 8, IsGone = 9;

        /// <summary>The four on which the followers were counted, and the name people know each by.</summary>
        static readonly (string node, string known)[] Counted = { ("google", "YouTube"), ("meta", "Instagram"), ("bytedance", "TikTok"), ("xai", "X") };

        /// <summary>What can be picked here: a person, a crown through which one looks, or the cloud.</summary>
        const string Kind = "seen";

        /// <summary>Who is seen on a screen in the room as well, as judged here: nobody counts that for each of them.</summary>
        static readonly HashSet<string> OnScreen = new HashSet<string>(StringComparer.Ordinal) { "film and TV", "sport", "politics", "family and royalty", "religion", "ideas" };

        const string Screen = "television";

        /// <summary>The most names in the cloud, and on a screen held upright, where the ring is next to it.</summary>
        const int Named = 4, NamedTall = 2;

        /// <summary>How wide the cloud is at its foot.</summary>
        const float Breadth = 1.25f;

        static readonly int CloudId = Shader.PropertyToID("_HaCloud");

        public override IEnumerable<string> RequiredTexts => new[] { FrontierSky.Path, WebPath };

        sealed class Seen
        {
            public int Node;
            public string Known;
            public float Millions;
            public LabelSpec Name;
        }

        ChainNet net;
        FrontierSky sky;
        readonly List<Seen> seen = new List<Seen>();
        readonly List<(FrontierSky.Star star, Vector3 at)> stars = new List<(FrontierSky.Star, Vector3)>();
        static readonly List<(int node, string line)> nobody = new List<(int, string)>();
        readonly List<LabelSpec> labels = new List<LabelSpec>();
        readonly HashSet<int> bright = new HashSet<int>();
        LabelSpec[] names;
        LabelSpec foot;

        /// <summary>The first of the four on which the followers were counted, from the left, and the names of all.</summary>
        Seen first;
        string together;
        Vector4[] at, more;
        int[] index;
        string line;

        /// <summary>In how many minutes half of all looks at a post are over, by where it stands, and who found that.</summary>
        readonly Dictionary<string, double> half = new Dictionary<string, double>();
        string halfSource;
        MeshRenderer drawn;
        Vector4 cloud;

        /// <summary>To where the right of the picture is (cosine and sine of the way one looks).</summary>
        Vector2 aside = Vector2.right;

        float white;
        int shown;

        public override void Prepare(GraphContext ctx)
        {
            net = ctx.Shared<ChainNet>(ChainNet.SharedKey);
            sky = ctx.Shared<FrontierSky>(FrontierSky.SharedKey);
            if (net == null || sky == null || sky.Stars.Count == 0) return;
            Look();
            Say(ctx.Text(WebPath));
            if (seen.Count == 0) return;
            ChainVapour v = new ChainVapour();
            int fewer = Application.isMobilePlatform ? 3 : 1;
            float all = 0, most = 0;
            foreach (Seen s in seen)
            {
                all += s.Millions;
                most = Mathf.Max(most, s.Millions);
            }

            foreach (Seen s in seen)
            {
                // the more look, the higher and the wider it goes up
                float part = (s.Known == null ? Fainter : 1) * s.Millions / all, of = Mathf.Pow(s.Millions / most, 0.7f), high = Mathf.Lerp(0.40f, 1.35f, of), wide = Mathf.Lerp(0.7f, 1.7f, of);
                for (int i = 0; i < Mist * part / fewer; i++)
                    v.Streak(IsMist, s.Node, v.U, 0.95f, new Vector4(wide * Mathf.Sqrt(v.U), 6.2831853f * v.U, high * (0.25f + 0.75f * v.U), 0.25f + 0.75f * v.U));
                for (int i = 0; i < Haze * part / fewer; i++)
                    v.Streak(IsMist, s.Node, v.U, 10 + 14 * v.U, new Vector4(0.75f * wide * Mathf.Sqrt(v.U), 6.2831853f * v.U, high * (0.25f + 0.70f * v.U), 0.022f));
                // from the four on which it was counted a little reaches the cloud
                for (int i = 0; s.Known != null && i < Stays / Counted.Length / fewer; i++)
                    v.Streak(IsStay, s.Node, v.U, 0.80f, new Vector4(Mathf.Sqrt(v.U), 6.2831853f * v.U, v.U, 0.35f + 0.65f * v.U));
                for (int i = 0; i < Mathf.Max(4, Drops * part) / fewer; i++)
                    v.Streak(IsDrop, s.Node, v.U, 1.25f, new Vector4(Mathf.Sqrt(v.U), 6.2831853f * v.U, high * (0.30f + 0.35f * v.U), 0.75f));
            }

            foreach ((FrontierSky.Star star, Vector3 place) in stars)
                v.Streak(IsLight, 0, v.U, 0.9f + 1.9f * place.y, new Vector4(place.x, place.y, place.z, 1.1f + 2.2f * place.y));
            // the haze lies where the people are, softer the wider
            for (int i = 0; i < Cloudy; i++)
            {
                bool few = i < Cloudy / 6;
                Vector3 p = few ? Place(0.24f + 0.70f * i / (Cloudy / 6f), v.U, v.U) : stars[(int)((0.12f + 0.88f * v.U) * (stars.Count - 1))].at;
                float wide = Mathf.Lerp(48, 13, Mathf.Sqrt(p.y)) * (0.7f + 0.6f * v.U);
                v.Streak(IsLight, 0, v.U, wide, new Vector4(p.x * 1.1f + (few ? 0 : 0.06f * v.Normal), p.y + (few ? 0 : 0.02f * v.Normal), p.z, (few ? 0.4f : 0.9f) / wide));
            }

            for (int i = 0; i < Gone / fewer; i++)
            {
                Vector3 p = stars[(int)(v.U * (stars.Count - 1))].at;
                v.Streak(IsGone, 0, v.U, 0.9f, new Vector4(p.x, p.y, p.z, 0.55f + 0.7f * v.U));
            }

            (at, more, index) = v.Done();
        }

        /// <summary>
        /// Through which crowns the world looks. The followers of each person were counted on four of them together, and nobody says how
        /// many on which: all four are drawn alike, a quarter each. Those whom one sees on a screen in the room as well shine from there
        /// too. Both are judged, and the words of the cloud say so.
        /// </summary>
        void Look()
        {
            float screen = 0, counted = 0;
            System.Random chance = new System.Random(5);
            foreach (FrontierSky.Star s in sky.Stars)
            {
                if (OnScreen.Contains(sky.Fields[s.Field])) screen += s.Millions;
                else counted += s.Millions;
                stars.Add((s, Place(Mathf.Sqrt(s.Millions / sky.Stars[0].Millions), (float)chance.NextDouble(), (float)chance.NextDouble())));
            }

            foreach ((string node, string known) in Counted) See(node, known, counted / Counted.Length);
            See(Screen, null, screen);
        }

        /// <summary>A place in the cloud at a height (0 to 1): it lies broad where many are and ends in a few, as the ring has its flame. Two chances, 0 to 1.</summary>
        static Vector3 Place(float up, float round, float far)
        {
            float wide = Breadth * (0.05f + 0.95f * Mathf.Exp(-Mathf.Pow(up / 0.24f, 1.25f))), a = 6.2831853f * round, r = wide * Mathf.Sqrt(far);
            return new Vector3(r * Mathf.Cos(a) + 0.10f * Mathf.Sin(5 * up), up + 0.05f * (1 - up) * Mathf.Sin(a + 9 * far), 0.5f * r * Mathf.Sin(a));
        }

        void See(string id, string known, float millions)
        {
            ChainNet.Node n = net.Of(id);
            if (n != null && millions > 0) seen.Add(new Seen { Node = n.Index, Known = known, Millions = millions });
        }

        /// <summary>The one sentence, with how soon half of it is gone where somebody found that.</summary>
        void Say(string web)
        {
            JObject fame = string.IsNullOrEmpty(web) ? null : JObject.Parse(web)["fame"] as JObject;
            foreach (JToken t in fame?["halfLifeMinutes"] as JArray ?? new JArray())
            {
                if (t is JArray { Count: 2 } a) half[(string)a[0]] = (double)a[1];
            }

            foreach (JToken t in fame?["says"] as JArray ?? new JArray())
            {
                if ((string)t["id"] == "post-life") halfSource = (string)t["source"];
            }

            line = !half.TryGetValue("Instagram", out double soon) ? "Being seen is not money, it is mist.\nMost of it is soon gone."
                : $"Being seen is not money, it is mist.\n<size=85%>An Instagram post has had half its looks after \u2248 {Time(soon)}.";
        }

        /// <summary>"52 minutes", "18 hours", "11 days".</summary>
        static string Time(double minutes)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            return minutes < 100 ? minutes.ToString("0", c) + " minutes" : minutes < 60 * 48 ? (minutes / 60).ToString("0", c) + " hours" : (minutes / 1440).ToString("0", c) + " days";
        }

        // ---- what can be picked, and what it says

        const string Followed = "Followers summed over Instagram, TikTok, YouTube and X, 2025; one person can count four times";

        /// <summary>Somebody followed, a crown through which one looks, or all of the cloud: who, how many follow, and how soon a look is over.</summary>
        Card Card(Pick p)
        {
            Card c = new Card { Title = p.Name, Accent = Color.white };
            string after = halfSource == null ? "" : "; how long posts are looked at: " + halfSource;
            if (p.Data is FrontierSky.Star s)
            {
                c.Subtitle = Upper(sky.Fields[s.Field]);
                c.Text = "Followed, not owned: a look is over as soon as the next one comes.";
                c.Row("Followers", ChainOwners.Count(1e6 * s.Millions), color: FrontierLaw.Attention);
                if (half.TryGetValue("Instagram", out double soon)) c.Row("A post has had half its looks after", "\u2248 " + Time(soon));
                c.Source = Followed + after;
            }
            else if (p.Data is Seen of)
            {
                ChainNet.Node n = net.Nodes[of.Node];
                c.Subtitle = of.Known != null ? "Belongs to " + n.Said : null;
                c.Text = of.Known != null ? "People look at people here. The mist is how much; how the four share it is judged." : "Those who are followed are seen here as well. How much is judged: nobody counts it.";
                if (of.Known != null && half.TryGetValue(of.Known, out double soon)) c.Row("A post has had half its looks after", "\u2248 " + Time(soon));
                c.Source = Followed + after;
                c.Button("What it stands on", () => FrontierState.Picked = ChainLayer.PickOf(n));
            }
            else
            {
                c.Text = "Each light is one of them. The higher it stands, the more follow. At its rim the cloud comes apart, from below it is fed.";
                c.Row("People", stars.Count.ToString("N0", CultureInfo.InvariantCulture))
                    .Row("Most followers", ChainOwners.Count(1e6 * stars[0].star.Millions), color: FrontierLaw.Attention)
                    .Row("Fewest", ChainOwners.Count(1e6 * stars[stars.Count - 1].star.Millions), color: FrontierLaw.Attention);
                c.Source = Followed + ". What comes off television is judged";
            }

            return c;
        }

        static string Upper(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        Pick Pickable(string id, string name, object data, Func<Vector3> stand) => new Pick
        {
            Kind = Kind, Id = "seen-" + id, Name = name, Data = data, Stand = () => ChainRoot.ToWorld(stand()), Reach = () => 0
        };

        Pick whole;

        /// <summary>The cloud can be pointed at everywhere, and in it those who have a name there.</summary>
        void Point()
        {
            FrontierPicks.Clear(this);
            bool There() => On && white > 0.6f;
            foreach (float up in new[] { 0.06f, 0.22f, 0.42f, 0.62f, 0.82f })
            {
                float wide = up < 0.15f ? 0.62f : up < 0.3f ? 0.3f : 0;
                foreach (float side in wide > 0 ? new[] { -wide, 0, wide } : new[] { 0f })
                {
                    Pick p = Pickable("cloud", Title, null, () => Of(new Vector3(side, up, 0)));
                    FrontierPicks.Add(this, p, 40, 0, float.PositiveInfinity, There, Mode.Why);
                    whole ??= p;
                }
            }

            for (int k = 0; k + 1 < names.Length; k++)
            {
                (FrontierSky.Star star, Vector3 place) = stars[k];
                FrontierPicks.Add(this, picks[k] = Pickable(star.Name, star.Name, star, () => Of(place)), 16, 0, float.PositiveInfinity, There, Mode.Why);
            }
        }

        const string Title = "The most followed people alive";
        Pick[] picks;

        public override void Upload(GraphContext ctx)
        {
            if (at == null || ChainForm.Now == null) return;
            transform.SetParent(ChainRoot.Transform, false);
            drawn = AddMesh("Seen", ChainVapour.Make("ChainSeen", at, more, index), new Material(Shader.Find("Why/ChVapour")) { name = "ChainSeen", renderQueue = 3260 });
            drawn.enabled = false;
            (at, more, index) = (null, null, null);
            foreach (Seen s in seen)
            {
                bright.Add(s.Node);
                // under its crown, where no mist is
                s.Name = new LabelSpec
                {
                    Text = s.Known ?? net.Nodes[s.Node].Brief, Fixed = true, Hidden = true, OnTop = true, SizePx = 14, Priority = 150, Candidates = false,
                    OnClick = () => FrontierState.Picked = Pickable(net.Nodes[s.Node].id, s.Known ?? net.Nodes[s.Node].Said, s, () => ChainForm.Now.Of(net.Nodes[s.Node]).At),
                    Color = Color.Lerp(GraphStyle.Text, Color.white, 0.4f), Align = TextAlignmentOptions.Center, PixelOffset = new Vector2(0, -15),
                    Fallbacks = new[] { new Vector2(0, -32), new Vector2(-24, -32), new Vector2(24, -32), new Vector2(0, -49), new Vector2(-24, -49), new Vector2(24, -49) }
                };
                labels.Add(s.Name);
            }

            names = new LabelSpec[Mathf.Min(Named, stars.Count) + 1];
            picks = new Pick[names.Length - 1];
            for (int k = 0; k + 1 < names.Length; k++)
            {
                int me = k;
                names[k] = new LabelSpec
                {
                    OnClick = () => FrontierState.Picked = picks[me],
                    Text = stars[k].star.Name, Fixed = true, Hidden = true, OnTop = true, SizePx = 14, Priority = 156 - k, Candidates = false,
                    Color = Color.Lerp(GraphStyle.Text, Color.white, 0.4f)
                };
            }

            foot = names[names.Length - 1] = new LabelSpec
            {
                OnClick = () => FrontierState.Picked = whole,
                Text = Foot, Fixed = true, Hidden = true, OnTop = true, SizePx = 14, Priority = 157, Candidates = false,
                Color = GraphStyle.Text, Align = TextAlignmentOptions.Center, PixelOffset = new Vector2(0, -22)
            };
            labels.AddRange(names);
            ctx.Labels.Replace(this, labels);
            Point();
            FrontierCards.Register(Kind, Card);
            ChainWords.Before.Add(() => On ? line : Then ? Unknown() : null);
            ChainState.BodyLight.Add(n => !On ? null : bright.Contains(n.Index) ? 0.9f : 0.15f);
            ChainState.StreamLight.Add(l => On ? 0.22f * ChainForm.Now.Quiet(l) : null);
        }

        /// <summary>What the cloud is, and what of the mist nobody counted; on a narrow screen that stands with the platforms.</summary>
        const string Foot = "The most followed people alive\n<alpha=#90>how much each platform gives is judged",
            FootUpright = "The most followed\npeople alive", Parts = "\n<alpha=#90>each part is judged";

        /// <summary>The lens asks for it, and nothing else tells its story.</summary>
        bool Asked => FrontierState.Lens == Lens.Attention && FrontierMode.Now == Mode.Why && !ChainRing.Near && ChainRing.Staged == null
                      && ChainState.Main == null && ChainState.Land < 0 && ChainState.Shock == null;

        bool On => Asked && net.Today;

        /// <summary>It asks for it in a year of which nobody looked that up: then this is said, and nothing is shown.</summary>
        bool Then => Asked && !net.Today;

        string Unknown()
        {
            if (unknownOf == net.Now) return unknown;
            unknownOf = net.Now;
            return unknown = $"Who was seen in {net.Moments[net.Now].year}\nwas not looked up.";
        }

        int unknownOf = -1;
        string unknown;

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (names == null || !ChainRoot.Ready) return;
            bool on = On && ChainRoot.Shown > 0.9f && ChainState.Settled01 >= 1;
            white = ChainRoot.Shown <= 0.002f ? 0 : Mathf.MoveTowards(white, on ? 1 : 0, (on ? 0.7f : 1.6f) * GraphTime.Delta);
            ChainPlumesLayer.White = Mathf.SmoothStep(0, 1, white);
            if (drawn.enabled != white > 0) drawn.enabled = white > 0;
            if (on != ChainLentNames.Has(this))
            {
                if (on) ChainLentNames.Take(this, nobody);
                else ChainLentNames.GiveBack(this);
            }

            // beside a person the crowns bear no names: their own words are enough there (at most fourteen at once)
            bool say = on && white > 0.6f && !(PersonState.Self != null && PersonRoot.Stage != null && PersonRoot.Stage.gameObject.activeSelf && !PersonRoot.Leaving);
            if (white > 0)
            {
                // beside the ring, where nothing golden passes: to the right of it, from wherever one looks
                bool tall = ChainRoot.Upright;
                aside = new Vector2(Mathf.Cos(ChainRing.Turn), Mathf.Sin(ChainRing.Turn));
                Vector4 stands = ChainRing.Middle + Turned(new Vector3(tall ? 2.85f : 4.2f, tall ? -1.25f : -1.55f, 0));
                stands.w = tall ? 1.75f : 2.1f;
                Shader.SetGlobalVector(CloudId, stands);
                if (stands != cloud)
                {
                    if (stands.w != cloud.w) Lay(ctx, tall);

                    cloud = stands;
                    for (int k = 0; k + 1 < names.Length; k++) names[k].Data = ChainRoot.ToWorld(Of(stars[k].at));
                    foot.Data = ChainRoot.ToWorld(Of(besides ? Beside : Vector3.zero));
                    foreach (Seen s in seen) s.Name.Data = ChainRoot.ToWorld(Under(s.Node));
                    ctx.Labels.MarkDirty();
                }

                if (Rests(rig) && Aside(rig.Cam, tall) != besides)
                {
                    besides = !besides;
                    Caption(ctx, tall);
                    ctx.Labels.MarkDirty();
                }
            }

            int show = !say ? 0 : ChainRoot.Upright ? 2 : 1;
            if (show == shown) return;
            shown = show;
            foreach (LabelSpec l in labels) l.Hidden = !say;
            // on a narrow screen there is no room for four names on one step: beside the one furthest from the cloud all are named
            foreach (Seen s in seen)
            {
                if (s.Known == null) continue;
                bool all = show == 2 && s == first;
                ctx.Labels.SetText(s.Name, all ? together : s.Known);
                s.Name.PixelOffset = all ? new Vector2(-22, 6) : new Vector2(0, -15);
                ChainLetters.Set(ctx, s.Name, all ? TextAlignmentOptions.Right : TextAlignmentOptions.Center, 14);
                s.Name.Hidden |= show == 2 && !all;
            }

            for (int k = NamedTall; k + 1 < names.Length; k++) names[k].Hidden |= show == 2;
            ctx.Labels.MarkDirty();
        }

        /// <summary>
        /// What the words of the cloud say and where they stand beside what they name, once for each shape of the screen: of every two
        /// stars the right one is named to its right, the other to its left, the first with its number. On a screen held upright the
        /// first stands to the right, one word a line: there is the ring to its left.
        /// </summary>
        void Lay(GraphContext ctx, bool tall)
        {
            ctx.Labels.SetText(foot, tall ? FootUpright : Foot);
            besides &= !tall;
            Caption(ctx, tall);
            foreach (Seen s in seen) ChainLetters.Set(ctx, s.Name, TextAlignmentOptions.Center, 14);
            // all four in two lines, as they stand from left to right
            List<Seen> four = seen.FindAll(s => s.Known != null);
            four.Sort((a, b) => ChainForm.Now.Stand(net.Nodes[a.Node]).x.CompareTo(ChainForm.Now.Stand(net.Nodes[b.Node]).x));
            (first, together, shown) = (four.Count > 0 ? four[0] : null, "", 0);
            for (int k = 0; k < four.Count; k++) together += (k == 0 ? "" : k == four.Count - 1 ? " and " : k == four.Count / 2 ? ",\n" : ", ") + four[k].Known;
            together += Parts;
            for (int k = 0; k + 1 < names.Length; k++)
            {
                LabelSpec l = names[k];
                int other = k ^ 1;
                bool right = tall || other + 1 >= names.Length ? k % 2 == 0 : stars[k].at.x > stars[other].at.x;
                float x = !right ? -12 : tall ? 20 : 12;
                l.PixelOffset = new Vector2(x, tall && right ? -26 : 0);
                l.Fallbacks = new[] { l.PixelOffset + new Vector2(0, -14), l.PixelOffset + new Vector2(0, 14) };
                if (k == 0)
                {
                    string many = ChainOwners.Count(1e6 * stars[0].star.Millions), name = stars[0].star.Name;
                    ctx.Labels.SetText(l, tall ? $"{name.Replace(' ', '\n')}\n<alpha=#B0>{many}" : $"{name}\n<alpha=#B0>{many} followers");
                }

                ChainLetters.Set(ctx, l, right ? TextAlignmentOptions.Left : TextAlignmentOptions.Right, 14);
            }
        }

        /// <summary>Where what the cloud is stands beside it, in the cloud; whether it does; from where one looked when that was decided, and whether one had come to rest.</summary>
        static readonly Vector3 Beside = new Vector3(1.02f * Breadth, 0.16f, 0);
        bool besides, rested;
        Vector4 from;

        /// <summary>Half the breadth of these words on a wide screen, and where they begin and end under the foot of the cloud (label units).</summary>
        const float Half = 118, Begins = 16, Ends = 54;

        void Caption(GraphContext ctx, bool tall)
        {
            foot.PixelOffset = besides ? new Vector2(12, 0) : tall ? new Vector2(9, -30) : new Vector2(0, -34);
            foot.Data = ChainRoot.ToWorld(Of(besides ? Beside : Vector3.zero));
            ChainLetters.Set(ctx, foot, besides ? TextAlignmentOptions.Left : TextAlignmentOptions.Center, 14);
        }

        /// <summary>True once whenever the camera has come to rest.</summary>
        bool Rests(CameraRig rig)
        {
            Vector4 now = new Vector4(rig.Pose.Yaw, rig.Pose.Pitch, rig.Pose.Distance, rig.Cam.pixelWidth);
            bool still = now == from, first = still && !rested;
            (from, rested) = (now, still);
            return first;
        }

        /// <summary>Its words belong under the cloud; where leaves are there they stand beside it, on a wide screen that has the room.</summary>
        bool Aside(Camera cam, bool tall)
        {
            if (tall || cam.WorldToScreenPoint(ChainRoot.ToWorld(Of(Beside))).x + (2 * Half + 24) * LabelSystem.UiScale > cam.pixelWidth) return false;
            Vector2 under = cam.WorldToScreenPoint(ChainRoot.ToWorld(Of(Vector3.zero)));
            float left = under.x - Half * LabelSystem.UiScale, right = under.x + Half * LabelSystem.UiScale, top = under.y - Begins * LabelSystem.UiScale, end = under.y - Ends * LabelSystem.UiScale;
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!n.Here) continue;
                ChainForm.Body b = ChainForm.Now.Of(n);
                Vector2 p = cam.WorldToScreenPoint(ChainRoot.ToWorld(b.At));
                float unit = cam.WorldToScreenPoint(ChainRoot.ToWorld(b.At + Vector3.up)).y - p.y;
                if (p.x + b.Broad * unit > left && p.x - b.Broad * unit < right && p.y + b.Tall * unit > end && p.y - 0.3f * b.Tall * unit < top) return true;
            }

            return false;
        }

        /// <summary>The place under a crown.</summary>
        static Vector3 Under(int node)
        {
            ChainForm.Body b = ChainForm.Now.Of(ChainState.Net.Nodes[node]);
            return b.At - new Vector3(0, b.Tall, 0);
        }

        /// <summary>A way given as whoever looks sees it, to the right, up and away, in chain space.</summary>
        Vector3 Turned(Vector3 p) => new Vector3(p.x * aside.x + p.z * aside.y, p.y, p.z * aside.x - p.x * aside.y);

        Vector3 Of(Vector3 inCloud) => (Vector3)cloud + Turned(new Vector3(inCloud.x, inCloud.y * cloud.w, inCloud.z));
    }
}
