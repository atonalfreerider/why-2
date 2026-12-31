using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The chain of causes, all that no form has to care about: it reads the network, holds the stage, carries every actor from
    /// its place on the map to its place in the chain, and from there to where it stood in another year, and gives picks, what can
    /// be looked up, the shock and the shaders' tables. When something is picked it sends the camera to where all that lights up can
    /// be seen (<see cref="ChainView"/>). The form (<see cref="ChainForm"/>) says where things stand and draws them.
    /// </summary>
    public sealed class ChainLayer : GraphLayer
    {
        public override int Order => 50;
        public override string[] Needs => FrontierLand.Alone;

        public override IEnumerable<string> RequiredTexts => new[] { ChainNet.Path, ChainNet.PastPath };

        /// <summary>Seconds in which the streams dry up, everything glides to its place in another year, and the streams run again.</summary>
        const float Dry = 0.1f, Glide = 1.65f, Flow = 0.6f;

        /// <summary>Seconds in which what belongs to a picked thing takes its place round it, and goes back.</summary>
        const float Gather = 1.5f;

        /// <summary>How near a click must come on a wide screen, px of one 1080 high; and a finger to a crown that has its name, and to one without: 44 points and less.</summary>
        const float Near = 12, NearNamed = 81, NearNameless = 34;

        /// <summary>Below this light a crown has stepped back: it can still be clicked, but says nothing when pointed at.</summary>
        const float Dark = 0.2f;

        /// <summary>Whether pointing at a thing says nothing: it stands in the dark.</summary>
        internal static bool Quiet(int node) => ChainState.Glow[node] < Dark;

        /// <summary>Names at the first glance on a screen held upright.</summary>
        const int NamedTall = 6;

        ChainNet net;
        ChainGpu gpu;
        ChainForm.Body[] stand, was;
        bool[] rises, stood, stands;
        Vector3[] from;
        Pick[] picks;
        bool[] first;
        int laid = -1, ranked = -1;
        float dried, glided = 1, lasts = Glide;
        bool came;

        static ChainLayer now;
        readonly Dictionary<string, ChainNet.Node> byName = new Dictionary<string, ChainNet.Node>(StringComparer.OrdinalIgnoreCase);

        public override void Prepare(GraphContext ctx)
        {
            string text = ctx.Text(ChainNet.Path);
            if (string.IsNullOrEmpty(text)) return;
            net = ChainNet.Load(text, ctx.Text(ChainNet.PastPath), ctx.Shared<FrontierLand>(FrontierLand.SharedKey));
            ctx.Share(ChainNet.SharedKey, net);
        }

        public override void Upload(GraphContext ctx)
        {
            ChainState.Reset(net);
            ChainCrossing.Forget();
            ChainGpu.Now = null;
            now = null;
            if (net == null) return;
            now = this;
            ChainRoot.Create(ctx.Root);
            gpu = ChainGpu.Now = new ChainGpu(net);
            stand = new ChainForm.Body[net.Nodes.Count];
            was = new ChainForm.Body[net.Nodes.Count];
            rises = new bool[net.Nodes.Count];
            stood = new bool[net.Nodes.Count];
            stands = new bool[net.Nodes.Count];
            from = new Vector3[net.Nodes.Count];
            picks = new Pick[net.Nodes.Count];
            first = new bool[net.Nodes.Count];
            foreach (ChainNet.Node n in net.Nodes)
            {
                int i = n.Index;
                picks[i] = Of(n, n.name);
                // no name calls itself up for a crown that stands in the dark
                picks[i].Named = () => Quiet(i);
                FrontierPicks.Add(this, picks[i], Near, 0, float.PositiveInfinity, () => ChainState.Glow[i] > 0.05f, Mode.Why);
                // a finger takes the nearest that has its name, else the nearest
                FrontierPicks.Add(this, picks[i], NearNamed, 0, float.PositiveInfinity, () => ChainRoot.Upright && Named(i), Mode.Why);
                FrontierPicks.Add(this, picks[i], NearNameless, 0, float.PositiveInfinity, () => ChainRoot.Upright && ChainState.Glow[i] > 0.05f, Mode.Why);
            }

            FrontierCards.Register("holder", Steers);
            FrontierState.PickedChanged += Took;
            ChainWords.Forget();
            ChainView.Reset();
            Searchable();
            int[] stops = new int[net.Moments.Count];
            for (int m = 0; m < stops.Length; m++) stops[m] = net.Moments[m].year;
            FrontierMode.Words[(int)Mode.Why] = new ModeWords
            {
                Sentence = ChainWords.Sentence, Questions = ChainWords.Questions, Key = ChainWords.Key, Light = () => ChainForm.Now?.Light, Find = Find,
                Years = () => (1, 0), Stops = stops.Length > 1 ? stops : null, YearNote = () => "", YearPlace = () => ChainTree.Land
            };
            FrontierShots.Setting("mode", v =>
            {
                ChainRoot.SetAssemble(-1f);
                FrontierMode.Set((Mode)Enum.Parse(typeof(Mode), v, true), 0);
            });
            FrontierShots.Setting("modefly", v =>
            {
                string[] p = v.Split(',');
                Mode m = (Mode)Enum.Parse(typeof(Mode), p[0], true);
                float sec = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 2.6f;
                FrontierMode.Set(m, sec);
            });
            FrontierShots.Setting("assemble", v =>
            {
                float a = float.Parse(v, CultureInfo.InvariantCulture);
                ChainRoot.SetAssemble(a);
                if (a >= 0f)
                {
                    Leave();
                }
            });
            FrontierShots.Setting("assemblefly", v =>
            {
                string[] p = v.Split(',');
                float target = float.Parse(p[0], CultureInfo.InvariantCulture);
                float sec = p.Length > 1 ? float.Parse(p[1], CultureInfo.InvariantCulture) : 7.5f;
                if (!ChainRoot.Assembling) Leave();
                ChainRoot.FlyAssemble(target, sec, true);
            });
            FrontierShots.Setting("node", v => FrontierState.Picked = v == "none" ? null : PickOf(net.Of(v)));
            FrontierShots.Setting("nodezoom", v =>
            {
                string[] p = v.Split(',');
                if (p[0] == "none")
                {
                    FrontierState.Picked = null;
                    GraphRoot.Instance?.Rig?.FlyTo(ChainRoot.Opening(), 1.6f);
                    return;
                }
                ChainNet.Node n = net.Of(p[0]);
                if (n == null || ChainGpu.Now == null) return;
                FrontierState.Picked = PickOf(n);
                float dist = p.Length > 1 && float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out float d) ? d : 3.4f;
                float sec = p.Length > 2 && float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out float s) ? s : 1.7f;
                CameraRig rig = GraphRoot.Instance?.Rig;
                if (rig == null) return;
                Vector3 world = ChainRoot.ToWorld(ChainGpu.Now.At[n.Index]);
                CameraPose cur = rig.Pose;
                rig.FlyTo(new CameraPose { Target = world, Yaw = cur.Yaw, Pitch = 8f, Distance = dist }, sec);
            });
            FrontierShots.Setting("land", v => FrontierState.Picked = UI.FrontierPlaces.Land(FrontierRoot.Land.ZoneOf(v)));
            FrontierShots.Setting("recite", Recite);
            FrontierShots.Setting("stop", v =>
            {
                int zone = FrontierRoot.Land.ZoneOf(v);
                if (v == "none") ChainState.EndShock();
                else if (zone >= 0) ChainState.Stop(zone, FrontierRoot.Land.Zones[zone].name);
                else if (net.Of(v) is ChainNet.Node n) ChainState.Stop(n);
                else Debug.LogError($"[Why] frontier shots: nobody knows '{v}', which should stop");
            });
            FrontierShots.Setting("month", v =>
            {
                ChainState.Months = float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture);
                ChainState.Running = false;
            });
        }

        // ---- what can be picked, and looked up

        /// <summary>Something was picked, here or on the map: its chain lights up.</summary>
        void Took(Pick p)
        {
            ChainNet.Node n = NodeOf(p);
            if (n == null && p != null && p.Kind == "zone") ChainState.PickLand(p.Zone);
            else ChainState.Pick(n != null && n.Here ? n : null);
            // looked up on the map, where it has no place: one goes to where it has one
            if (p == null || p.Stand == null || n == null && !(p.Data is ChainNet.Holder) || FrontierMode.Now != Mode.Where) return;
            FrontierMode.Now = Mode.Why;
            if (FrontierState.Picked == null) FrontierState.Picked = p; // nothing on the Tree itself goes by that name
        }

        /// <summary>Where a pick stands in the chain, and how near to come; null: it has a place only on the map.</summary>
        (Vector3 at, float distance)? Find(Pick p)
        {
            ChainNet.Node n = NodeOf(p);
            if (n != null && !n.Here || n == null && p.Kind != "zone" && !(p.Data is ChainNet.Holder)) return null;
            CameraPose pose = n != null || p.Kind == "zone" ? ChainView.Lit() : ChainRoot.Opening();
            return (pose.Target, pose.Distance);
        }

        /// <summary>The map's straits, by the names they have here.</summary>
        static readonly Dictionary<string, string> Straits = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            ["hormuz"] = "strait-of-hormuz", ["malacca"] = "strait-of-malacca", ["taiwanStrait"] = "taiwan-strait", ["suezBab"] = "suez-canal"
        };

        /// <summary>The node a pick means, whichever way of seeing it was picked in, or null.</summary>
        ChainNet.Node NodeOf(Pick p)
        {
            if (p == null) return null;
            if (p.Data is ChainNet.Node n) return n;
            if (p.Data is PowerFacts.Strait s) return Straits.TryGetValue(s.id, out string id) ? net.Of(id) : null;
            return p.Kind != "company" ? net.Of(p.Id) : net.Of(p.Id) ?? (p.Name != null && byName.TryGetValue(p.Name, out n) ? n : null);
        }

        /// <summary>The pick of a node, as a click on it would make it; null for none.</summary>
        /// <summary>The thing in the chain that a pick on the map means, or null.</summary>
        internal static ChainNet.Node NodeOfPick(Pick p) => p != null && now != null ? now.NodeOf(p) : null;

        internal static Pick PickOf(ChainNet.Node n) => n != null && now != null ? now.picks[n.Index] : null;

        Pick Of(ChainNet.Node n, string name)
        {
            int i = n.Index;
            return new Pick { Kind = n.kind, Id = n.id, Name = name, Zone = n.Zone, Data = n, Stand = () => ChainRoot.ToWorld(gpu.At[i]), Reach = () => gpu.Reach[i] };
        }

        /// <summary>Its name stands beside it: at the first glance the few that matter most, with a pick all that is lit.</summary>
        bool Named(int i) => ChainState.Main == null && ChainState.Land < 0 ? first[i] && ChainState.Glow[i] > 0.05f : Mathf.Max(ChainState.Cause[i], ChainState.Effect[i]) > 0 && ChainState.Glow[i] > 0.3f;

        void Rank(ChainForm form)
        {
            ranked = ChainRoot.Version;
            Array.Clear(first, 0, first.Length);
            for (int k = 0; k < NamedTall; k++)
            {
                int best = -1;
                float most = 0;
                foreach (ChainNet.Node n in net.Nodes)
                {
                    if (!n.Here || first[n.Index] || form.Weight(n) <= most) continue;
                    most = form.Weight(n);
                    best = n.Index;
                }

                if (best >= 0) first[best] = true;
            }
        }

        /// <summary>
        /// All that stands on the Tree in the year shown can be looked up, on the map too: what the map does not know by itself
        /// (trades, raw materials, people's work, some firms and passages) and who steers.
        /// </summary>
        void Searchable()
        {
            foreach (ChainNet.Moment m in net.Moments)
            {
                foreach (ChainNet.Node n in m.Facts)
                {
                    if (n != null && n.kind == "company") byName[n.name] = byName[n.Said] = net.Of(n.id);
                }
            }

            FrontierSearchables.Register("raw material", () => All(n => n.kind == "good" && n.level < 1.5f));
            FrontierSearchables.Register("goods", () => All(n => n.kind == "good" && n.level >= 1.5f));
            FrontierSearchables.Register("trade", () => All(n => n.kind == "industry"));
            FrontierSearchables.Register("people", () => All(n => n.kind == "class" || n.kind == "person"));
            FrontierSearchables.Register("firm", () => All(n => n.kind == "company" && !OnMap("company", p => NodeOf(p)?.id == n.id)));
            FrontierSearchables.Register("passage", () => All(n => n.kind == "place" && !OnMap("strait", p => NodeOf(p)?.id == n.id)));
            FrontierSearchables.Register("steers", () => Leaders());
        }

        static bool OnMap(string list, Func<Pick, bool> same)
        {
            if (!FrontierSearchables.Lists.TryGetValue(list, out Func<IEnumerable<Pick>> all)) return false;
            foreach (Pick p in all())
            {
                if (same(p)) return true;
            }

            return false;
        }

        /// <summary>What stands there in the year asked for, the largest first.</summary>
        IEnumerable<Pick> All(Func<ChainNet.Node, bool> of)
        {
            int moment = net.Nearest(FrontierState.Year);
            List<ChainNet.Node> there = new List<ChainNet.Node>();
            foreach (ChainNet.Node n in net.Moments[moment].Facts)
            {
                if (n != null && of(n)) there.Add(n);
            }

            there.Sort((a, b) => b.Size.CompareTo(a.Size));
            foreach (ChainNet.Node n in there) yield return moment == net.Now ? PickOf(net.Of(n.id)) : Of(net.Of(n.id), n.name);
        }

        /// <summary>Those who hold or decide something on the Tree: they stand in the ring over it.</summary>
        IEnumerable<Pick> Leaders()
        {
            foreach (ChainNet.Holder h in net.Holders)
            {
                if (h.Here && (h.steers?.Length > 0 || h.holds?.Length > 0) && net.Of(h.id) == null)
                    yield return new Pick { Kind = "holder", Id = h.id, Name = h.name, Data = h, Stand = () => ChainRoot.ToWorld(ChainForm.Now.Crown), Reach = () => 0 };
            }
        }

        /// <summary>Someone who steers, in a few rows, for as long as the ring writes no card of its own.</summary>
        Card Steers(Pick p)
        {
            if (!(p.Data is ChainNet.Holder h)) return null;
            Card c = new Card { Title = h.name, Subtitle = h.role, Accent = FrontierLaw.Capital, Source = h.source };
            if (h.steers?.Length > 0) c.Text = h.steers[0].decides;
            List<ChainNet.Held> holds = new List<ChainNet.Held>(h.holds ?? Array.Empty<ChainNet.Held>());
            holds.Sort((a, b) => b.usd != a.usd ? b.usd.CompareTo(a.usd) : b.votes.CompareTo(a.votes));
            for (int i = 0; i < holds.Count && i < 4; i++) c.Row(ChainWords.Title(net.Nodes[holds[i].node]), $"{100 * holds[i].votes:0}% of the votes", holds[i].votes, FrontierLaw.Capital);
            return c;
        }

        /// <summary>
        /// The year asked for. The streams dry up, every node glides from where it stood to where it stands in that year (what is
        /// gone sinks, what is new rises), and the streams run again. Out of sight it is done at once.
        /// </summary>
        void Turn(bool seen)
        {
            int want = net.Nearest(FrontierState.Year);
            float dt = GraphTime.Delta;
            // from one land to the world, and back, the new name is said before anything moves
            if (!seen) ChainCrossing.Forget();
            bool waits = seen && ChainCrossing.Waits(net, want, dt);
            if (want != net.Now && !waits)
            {
                if (seen && ChainShift.Holds(want)) return;
                dried = seen ? Mathf.MoveTowards(dried, 1, dt / Dry) : 1;
                if (dried < 1)
                {
                    ChainState.Running01 = 1 - dried;
                    return;
                }

                ChainState.Turn(want);
                // nothing of the new year stands yet, also for those who look in this same frame: the cups and clamps wait for the wood
                ChainState.Settled01 = glided = 0;
                foreach (ChainNet.Node n in net.Nodes)
                {
                    picks[n.Index].Name = n.name;
                    picks[n.Index].Kind = n.kind;
                    picks[n.Index].Zone = n.Zone;
                }

                // what was asked for in a year in which it was not there
                if (ChainState.Picked == null && ChainState.Land < 0 && FrontierState.Picked != null) Took(FrontierState.Picked);
                lasts = Glide;
                return;
            }

            glided = Mathf.MoveTowards(glided, 1, dt / lasts);
            if (glided >= 1) dried = seen ? Mathf.MoveTowards(dried, 0, dt / Flow) : 0;
            ChainState.Running01 = 1 - dried;
            ChainState.Settled01 = glided;
        }

        /// <summary>Seconds after one comes from the map until the chain of what was picked there lights up: the Tree must stand first.</summary>
        const float LightsWait = 1.6f;

        /// <summary>
        /// The form has laid itself out anew, for another year or round what was picked: everything glides there from where it is this
        /// moment. What is new grows out of the place where its wood begins, and what is gone draws back into it.
        /// </summary>
        void Lay(ChainForm form)
        {
            bool first = laid < 0;
            laid = ChainRoot.Version;
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (n.Here && form.Of(n).Broad >= 0) break; // asked for a place the form lays itself out: the ways are those of the year shown
            }

            // where everything is now; what of it is seen this moment, and what has leaves or a limb in the year that comes
            for (int i = 0; i < stand.Length; i++)
            {
                was[i] = ChainForm.Body.Mix(was[i], stand[i], gpu.Glided[i]);
                (stood[i], stands[i]) = (ChainSap.Now?.There(i) ?? stands[i], net.Nodes[i].Here && form.Leaves(net.Nodes[i]).x > 0.5f);
            }

            foreach (ChainNet.Link l in net.Links)
            {
                if (l.Moment == net.Now && form.Thick(l) > 0) stands[l.from] = stands[l.to] = true;
            }

            gpu.LayWays(form, stood, stands);
            for (int i = 0; i < stand.Length; i++)
            {
                ChainForm.Body at = was[i], to = net.Nodes[i].Here ? form.Of(net.Nodes[i]) : default;
                rises[i] = !first && to.Broad > 0 && (at.Broad <= 0 || stands[i] && !stood[i]);
                if (to.Broad <= 0) to = new ChainForm.Body { At = at.Foot, Foot = at.Foot, Leaf = at.Leaf, Fibre = at.Fibre };
                if (at.Broad <= 0 || rises[i]) at = new ChainForm.Body { At = to.Foot, Foot = to.Foot, Leaf = to.Leaf, Fibre = to.Fibre };
                stand[i] = to;
                was[i] = first ? to : at;
            }

            glided = first || !came || ChainRoot.Aside || ChainRoot.Shown <= 0.002f ? 1 : 0;
        }

        /// <summary>
        /// How far a node is on its way to the year shown: what stands lowest goes first; what is new opens where it stands when the wood has
        /// grown up to it, and what hangs on nothing any more stays until its wood has gone.
        /// </summary>
        float Glided(int i)
        {
            if (glided >= 1) return 1;
            if (stood[i] && !stands[i] && net.Nodes[i].Here) return 0;
            if (rises[i]) return Mathf.SmoothStep(0, 1, Mathf.Clamp01((glided - (ChainSap.Now?.Comes(i) ?? 0.5f)) / 0.18f));
            float wait = 0.35f * Mathf.Clamp01(net.Nodes[i].level / Mathf.Max(1, net.Top));
            return Mathf.SmoothStep(0, 1, Mathf.Clamp01((glided - wait) / 0.65f));
        }

        /// <summary>Where a node is on the map: its company's place there, else somewhere in its land, else under the middle of all.</summary>
        void Leave()
        {
            Dictionary<string, Pick> there = new Dictionary<string, Pick>(StringComparer.Ordinal);
            if (FrontierSearchables.Lists.TryGetValue("company", out Func<IEnumerable<Pick>> all))
            {
                foreach (Pick p in all())
                {
                    if (p.Id != null) there[p.Id] = p;
                    there[p.Name] = p;
                }
            }

            FrontierLand land = FrontierRoot.Land;
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (there.TryGetValue(n.id, out Pick p) || n.name != null && there.TryGetValue(n.name, out p)) from[n.Index] = ChainRoot.ToChain(p.World);
                else if (n.Zone >= 0 && land.Zones[n.Zone].Tiles.Count > 0)
                {
                    int tile = land.Zones[n.Zone].Tiles[0];
                    float a = 2.4f * n.Index, r = 0.45f * land.Tiles[tile].half * Mathf.Sqrt((0.5f + n.Index * 7 % 16) / 16f);
                    from[n.Index] = ChainRoot.ToChain(FrontierRoot.WorldGround(tile, r * Mathf.Cos(a), r * Mathf.Sin(a)));
                }
                else
                {
                    float a = 2.4f * n.Index;
                    from[n.Index] = new Vector3(4.5f * Mathf.Cos(a), -0.2f, 1.8f * Mathf.Sin(a));
                }
            }
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (net == null || !ChainRoot.Ready) return;
            ChainRoot.Tick(rig);
            ChainForm form = ChainForm.Now;
            bool on = ChainRoot.Shown > 0.002f && form != null;
            if (form != null && FrontierMode.Now == Mode.Why) Turn(on && came && !ChainRoot.Aside); // out of sight it is done at once
            else ChainCrossing.Forget();
            if (!on)
            {
                came = false;
                return;
            }

            if (!came)
            {
                came = true;
                Leave();
                ChainState.Again(LightsWait);
            }

            ChainState.Tick();
            if (laid != ChainRoot.Version)
            {
                Lay(form);
                if (net.Nearest(FrontierState.Year) == net.Now && dried <= 0) lasts = Gather;
            }

            if (ranked != ChainRoot.Version) Rank(form);
            ChainView.Tick(rig);

            // from the map to the chain: the wood grows up from the ground, and everyone comes to it, those who stand lowest first
            bool assembling = ChainRoot.Assembling;
            float way = assembling ? ChainRoot.Assemble : ChainRoot.Shown, top = Mathf.Max(1, net.Top);
            for (int i = 0; i < stand.Length; i++)
            {
                float wait = (assembling ? 0.24f : 0.45f) * Mathf.Clamp01(net.Nodes[i].level / top);
                float span = assembling ? 0.76f : 0.55f;
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01((way - wait) / span));
                ChainForm.Body b = ChainForm.Body.Mix(was[i], stand[i], gpu.Glided[i] = Glided(i));
                Vector3 arch = Vector3.up * ((assembling ? 0.85f : 0.6f) * t * (1 - t));
                b.At = Vector3.Lerp(from[i], b.At, t) + arch;
                if (assembling)
                {
                    b.Foot = Vector3.Lerp(from[i], b.Foot, t) + arch;
                    // On the map (t = 0) keep crowns sleek and crisp so geographic HQs don't swallow the continents
                    float s = Mathf.Lerp(0.55f, 1.0f, t);
                    b.Broad *= s;
                    b.Tall *= s;
                }
                gpu.Put(i, b);
                if (Passage.Took(i)) gpu.Reach[i] = gpu.Tall[i] = 0; // its crown has come loose (Passage)
            }

            foreach (ChainNet.Link l in net.Links)
            {
                gpu.Grown[l.Index] = assembling || way >= 1 ? 1 : Mathf.SmoothStep(0, 1, Mathf.Clamp01((way - 0.55f * Mathf.Clamp01(l.From.level / top)) / 0.4f));
            }

            if (assembling) gpu.WriteAssembleWays(gpu.At, ChainRoot.Assemble);
            else gpu.RestoreTreeWays();

            gpu.Write(form);
        }

        /// <summary>Writes down what is said of everything there is, in every year, and what lights up with it: to be read aloud.</summary>
        void Recite(string file)
        {
            int year = net.Now;
            StringBuilder t = new StringBuilder();
            List<ChainNet.Link> why = new List<ChainNet.Link>();
            List<(string head, string text)> more = new List<(string, string)>();
            for (int m = net.Moments.Count - 1; m >= 0; m--)
            {
                ChainState.Pick(null);
                ChainState.Turn(m);
                t.Append("==== ").Append(net.Moments[m].year).Append(" | ").AppendLine(ChainWords.Sentence().Replace("\n", " / "));
                foreach (ChainNet.Node n in net.Nodes)
                {
                    if (!n.Here) continue;
                    ChainState.Pick(n);
                    int bodies = 0;
                    for (int i = 0; i < net.Nodes.Count; i++) bodies += Mathf.Max(ChainState.Cause[i], ChainState.Effect[i]) > 0 ? 1 : 0;
                    t.Append("## ").Append(n.id).Append(" | ").Append(ChainWords.Title(n)).Append(" | ").Append(ChainWords.WhatItDoes(n)).Append(" | ").Append(ChainWords.People(n)).Append(" | ").Append(ChainWords.Income(n)).Append(" | ")
                        .Append(ChainWords.Kept(n, out _)).Append(" | ").Append(ChainWords.Over(n)).Append(" | ").AppendLine(ChainWords.Under(n));
                    t.Append("   ").Append(bodies).Append('/').Append(ChainState.Chain.Count).Append(':');
                    foreach (ChainNet.Link l in ChainState.Chain) t.Append(' ').Append(l.To.id).Append('<').Append(l.From.id);
                    t.AppendLine();
                    ChainWords.Reasons(why);
                    foreach (ChainNet.Link l in why) t.Append("   - ").Append(ChainWords.Head(l)).Append(". ").Append(ChainWords.Because(l)).Append(" [").Append(ChainWords.Wait(l.months)).AppendLine("]");
                    ChainWords.More(n, more);
                    foreach ((string head, string text) in more) t.Append("   + ").Append(head).Append(": ").AppendLine(text);
                }

                for (int z = 0; z < FrontierRoot.Land.Zones.Count; z++)
                {
                    ChainState.PickLand(z);
                    t.Append("## land ").Append(FrontierRoot.Land.Zones[z].name).Append(" | ").Append(ChainWords.Here(z)).Append(" | ").Append(ChainWords.Kept(z, out string income, out _, out bool gold)).Append(" | ").Append(income).AppendLine(gold ? " | gold" : "");
                    ChainWords.Reasons(why);
                    foreach (ChainNet.Link l in why) t.Append("   - ").Append(ChainWords.Head(l, z)).Append(". ").Append(ChainWords.Because(l)).Append(" [").Append(ChainWords.Wait(l.months)).AppendLine("]");
                }
            }

            ChainState.Pick(null);
            ChainState.Turn(year);
            System.IO.File.WriteAllText(file, t.ToString());
        }
    }

    /// <summary>
    /// Where one looks from while something is picked: a quarter nearer than the first view, from the front, and so that all that
    /// lights up lies between the words at the left and the reasons at the right, on a screen held upright over them; low in that
    /// place where it does not fill it, for a tree stands on something. A second click goes to the crown itself. Whoever
    /// lets go without having moved the camera is back at the first view.
    /// </summary>
    internal static class ChainView
    {
        /// <summary>Degrees it looks down, and how near and how far it may stand, of the first view's distance.</summary>
        const float Pitch = ChainRoot.Pitch, Nearest = 0.66f, Farthest = 1.05f;

        /// <summary>How much of the height it does not fill lies under it; how broad it wants to be, px of a screen 1080 high.</summary>
        const float Under = 0.22f, Room = 640f;

        /// <summary>The part of the screen the lit chain fills, from the lower left corner: what the words at the left and the reasons at the right leave free.</summary>
        static Rect Part
        {
            get
            {
                // under the words at the top and all rows below them
                if (ChainRoot.Upright) return new Rect(0.07f, 0.425f, 0.86f, Mathf.Min(0.335f, Top - 0.425f));
                float wide = 1080 * ScreenLayout.Aspect, words = (UI.ChainReasons.Words + 16) / wide, to = 1 - (UI.ChainReasons.Column + 96) / wide;
                // where the screen is not much broader than high there is no room between them: it stands under the words at the left
                float from = Mathf.Clamp(to - Room / wide, 0.03f, words), under = 6 * (words - from), low = Mathf.Lerp(0.125f, 0.185f, under);
                return new Rect(from, low, to - from, Mathf.Lerp(0.90f, 0.74f, under) - low);
            }
        }

        /// <summary>On a screen held upright: as high as the names of the picture may come under the card's words, from the foot of the screen.</summary>
        static float Top => ChainState.Picked == null ? 0.76f : 1 - UI.ChainReasons.HeadOf(ChainState.Picked) - 0.012f;

        /// <summary>Turned so far to the side when the picked crown lies behind something higher.</summary>
        static readonly float[] Sides = { 0, 14, -14, 28, -28, 42, -42 };

        static readonly List<Vector3> places = new List<Vector3>();
        static CameraPose? sent;
        static int wait = -1;
        static bool near, upright, turned;

        internal static void Reset()
        {
            sent = null;
            wait = -1;
            near = turned = false;
            upright = ChainRoot.Upright;
            ChainState.Turned += () => turned = true;
            ChainState.PickedChanged += () => Ask(0);
            ChainState.ShockChanged += () => Ask(ChainState.Shock == null && (ChainState.Main != null || ChainState.Land >= 0) ? 0 : -1);
            FrontierMode.Changed += mode =>
            {
                if (mode == Mode.Why && (ChainState.Main != null || ChainState.Land >= 0)) Ask(1);
            };
        }

        /// <summary>Looks anew, so many frames from now.</summary>
        static void Ask(int frames)
        {
            wait = frames;
            near = false;
        }

        /// <summary>The camera went to the picked crown itself.</summary>
        internal static bool Near => near;

        /// <summary>It is about to fly to what was picked last.</summary>
        internal static bool Due => wait >= 0;

        /// <summary>To the picked crown itself, or back from it to its chain.</summary>
        internal static void Closer(bool crown)
        {
            if (ChainState.Picked == null || ChainState.Shock != null) return;
            near = crown;
            Fly(near ? Crown(ChainState.Picked) : Lit(), 1.3f);
        }

        internal static void Tick(CameraRig rig)
        {
            if (upright != ChainRoot.Upright)
            {
                // the screen was turned: first everyone else puts the camera where they want it
                upright = ChainRoot.Upright;
                if (ChainState.Main != null || ChainState.Land >= 0) Ask(3);
            }

            // a year whose tree stands outside the view: back to where all of it is seen
            if (turned && !rig.Flying && !ChainForm.Now.Busy)
            {
                turned = false;
                if (ChainState.Main == null && ChainState.Land < 0 && FrontierRoot.Here && !FrontierWalk.Running && !Sees(rig.Pose)) Fly(ChainRoot.Opening(), 1.5f);
            }

            // it flies there once everything has its place
            if (wait < 0 || ChainForm.Now.Busy || --wait >= 0 || FrontierMode.Now != Mode.Why || !FrontierRoot.Here || ChainState.Shock != null) return;
            if (ChainState.Main != null || ChainState.Land >= 0)
            {
                Fly(Lit(), Mathf.Lerp(2.6f, 1.5f, ChainRoot.Shown));
            }
            else if (sent is CameraPose was && FrontierState.Picked == null)
            {
                CameraPose at = rig.Pose;
                if (rig.Flying || (at.Target - was.Target).magnitude < 0.05f && Mathf.Abs(at.Distance / was.Distance - 1) < 0.03f && Mathf.Abs(Mathf.DeltaAngle(at.Yaw, was.Yaw)) < 2) Fly(ChainRoot.Opening(), 1.5f);
                sent = null;
            }
        }

        /// <summary>A third of the leaves of this year are on the screen at least.</summary>
        static bool Sees(CameraPose pose)
        {
            float all = 0, seen = 0;
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (!n.Here) continue;
                ChainForm.Body b = ChainForm.Now.Of(n);
                Vector2 on = ChainRoot.OnScreen(b.At, pose);
                float leaves = b.Broad * b.Broad;
                all += leaves;
                if (Mathf.Abs(on.x) < 0.5f * ScreenLayout.Aspect && Mathf.Abs(on.y) < 0.5f) seen += leaves;
            }

            return 3 * seen >= all;
        }

        static void Fly(CameraPose pose, float seconds)
        {
            GraphRoot.Instance.Rig.FlyTo(pose, seconds);
            sent = pose;
        }

        /// <summary>From where all that is lit can be seen.</summary>
        internal static CameraPose Lit()
        {
            ChainForm form = ChainForm.Now;
            places.Clear();
            foreach (ChainNet.Node n in ChainState.Net.Nodes)
            {
                if (!n.Here || Mathf.Max(ChainState.Cause[n.Index], ChainState.Effect[n.Index]) <= 0) continue;
                Around(form.Of(n));
            }

            if (places.Count == 0) return ChainRoot.Opening();
            foreach (ChainNet.Link l in ChainState.Chain)
            {
                if (form.WayOf(l) is Vector3[] way) places.Add(way[way.Length / 3]);
            }

            // of one that stands alone the rest of the Tree tells where it is
            float least = ChainState.Chain.Count == 0 ? 0.8f : Nearest;
            CameraPose pose = Fit(Part, Side(), least * ChainRoot.Far, Farthest * ChainRoot.Far);
            // under a firm lies its land (ChainLandLayer)
            return ChainLandLayer.Takes(ChainState.Picked) ? ChainLandLayer.Room(pose, places, ChainRoot.Upright ? Top - 0.5f : 0.425f) : pose;
        }

        /// <summary>One crown, as large as it can be without filling the screen.</summary>
        static CameraPose Crown(ChainNet.Node n)
        {
            places.Clear();
            Around(ChainForm.Now.Of(n));
            Rect part = Part, middle = new Rect(part.center.x - 0.15f, part.center.y - 0.15f, 0.30f, 0.30f);
            return Fit(middle, Side(), 0.10f * ChainRoot.Far, 0.5f * ChainRoot.Far, 0.5f);
        }

        /// <summary>Its crown with the name over it, and its foot.</summary>
        static void Around(in ChainForm.Body b)
        {
            places.Add(b.At + new Vector3(-b.Broad, 0, 0));
            places.Add(b.At + new Vector3(b.Broad, 0, 0));
            places.Add(new Vector3(b.At.x, Mathf.Max(b.At.y + b.Tall, b.Foot.y) + 0.26f, b.At.z));
            places.Add(new Vector3(b.Foot.x, Mathf.Min(b.At.y - b.Tall, b.Foot.y) - 0.10f, b.Foot.z));
        }

        /// <summary>From the front, or as little to the side as shows the picked thing.</summary>
        static float Side()
        {
            ChainNet.Node of = ChainState.Main;
            if (of == null || ChainForm.Now.Regrows) return 0;
            CameraPose pose = ChainRoot.Opening();
            foreach (float yaw in Sides)
            {
                pose.Yaw = yaw;
                if (ChainForm.Now.Seen(of, ChainRoot.EyeOf(pose))) return yaw;
            }

            return 0;
        }

        /// <summary>
        /// The pose from which the places fill a part of the screen, no nearer and no further than asked; then their middle still lies
        /// in the middle of it, and so much of the height that is left lies under them.
        /// </summary>
        static CameraPose Fit(Rect part, float yaw, float least, float most, float below = Under)
        {
            CameraPose pose = ChainRoot.Frame(places, part, Pitch, yaw);
            float distance = pose.Distance = Mathf.Clamp(pose.Distance, least, most);
            Vector2 middle = new Vector2((part.center.x - 0.5f) * ScreenLayout.Aspect, part.center.y - 0.5f);
            Quaternion look = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            for (int round = 0; round < 5; round++)
            {
                Vector2 low = new Vector2(float.PositiveInfinity, float.PositiveInfinity), high = -low;
                foreach (Vector3 p in places)
                {
                    Vector2 on = ChainRoot.OnScreen(p, pose);
                    low = Vector2.Min(low, on);
                    high = Vector2.Max(high, on);
                }

                float left = Mathf.Max(0, part.height - (high.y - low.y));
                Vector2 off = (0.5f * (low + high) - middle + new Vector2(0, (0.5f - below) * left)) * (2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f) * distance);
                pose.Target += look * new Vector3(off.x, off.y, 0);
            }

            return pose;
        }
    }
}
