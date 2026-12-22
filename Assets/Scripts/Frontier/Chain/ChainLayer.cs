using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The chain of causes, all that no form has to care about: it reads the network, holds the stage, carries every actor from
    /// its place on the map to its place in the chain, and from there to where it stood in another year, and gives picks, cards,
    /// the shock and the shaders' tables. The form (<see cref="ChainForm"/>) says where things stand and draws them.
    /// </summary>
    public sealed class ChainLayer : GraphLayer
    {
        public override int Order => 50;

        public override IEnumerable<string> RequiredTexts => new[] { ChainNet.Path, ChainNet.PastPath };

        /// <summary>Seconds in which the streams dry up, everything glides to its place in another year, and the streams run again.</summary>
        const float Dry = 0.4f, Glide = 2.0f, Flow = 0.6f;

        /// <summary>Where a trade comes from that was not there in the year before, and where one goes that is no more: under the floor.</summary>
        const float Under = -0.45f;

        ChainNet net;
        ChainGpu gpu;
        Vector3[] stand, from, was;
        float[] reach, wasReach;
        Pick[] picks;
        int laid = -1;
        float dried, glided = 1;
        bool came;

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
            ChainGpu.Now = null;
            if (net == null) return;
            ChainRoot.Create(ctx.Root);
            gpu = ChainGpu.Now = new ChainGpu(net);
            stand = new Vector3[net.Nodes.Count];
            from = new Vector3[net.Nodes.Count];
            was = new Vector3[net.Nodes.Count];
            reach = new float[net.Nodes.Count];
            wasReach = new float[net.Nodes.Count];
            picks = new Pick[net.Nodes.Count];
            foreach (ChainNet.Node n in net.Nodes)
            {
                int i = n.Index;
                picks[i] = PickOf(n);
                FrontierPicks.Add(this, picks[i], 12, 0, float.PositiveInfinity, () => ChainState.Glow[i] > 0.05f, Mode.Why);
            }

            FrontierCards.RegisterWhy(p => NodeOf(p) is ChainNet.Node n ? ChainWords.Card(n) : p.Kind == "zone" && p.Zone >= 0 ? ChainWords.Land(p.Zone) : null);
            FrontierState.PickedChanged += p =>
            {
                ChainNet.Node n = NodeOf(p);
                if (n == null && p != null && p.Kind == "zone") ChainState.PickLand(p.Zone);
                else ChainState.Pick(n);
            };
            ChainWords.Forget();
            int[] stops = new int[net.Moments.Count];
            for (int m = 0; m < stops.Length; m++) stops[m] = net.Moments[m].year;
            FrontierMode.Words[(int)Mode.Why] = new ModeWords
            {
                Sentence = ChainWords.Sentence, Questions = ChainWords.Questions, Key = ChainWords.Key, Light = () => ChainForm.Now?.Light, Find = Find,
                Years = () => (1, 0), Stops = stops.Length > 1 ? stops : null, YearNote = () => net.Today ? "" : ChainWords.Place(net)
            };
            FrontierShots.Setting("mode", v => FrontierMode.Set((Mode)Enum.Parse(typeof(Mode), v, true), 0));
            FrontierShots.Setting("node", v => FrontierState.Picked = v == "none" ? null : PickOf(net.Of(v)));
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
                ChainState.Month = float.Parse(v, NumberStyles.Float, CultureInfo.InvariantCulture);
                ChainState.Running = false;
            });
        }

        /// <summary>Where a pick stands in the chain, and how near to come: a land is all over it.</summary>
        (Vector3 at, float distance)? Find(Pick p)
        {
            ChainNet.Node n = NodeOf(p);
            if (n != null && !n.Here) return null;
            if (n != null) return (ChainRoot.ToWorld(stand[n.Index]), Mathf.Clamp(9 * ChainForm.Now.Reach(n), 1.2f, 0.7f * ChainRoot.Far));
            if (p.Kind != "zone") return null;
            CameraPose all = ChainRoot.Opening();
            return (all.Target, all.Distance);
        }

        ChainNet.Node NodeOf(Pick p) => p == null ? null : p.Data as ChainNet.Node ?? net.Of(p.Id);

        /// <summary>
        /// The year asked for. The streams dry up, every node glides from where it stood to where it stands in that year (what is
        /// gone sinks, what is new rises), and the streams run again. Out of sight it is done at once.
        /// </summary>
        void Turn(bool seen)
        {
            int want = net.Nearest(FrontierState.Year);
            float dt = GraphTime.Delta;
            if (want != net.Now)
            {
                dried = seen ? Mathf.MoveTowards(dried, 1, dt / Dry) : 1;
                if (dried < 1)
                {
                    ChainState.Running01 = 1 - dried;
                    return;
                }

                for (int i = 0; i < was.Length; i++)
                {
                    was[i] = Vector3.Lerp(was[i], stand[i], Glided(i));
                    wasReach[i] = gpu.Reach[i];
                }

                ChainState.Turn(want);
                foreach (ChainNet.Node n in net.Nodes)
                {
                    picks[n.Index].Name = n.name;
                    picks[n.Index].Kind = n.kind;
                    picks[n.Index].Zone = n.Zone;
                }

                glided = seen ? 0 : 1;
                ChainRoot.LayAgain();
                return;
            }

            glided = Mathf.MoveTowards(glided, 1, dt / Glide);
            if (glided >= 1) dried = seen ? Mathf.MoveTowards(dried, 0, dt / Flow) : 0;
            ChainState.Running01 = 1 - dried;
            ChainState.Settled01 = glided;
        }

        /// <summary>How far a node is on its way to the year shown: what stands lowest goes first.</summary>
        float Glided(int i)
        {
            float wait = 0.35f * Mathf.Clamp01(net.Nodes[i].level / Mathf.Max(1, net.Top));
            return Mathf.SmoothStep(0, 1, Mathf.Clamp01((glided - wait) / 0.65f));
        }

        /// <summary>The pick of a node, as a click on it would make it.</summary>
        Pick PickOf(ChainNet.Node n)
        {
            if (n == null) return null;
            int i = n.Index;
            return new Pick { Kind = n.kind, Id = n.id, Name = n.name, Zone = n.Zone, Data = n, Stand = () => ChainRoot.ToWorld(gpu.At[i]), Reach = () => gpu.Reach[i] };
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
            if (form != null && FrontierMode.Now == Mode.Why) Turn(on && came);
            if (!on)
            {
                came = false;
                return;
            }

            if (!came)
            {
                came = true;
                Leave();
            }

            ChainState.Tick();
            if (laid != ChainRoot.Version)
            {
                bool first = laid < 0;
                laid = ChainRoot.Version;
                foreach (ChainNet.Node n in net.Nodes)
                {
                    int i = n.Index;
                    if (n.Here)
                    {
                        stand[i] = form.Stand(n);
                        reach[i] = form.Reach(n);
                        if (first || wasReach[i] <= 0) was[i] = first ? stand[i] : new Vector3(stand[i].x, Under, stand[i].z);
                    }
                    else
                    {
                        stand[i] = new Vector3(was[i].x, Under, was[i].z);
                        reach[i] = 0;
                    }

                    if (first) wasReach[i] = reach[i];
                }

                gpu.LayWays(form);
            }

            // from the map to the chain: what stands lowest goes first, so that everything has something to stand on
            float way = ChainRoot.Shown;
            for (int i = 0; i < stand.Length; i++)
            {
                float wait = 0.45f * Mathf.Clamp01(net.Nodes[i].level / Mathf.Max(1, net.Top));
                float t = Mathf.SmoothStep(0, 1, Mathf.Clamp01((way - wait) / 0.55f)), g = Glided(i);
                gpu.Reach[i] = Mathf.Lerp(wasReach[i], reach[i], g);
                Vector3 p = Vector3.Lerp(from[i], Vector3.Lerp(was[i], stand[i], g), t);
                p.y += 0.6f * t * (1 - t);
                gpu.At[i] = p;
            }

            gpu.Write(form);
        }
    }
}
