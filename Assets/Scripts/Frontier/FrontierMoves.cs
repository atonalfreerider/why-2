using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Tit for tat: between two states a path of stepping stones over the water, one round after the other, each side's stones on its
    /// own side of the path. A favour lays a stone, one withheld leaves a gap, and an answer in kind follows at once. A light walks
    /// the path through its years and begins again, with the year beside it and, at the ends, each side's average tariff.
    /// </summary>
    public sealed class FrontierMoves : GraphLayer
    {
        public override int Order => 64;

        public override IEnumerable<string> RequiredTexts => new[] { PowerFacts.Path };

        /// <summary>Seconds the years take, the path then lies there, and it goes out before it begins again.</summary>
        const float PlaySeconds = 20f, HoldSeconds = 5f, FadeSeconds = 1.2f;

        /// <summary>World units: half a stone, how high the light hops from round to round.</summary>
        const float Stone = 0.082f, Hop = 0.09f;

        /// <summary>Seconds after which the other side's answer lies there.</summary>
        const float AnswerAfter = 0.4f;

        /// <summary>The paths beside the first: how bright they are from afar.</summary>
        const float Quiet = 0.34f;

        const int Paths = 8;

        /// <summary>The pieces of a stone as FrWall.shader counts them: its side, its top, the ripple, the light that walks.</summary>
        const int Side = 0, Top = 1, Ripple = 2, Walker = 3;

        /// <summary>Corners of a stone's side.</summary>
        const int Corners = 28;

        /// <summary>How near a move the pointer must be, pixels, by the camera's distance.</summary>
        static readonly (float From, float To, float Px)[] reach = { (0.4f, 1.4f, 110), (1.4f, 3, 56), (3, 6, 28), (6, 16, 17) };

        static readonly int ShowId = Shader.PropertyToID("_Show"), RoadId = Shader.PropertyToID("_Road"), WayId = Shader.PropertyToID("_Way"), HeadId = Shader.PropertyToID("_Head"),
            PickedId = Shader.PropertyToID("_Picked");

        /// <summary>One move on a path, to point at; or the path as a whole, without a round.</summary>
        sealed class Step
        {
            public int Path, Round;
        }

        FrontierLand land;
        PowerFacts facts;
        SeaRoads roads;
        readonly PowerMesh stones = new PowerMesh();
        Material material;
        MeshRenderer stoneRenderer;
        readonly Vector4[] ways = new Vector4[96], heads = new Vector4[Paths];
        int[] from, to;
        float[][] laid;                                       // each path's rounds: when they are laid, 0..1 of the play
        float[] years, plays;                                 // the first path's years, and when in the play they come
        readonly List<Pick> moves = new List<Pick>();
        float own, clock, play, walk;                         // how far the play has come, 0..1 (-1: no path yet), and where in it the light is
        LabelSpec year, first, second, title;
        int yearSaid, firstSaid = -1, secondSaid = -1, version = -1;
        float seaShown, stoneShown;

        public override void Prepare(GraphContext ctx)
        {
            land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);
            facts = PowerFacts.Of(ctx);
            if (land == null || facts == null) return;
            Clock(facts.paths[0].rounds);
            roads = new SeaRoads(land);
            foreach (PowerFacts.Trail p in facts.paths) roads.Stretch(p.line);
            int count = Mathf.Min(facts.paths.Count, Paths);
            from = new int[count];
            to = new int[count];
            laid = new float[count][];
            System.Random chance = new System.Random(64);
            for (int i = 0; i < count; i++)
            {
                PowerFacts.Trail p = facts.paths[i];
                int row = roads.Row(new[] { i + 1 }, 0.001f), n = p.rounds.Count;
                from[i] = land.ZoneOf(p.from);
                to[i] = land.ZoneOf(p.to);
                laid[i] = new float[n];
                float size = Mathf.Min(Stone, 0.36f * roads.Length(row) / n);
                for (int k = 0; k < n; k++)
                {
                    PowerFacts.Round r = p.rounds[k];
                    laid[i][k] = PlayAt(r.t);
                    Lay(row, Along(k, n), r.by == 0 ? 1 : -1, laid[i][k], r.given, (float)chance.NextDouble(), size);
                    if (r.answer.HasValue) Lay(row, Along(k, n), r.by == 0 ? -1 : 1, laid[i][k] + AnswerAfter / PlaySeconds, r.given, (float)chance.NextDouble(), size);
                }

                stones.Light(new Vector4(row, 0, 0, Walker), Vector4.zero, Vector4.zero);
            }

            roads.Anchor();
        }

        /// <summary>Half the play follows the calendar, half the rounds: long silences stay long, and 2025 can still be followed.</summary>
        void Clock(List<PowerFacts.Round> rounds)
        {
            int n = rounds.Count;
            years = new float[n + 1];
            plays = new float[n + 1];
            float start = rounds[0].t, now = Mathf.Max(FrontierState.Today + 0.97f, rounds[n - 1].t);
            for (int i = 0; i <= n; i++)
            {
                years[i] = i < n ? rounds[i].t : now;
                plays[i] = 0.5f * (years[i] - start) / (now - start) + 0.5f * i / n;
            }
        }

        static float Between(float[] x, float[] y, float at)
        {
            if (at <= x[0]) return y[0];
            for (int i = 1; i < x.Length; i++)
            {
                if (at <= x[i]) return Mathf.Lerp(y[i - 1], y[i], x[i] > x[i - 1] ? (at - x[i - 1]) / (x[i] - x[i - 1]) : 1);
            }

            return y[y.Length - 1];
        }

        float PlayAt(float t) => Between(years, plays, t);

        /// <summary>Where a round lies on its path, 0 to 1.</summary>
        static float Along(int round, int rounds) => (round + 0.6f) / (rounds + 0.2f);

        void Lay(int row, float along, float side, float when, float given, float chance, float size)
        {
            Vector4 b = new Vector4(when, given, chance, size);
            for (int i = 0; given > 0.25f && i <= Corners; i++)
            {
                int k = stones.Count;
                for (int up = 0; up < 2; up++) stones.Add(new Vector4(row, along, side, Side), b, Vector4.zero, new Vector4(2 * Mathf.PI * i / Corners, up));
                if (i > 0) stones.Quad(k - 2, k - 1, k, k + 1);
            }

            for (int part = Top; part <= Ripple; part++)
            {
                int k = stones.Count;
                for (int c = 0; c < 4; c++) stones.Add(new Vector4(row, along, side, part), b, Vector4.zero, new Vector4(c % 2 * 2 - 1, c / 2 * 2 - 1));
                stones.Quad(k, k + 1, k + 2, k + 3);
            }
        }

        // ---------------------------------------------------------------- on the main thread

        public override void Upload(GraphContext ctx)
        {
            if (roads == null || !FrontierRoot.Ready) return;
            transform.SetParent(FrontierRoot.Transform, false);
            material = new Material(Shader.Find("Why/FrWall")) { name = "FrontierStones" };
            material.renderQueue = 3012; // over the streams of peoples, which come down to the lands here
            material.EnableKeyword("FR_STONE");
            material.SetTexture(RoadId, roads.Create("FrontierPaths"));
            int count = stones.Count;
            stoneRenderer = AddMesh("Stones", stones.Upload("FrontierStones"), material);
            stoneRenderer.enabled = false;

            Color steel = Color.Lerp(FrontierLaw.State, Color.white, 0.35f);
            year = new LabelSpec { Text = "2018", Role = LabelRole.Title, Color = FrontierLaw.Attention, Align = TMPro.TextAlignmentOptions.Center, PixelOffset = new Vector2(0, 20), Priority = 11 };
            first = new LabelSpec { Text = Rate(0, 3), Role = LabelRole.Value, Color = steel, Align = TMPro.TextAlignmentOptions.Right, PixelOffset = new Vector2(-18, 36), Priority = 7 };
            second = new LabelSpec { Text = Rate(1, 8), Role = LabelRole.Value, Color = steel, Align = TMPro.TextAlignmentOptions.Left, PixelOffset = new Vector2(22, 34), Priority = 7 };
            title = new LabelSpec { Text = "A stone for each favour, a gap for each refusal", Role = LabelRole.Value, Color = steel, Align = TMPro.TextAlignmentOptions.Center, PixelOffset = new Vector2(0, 40), Priority = 6 };
            LabelSpec[] all = { year, first, second, title };
            foreach (LabelSpec l in all)
            {
                l.Fixed = l.OnTop = l.Hidden = true;
                l.Plate = FrontierPowerLayer.Behind;
            }

            ctx.Labels.Replace(this, all);

            FrontierPicks.Clear(this);
            List<Pick> whole = new List<Pick>();
            for (int i = 0; i < from.Length; i++)
            {
                PowerFacts.Trail p = facts.paths[i];
                whole.Add(At(i, -1, 0.5f, p.name));
                for (int k = 0; k < p.rounds.Count; k++)
                {
                    Pick move = At(i, k, Along(k, p.rounds.Count), $"{p.rounds[k].date.Substring(0, 4)}: {p.rounds[k].text}");
                    float when = laid[i][k];
                    moves.Add(move);
                    foreach ((float From, float To, float Px) r in reach) FrontierPicks.Add(this, move, r.Px, r.From, r.To, () => own > 0.5f && when <= play);
                }
            }

            FrontierSearchables.Register("path", () => whole);
            FrontierCards.Register("path", PathCard);
            FrontierShots.Setting("moves", v => clock = float.Parse(v, CultureInfo.InvariantCulture) * PlaySeconds);
            Debug.Log($"[Why] FrontierMoves: {from.Length} paths, {moves.Count} moves, {count} points of stone");
        }

        /// <summary>Something to point at on a path: between the stones of a round, or the path as a whole.</summary>
        Pick At(int path, int round, float along, string name)
        {
            Vector4 at = roads.At(path, along);
            int tile = land.NearestTile(new Vector2(at.x, at.y));
            Vector2 m = (new Vector2(at.x, at.y) - land.Centre(tile)) / land.Grow(tile);
            return new Pick { Kind = "path", Name = name, Tile = tile, U = m.x, V = m.y, Steps = 0, Data = new Step { Path = path, Round = round } };
        }

        static string Rate(int side, int percent) => $"<b><color=#FFFFFF>{percent}%</color></b> {(side == 0 ? "US tariff\non Chinese goods" : "Chinese tariff\non US goods")}";

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (!FrontierRoot.Ready || stoneRenderer == null) return;
            if (FrontierRoot.Presence <= 0)
            {
                // the names go with the map
                if (stoneRenderer.enabled) Names(ctx.Labels, 0, 0, 0, stoneRenderer.enabled = false);
                own = 0;
                return;
            }

            FrontierState.Ease(ref own, FrontierState.Lens == Lens.Power && FrontierRoot.Measure == Measure.Power);
            // the last move that is known was made this year: later ones nobody has made yet
            float full = Mathf.SmoothStep(0, 1, own) * (1 - FrontierRoot.True) * FrontierRoot.Between * (1 - Mathf.SmoothStep(0, 1, Mathf.InverseLerp(FrontierState.Today + 0.8f, FrontierState.Today + 2.5f, FrontierRoot.Year)));
            stoneRenderer.enabled = full > 0.002f;
            if (!stoneRenderer.enabled)
            {
                clock = 0;
                Names(ctx.Labels, 0, 0, 0, false);
                return;
            }

            bool moved = roads.Refresh() || version != FrontierRoot.Version;
            version = FrontierRoot.Version;
            Pick pick = FrontierState.Picked;
            Step chosen = pick != null && pick.Kind == "path" ? pick.Data as Step : null;
            int zone = pick != null && pick.Kind == "zone" ? pick.Zone : -1;
            // who asks about one move sees the whole path, and the light goes to that move and stays there
            bool held = chosen != null && chosen.Round >= 0;
            float before = clock;
            clock = held ? PlaySeconds : (clock + GraphTime.Delta) % (PlaySeconds + HoldSeconds + FadeSeconds);
            // the path ends in the year shown, and before its first there is none
            play = PowerFacts.Now < years[0] ? -1 : Mathf.Min(Mathf.Clamp01(clock / PlaySeconds), PlayAt(PowerFacts.Now));
            float goal = held ? Mathf.Min(play, laid[chosen.Path][chosen.Round]) : play;
            walk = clock < before && !held ? goal : Mathf.MoveTowards(walk, goal, 1.5f * GraphTime.Delta);
            float fade = Mathf.Clamp01((PlaySeconds + HoldSeconds + FadeSeconds - clock) / FadeSeconds) * Mathf.Clamp01(clock / 0.5f);
            float near = Mathf.InverseLerp(6f, 3f, FrontierRoot.Distance), glide = 1 - Mathf.Exp(-5f * GraphTime.Delta);
            float sea = FrontierLaw.Shown(FrontierRoot.Sea) * FrontierLaw.StepHeight * land.Lift;
            if (Mathf.Abs(sea - seaShown) > 1e-4f)
            {
                // the stones float
                moved = true;
                seaShown = sea;
                foreach (Pick m in moves) m.Steps = FrontierRoot.Sea;
            }

            for (int i = 0; i < from.Length; i++)
            {
                float light = i == 0 ? 1 : Mathf.Lerp(Quiet, 0.85f, near);
                if (chosen != null) light = i == chosen.Path ? 1.25f : 0.22f;
                else if (zone >= 0) light = from[i] == zone || to[i] == zone ? 1.1f : 0.16f;
                ways[i] = new Vector4(Mathf.Lerp(ways[i].x, light, glide), play, PlaySeconds, fade);
                heads[i] = Head(i, walk, sea);
            }

            material.SetVectorArray(WayId, ways);
            material.SetVectorArray(HeadId, heads);
            material.SetVector(ShowId, new Vector4(full, 0, 0, 0));
            material.SetVector(PickedId, held ? new Vector4(chosen.Path, Along(chosen.Round, laid[chosen.Path].Length), 1, 0) : Vector4.zero);
            Names(ctx.Labels, walk, fade * full * FrontierRoot.Presence, chosen?.Path ?? 0, moved); // they fade with the map
        }

        /// <summary>The light on its way: it stands on the round just played and hops to the next as that comes.</summary>
        Vector4 Head(int path, float play, float sea)
        {
            float[] when = laid[path];
            int n = when.Length, k = 0;
            while (k + 1 < n && when[k + 1] <= play) k++;
            float hop = k + 1 < n ? Mathf.Clamp01(1 - (when[k + 1] - play) * PlaySeconds / 0.45f) : 0;
            Vector4 at = roads.At(path, Mathf.Lerp(Along(k, n), Along(Mathf.Min(k + 1, n - 1), n), Mathf.SmoothStep(0, 1, hop)));
            return new Vector4(at.x, sea + 0.035f + Hop * 4 * hop * (1 - hop), at.y, play >= when[0] ? 1 : 0);
        }

        /// <summary>The year beside the light of the path that is asked about, and at the ends of the first the tariffs of that year.</summary>
        void Names(LabelSystem labels, float at, float light, int path, bool moved)
        {
            bool show = at >= 0 && light > 0.4f && ways[path].x > 0.5f && FrontierRoot.Distance > 1.5f, rated = show && path == 0;
            Vector4 start = roads.At(0, 0), end = roads.At(0, 1), here = heads[path];
            // the other paths lie among lands and ships: from afar their year would only hide them
            moved |= Show(labels, year, show && (path == 0 || FrontierRoot.Distance < 6) && Near(here.x, here.z));
            moved |= Show(labels, first, rated && Near(start.x, start.y));
            moved |= Show(labels, second, rated && Near(end.x, end.y));
            Show(labels, title, rated && FrontierRoot.Distance > 6);
            if (!show) return;
            float t = Between(plays, years, at);
            int y = Mathf.FloorToInt(t + 0.001f);
            if (y != yearSaid)
            {
                yearSaid = y;
                labels.SetText(year, y.ToString(CultureInfo.InvariantCulture));
            }

            float[] rates = Rates(facts.paths[0], t);
            int a = Mathf.RoundToInt(rates[1]), b = Mathf.RoundToInt(rates[2]);
            if (a != firstSaid) labels.SetText(first, Rate(0, firstSaid = a));
            if (b != secondSaid) labels.SetText(second, Rate(1, secondSaid = b));
            Vector3 head = FrontierRoot.ToWorld(new Vector3(here.x, here.y, here.z));
            if ((head - year.Data).sqrMagnitude > 1e-10f)
            {
                year.Data = head;
                labels.MarkDirty();
            }

            // the names of the tariffs keep clear of the first and the last stone
            float stone = Stone * FrontierRoot.PixelsAtOne / FrontierRoot.Distance;
            if (Mathf.Abs(stone - stoneShown) > 1)
            {
                stoneShown = stone;
                first.PixelOffset = new Vector2(-12 - 0.6f * stone, 28 + 0.6f * stone);
                second.PixelOffset = new Vector2(20 + 0.6f * stone, 46 + stone);
                moved = true;
            }

            if (!moved) return;
            first.Data = Place(0);
            second.Data = Place(1);
            title.Data = Place(0.5f);
            labels.MarkDirty();
        }

        /// <summary>A place on the water belongs to what the eye looks at; the names of others would only stand at the screen's edge.</summary>
        static bool Near(float x, float z)
        {
            Vector3 focus = FrontierRoot.Focus;
            float reach = 0.95f * FrontierRoot.Distance;
            return (x - focus.x) * (x - focus.x) + (z - focus.z) * (z - focus.z) < reach * reach;
        }

        /// <summary>Shows or hides a label; true when it comes up.</summary>
        static bool Show(LabelSystem labels, LabelSpec label, bool on)
        {
            if (label.Hidden != on) return false;
            label.Hidden = !on;
            labels.MarkDirty();
            return on;
        }

        Vector3 Place(float along)
        {
            Vector4 at = roads.At(0, along);
            return FrontierRoot.ToWorld(new Vector3(at.x, seaShown, at.y));
        }

        Card PathCard(Pick pick)
        {
            if (!(pick.Data is Step step)) return null;
            PowerFacts.Trail p = facts.paths[step.Path];
            int at = step.Round;
            PowerFacts.Round r = p.rounds[Mathf.Max(at, 0)];
            string month = System.DateTime.ParseExact(r.date, "yyyy-MM-dd", CultureInfo.InvariantCulture).ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            Card card = new Card
            {
                Title = at < 0 ? p.name : FrontierPowerLayer.Sentence(r.text), Subtitle = at < 0 ? $"Move by move since {r.date.Substring(0, 4)}" : $"{month}, {p.name}",
                Text = at < 0 ? "A stone for each favour, a gap for each refusal." : Answered(p, r), Accent = FrontierLaw.State,
                Source = (p.rates != null ? "Tariffs: PIIE, Chad Bown. " : "") + "Given or withheld: judged by AI (Jev)."
            };
            if (at >= 0 && p.rates != null)
            {
                float[] now = Rates(p, r.t + 0.01f);
                card.Row("US tariff on China", $"{now[1]:0}%", now[1] / 100, FrontierLaw.State);
                card.Row("Chinese tariff on the US", $"{now[2]:0}%", now[2] / 100, FrontierLaw.State);
            }

            if (p.given > 0) card.Row("Returned within two weeks", $"{p.returned} of {p.given} favours", p.returned / (float)p.given, FrontierLaw.Attention);
            if (p.withheld > 0) card.Row("Struck back within two weeks", $"{p.struckBack} of {p.withheld} refusals", p.struckBack / (float)p.withheld, FrontierLaw.State);
            // what came next, or of the whole path its last moves
            for (int i = at < 0 ? p.rounds.Count - 1 : at + 1; i > 0 && i < p.rounds.Count && card.Rows.Count < 7; i += at < 0 ? -1 : 1)
            {
                PowerFacts.Round m = p.rounds[i];
                if (m.t <= PowerFacts.Now && !FrontierPowerLayer.Tell(card, m.date, m.text, m.given, m.answer.HasValue ? 1 : 0)) break;
            }

            return card;
        }

        /// <summary>What kind of move it was, and what the other side did.</summary>
        static string Answered(PowerFacts.Trail p, PowerFacts.Round r)
        {
            if (r == p.rounds[0]) return "Both sides still give.";
            string other = p.sides[1 - r.by], days = r.answer == 0 ? "the same day" : r.answer == 1 ? "a day later" : r.answer + " days later";
            if (r.given > 0.75f) return r.answer.HasValue ? $"A favour, returned by {other} {days}." : $"A favour. {other} returned none within two weeks.";
            return r.given > 0.25f ? "Half a favour, half a refusal." : r.answer.HasValue ? $"A refusal. {other} struck back {days}." : $"A refusal. {other} did not strike back within two weeks.";
        }

        /// <summary>Both tariffs of a path at a time: from when they hold, the first side's, the other's, percent.</summary>
        static float[] Rates(PowerFacts.Trail p, float t)
        {
            int r = 0;
            while (r + 1 < p.rates.Count && p.rates[r + 1][0] <= t) r++;
            return p.rates[r];
        }
    }
}
