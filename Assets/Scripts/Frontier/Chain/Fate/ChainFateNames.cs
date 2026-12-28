using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The few names on the tree while one looks ahead, each with one number and no number twice: firms whose future is open, a rich one that is all
    /// but settled, the largest trade and the largest thing one can weigh. A name stands right at its crown, and only where one sees whose it is;
    /// in the thick of the tree nobody is named. All other names of the tree are silent meanwhile. Main thread.
    /// </summary>
    internal sealed class ChainFateNames
    {
        /// <summary>The most open firms that are named, on a wide screen and on one held upright.</summary>
        const int Open = 4, OpenUpright = 2;

        /// <summary>Points of a name, and of one on a screen held upright; how broad a crown must be to be named there and there, in points.</summary>
        const float Broad = 17, Tall = 20, Seen = 5, SeenUpright = 3.9f;

        /// <summary>What a place may cost, in parts of the room the name takes; and how much better another must be for a name to go there.</summary>
        const float Clear = 0.75f, Better = 0.25f;

        /// <summary>How long the picture must be still before it is looked anew who can be named, and how long one waits for that at most.</summary>
        const float Still = 0.3f, Patience = 2f;

        /// <summary>Where at its crown a name may stand: beside it, level, a little higher or lower; over it, under it. And how far off it, in points.</summary>
        static readonly Vector2[] Ways = { new Vector2(1, 0), new Vector2(-1, 0), new Vector2(1, 0.45f), new Vector2(-1, 0.45f), new Vector2(1, -0.45f), new Vector2(-1, -0.45f), new Vector2(0, 1), new Vector2(0, -1),
            // all of it below its crown: for one that hangs right under the golden ring
            new Vector2(1, -1), new Vector2(-1, -1) };

        static readonly float[] Off = { 4, 10 };

        static readonly List<(int, string)> nobody = new List<(int, string)>();

        readonly ChainNet net;
        readonly ChainField.Fate[] fates;
        readonly GraphContext ctx;
        readonly ChainHairs hairs;
        readonly LabelSpec[] specs = new LabelSpec[Open + 3];
        readonly int[] named = new int[Open + 3], place = new int[Open + 3], before = new int[Open + 3];
        readonly bool[] slim = new bool[Open + 3];
        readonly List<ChainNet.Node> open = new List<ChainNet.Node>(), rich = new List<ChainNet.Node>();
        readonly Rect[] crowns, taken = new Rect[Open + 3], words = new Rect[3];
        readonly Vector2[] ring = new Vector2[32];
        readonly List<int> near = new List<int>(64);
        readonly HashSet<string> numbers = new HashSet<string>();
        ChainNet.Node trade, good;
        int count, years = -1, asked;
        bool speaks, upright, chosen, circled;
        CameraPose seen;
        float still, since, laid;

        public ChainFateNames(ChainNet net, ChainField.Fate[] fates, GraphContext ctx, object owner, ChainHairs hairs)
        {
            (this.net, this.fates, this.ctx, this.hairs) = (net, fates, ctx, hairs);
            crowns = new Rect[net.Nodes.Count];
            for (int k = 0; k < specs.Length; k++)
            {
                int own = k;
                specs[k] = new LabelSpec
                {
                    Text = " ", Fixed = true, Hidden = true, OnTop = true, SizePx = Broad, Align = TextAlignmentOptions.Center, Color = Color.white, Plate = new Color(0.012f, 0.014f, 0.022f, 0.62f),
                    Priority = 160 - k, Candidates = false, OnClick = () => FrontierState.Picked = ChainLayer.PickOf(net.Nodes[named[own]])
                };
            }

            ctx.Labels.Replace(owner, specs);
        }

        /// <summary>Which names and what they say; called every frame while one looks ahead, and once when that ends.</summary>
        public void Tick(bool speak, int year, CameraRig rig, float dt)
        {
            if (!speak)
            {
                if (!speaks) return;
                speaks = false;
                foreach (LabelSpec l in specs) l.Hidden = true;
                ctx.Labels.MarkDirty();
                hairs.Clear();
                hairs.Show();
                ChainLentNames.GiveBack(this);
                return;
            }

            if (!speaks || upright != ChainRoot.Upright)
            {
                if (open.Count == 0) Sort();
                speaks = true;
                upright = ChainRoot.Upright;
                chosen = false;
                count = 0;
                years = -1;
                since = laid = 0;
                still = Still;
                seen = rig.Pose;
                foreach (LabelSpec l in specs)
                {
                    l.SizePx = ChainLetters.Px(upright ? Tall : Broad);
                    ctx.Labels.SetText(l, " ");
                }
            }

            if (!ChainLentNames.Has(this)) ChainLentNames.Take(this, nobody);
            if (asked != ChainNames.Version)
            {
                for (int i = 0; i < fates.Length; i++) ChainNames.Rank(i, 0);
                asked = ChainNames.Version;
            }

            if (year != years)
            {
                years = year;
                for (int k = 0; k < count; k++) ctx.Labels.SetText(specs[k], Said(net.Nodes[named[k]], years, slim[k], out _));
                laid = 0;
            }

            // who is named is looked for when the picture stands still, where they stand also while it moves, but not all the time
            CameraPose pose = rig.Pose;
            bool moved = (pose.Target - seen.Target).sqrMagnitude > 1e-6f || Mathf.Abs(pose.Distance - seen.Distance) > 1e-4f || Mathf.Abs(pose.Yaw - seen.Yaw) + Mathf.Abs(pose.Pitch - seen.Pitch) > 1e-3f;
            seen = pose;
            since += dt;
            laid -= dt;
            bool rested = still < Still;
            still = moved ? 0 : still + dt;
            rested &= still >= Still;
            if (rested || !chosen && (still >= Still || since > Patience))
            {
                Measure(rig);
                Choose();
                Set(rig);
                laid = 0.12f;
            }
            else if (chosen && laid <= 0 && (moved || laid > -1))
            {
                Measure(rig);
                for (int k = 0; k < count; k++) Stand(k, named[k], place[k]);
                Set(rig);
                laid = 0.12f;
            }
        }

        /// <param name="narrow">In three short lines, where there is no room beside a crown for a long one.</param>
        /// <remarks>Of trades the sentence says which were counted: American ones, not all the trades of the world.</remarks>
        string Said(ChainNet.Node n, int year, bool narrow, out string number)
        {
            number = "";
            if (year == 0) return n.Brief;
            string line;
            if (n.kind == "company")
            {
                number = ChainFate.OneIn(ChainFate.Gone(fates[n.Index], year));
                line = $"\u2248 {number} " + (narrow ? "gone\nor bought" : "gone or bought");
            }
            else
            {
                number = Hundred(ChainFate.Chance(fates[n.Index], 1, year));
                bool goods = n.kind == "good";
                line = narrow ? $"of 100 American\n{(goods ? "goods trades" : "trades")} \u2248 {number}\ngrow" : $"of 100 American {(goods ? "goods " : "")}trades\n\u2248 {number} grow";
            }

            return $"{n.Brief}\n<size=82%><color=#C3CBDA>{line}";
        }

        /// <summary>A large part of a hundred, no closer than it was counted.</summary>
        static string Hundred(float p) => (p > 0.975f ? Mathf.RoundToInt(100 * p) : 5 * Mathf.RoundToInt(20 * p)).ToString(CultureInfo.InvariantCulture);

        /// <summary>All that could be named, in the order of how much their number tells.</summary>
        void Sort()
        {
            foreach (ChainNet.Node n in net.Nodes)
            {
                if (!n.Here || fates[n.Index] == null) continue;
                if (n.kind == "company")
                {
                    open.Add(n);
                    rich.Add(n);
                }
                else if (n.kind == "industry")
                {
                    if (trade == null || n.stays > trade.stays) trade = n;
                }
                else if (good == null || n.stays > good.stays) good = n;
            }

            // a small one that may vanish is no news, a large one is
            float Tells(ChainNet.Node n) => ChainFate.Gone(fates[n.Index], ChainFate.Last) * Mathf.Pow((float)n.usd, 0.33f);
            open.Sort((a, b) => Tells(b).CompareTo(Tells(a)));
            // among the rich ones those first that hang as high as the open ones do
            float high = 0;
            foreach (ChainNet.Node n in rich) high = Mathf.Max(high, n.level);
            double Shows(ChainNet.Node n) => n.gold + (n.level >= high - 0.3f ? 1e6 : 0);
            rich.Sort((a, b) => Shows(b).CompareTo(Shows(a)));
        }

        /// <summary>Who has a clear place at its crown; those who are named already stay if they have.</summary>
        void Choose()
        {
            int stood = count, firms = 0, most = upright ? OpenUpright : Open;
            for (int k = 0; k < stood; k++) before[k] = named[k];
            count = 0;
            numbers.Clear();
            bool settled = false;
            float least = ChainFate.Gone(fates[rich[0].Index], ChainFate.Last) * 1.2f;
            bool Settled(int i) => ChainFate.Gone(fates[i], ChainFate.Last) <= least;
            for (int k = 0; k < stood; k++)
            {
                ChainNet.Node n = net.Nodes[before[k]];
                if (!Name(n) || n.kind != "company") continue;
                if (Settled(n.Index)) settled = true;
                else firms++;
            }

            for (int k = 0; k < open.Count && firms < most; k++)
            {
                if (!Settled(open[k].Index) && Name(open[k])) firms++;
            }

            for (int k = 0; k < rich.Count && !settled; k++) settled = Settled(rich[k].Index) && Name(rich[k]);
            Name(trade);
            if (!upright) Name(good);
            for (int k = 0; k < specs.Length; k++) specs[k].Hidden = k >= count;
            chosen = true;
        }

        bool Name(ChainNet.Node n)
        {
            if (n == null || count >= specs.Length || crowns[n.Index].width < (upright ? SeenUpright : Seen) * LabelSystem.UiScale) return false;
            for (int k = 0; k < count; k++)
            {
                if (named[k] == n.Index) return false;
            }

            // the same are named in every year, those whose numbers differ in the last one
            string number = "";
            bool clear = false;
            for (int k = upright ? 1 : 0; k < 2 && !clear; k++)
            {
                string says = Said(n, ChainFate.Last, slim[count] = k == 1, out number);
                if (numbers.Contains(number)) return false;
                ctx.Labels.SetText(specs[count], says);
                clear = Stand(count, n.Index, -1) <= Clear;
            }

            if (!clear) return false;
            numbers.Add(number);
            ctx.Labels.SetText(specs[count], Said(n, years, slim[count], out _));
            Stand(count, n.Index, place[count]);
            named[count++] = n.Index;
            return true;
        }

        // ---------------------------------------------------------------- where they stand

        /// <summary>Where all crowns are on the screen, with their rings, and what else stands there.</summary>
        void Measure(CameraRig rig)
        {
            ChainGpu gpu = ChainGpu.Now;
            Camera cam = rig.Cam;
            float wide = cam.pixelWidth, high = cam.pixelHeight;
            for (int i = 0; i < crowns.Length; i++)
            {
                crowns[i] = default;
                if (gpu.Reach[i] <= 1e-3f || !net.Nodes[i].Here) continue;
                Vector3 at = cam.WorldToScreenPoint(ChainRoot.ToWorld(gpu.At[i]));
                if (at.z <= 0) continue;
                float size = high / (2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f) * at.z);
                Vector2 half = new Vector2(gpu.Reach[i], gpu.Tall[i]) * (0.96f * Wider(i) * size);
                // round a small crown whose future is open the field is as wide as one can see (Why/ChFate)
                if (years > 0 && fates[i] != null && net.Nodes[i].kind == "company") half = Vector2.Max(half, Vector2.one * (15 * LabelSystem.UiScale));
                // the front of its rings hangs below it
                crowns[i] = Rect.MinMaxRect(at.x - half.x, at.y - half.y - 0.5f * gpu.Reach[i] * size, at.x + half.x, at.y + half.y);
            }

            circled = ChainRing.Known;
            for (int k = 0; circled && k < ring.Length; k++) ring[k] = cam.WorldToScreenPoint(ChainRoot.ToWorld(ChainRing.At(2f * k / ring.Length - 1)));
            // the words at the top and at the foot
            words[0] = upright ? new Rect(0, 0.80f * high, wide, high) : new Rect(0, 0.775f * high, 0.40f * high, high);
            words[1] = upright ? new Rect(0, 0, wide, 0.23f * high) : new Rect(0, 0, wide, 0.12f * high);
            words[2] = new Rect(0, 0.90f * high, wide, high);
        }

        /// <summary>How much further out than today's edge most of a field reaches, in the year that is shown.</summary>
        float Wider(int i) => fates[i] == null || years <= 0 ? 1 : Mathf.Clamp(Mathf.Sqrt(ChainFate.Times(fates[i], 60, years)), 1, 1.35f);

        static float Shared(Rect a, Rect b) => Mathf.Max(0, Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin)) * Mathf.Max(0, Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin));

        static float Between(Rect a, Rect b)
        {
            float x = Mathf.Max(0, Mathf.Max(a.xMin - b.xMax, b.xMin - a.xMax)), y = Mathf.Max(0, Mathf.Max(a.yMin - b.yMax, b.yMin - a.yMax));
            return Mathf.Sqrt(x * x + y * y);
        }

        /// <summary>Half the breadth of the golden ring as it looks, label units.</summary>
        const float RingAir = 7;

        /// <summary>Looks for the best place of name k at a crown, and gives back what it costs; now: the place it has, which it keeps if none is much better.</summary>
        float Stand(int k, int i, int now)
        {
            LabelSpec l = specs[k];
            float unit = LabelSystem.UiScale, head = 40 * unit;
            Rect own = crowns[i];
            Vector2 box = new Vector2(l.Width, l.SizePx * 1.12f * l.Lines) * unit;
            near.Clear();
            Rect about = Rect.MinMaxRect(own.xMin - box.x - head, own.yMin - box.y - head, own.xMax + box.x + head, own.yMax + box.y + head);
            for (int j = 0; j < crowns.Length; j++)
            {
                if (j != i && crowns[j].width > 0 && crowns[j].Overlaps(about)) near.Add(j);
            }

            float least = float.MaxValue, kept = float.MaxValue;
            int best = 0;
            for (int c = 0; c < Ways.Length * Off.Length; c++)
            {
                float cost = Cost(k, own, At(own, box, c, unit), c, head);
                if (c == now) kept = cost;
                if (cost < least) (best, least) = (c, cost);
            }

            if (kept < least + Better) (best, least) = (now, kept);
            place[k] = best;
            taken[k] = At(own, box, best, unit);
            return least;
        }

        static Rect At(Rect own, Vector2 box, int c, float unit)
        {
            Vector2 way = Ways[c / Off.Length];
            float gap = Off[c % Off.Length] * unit, level = own.yMax - 0.36f * own.height;
            if (way.x == 0) return new Rect(own.center.x - 0.5f * box.x, way.y > 0 ? own.yMax + 0.5f * gap : own.yMin - 0.5f * gap - box.y, box.x, box.y);
            return new Rect(way.x > 0 ? own.xMax + gap : own.xMin - gap - box.x, level + (way.y - 0.5f) * box.y, box.x, box.y);
        }

        float Cost(int k, Rect own, Rect r, int c, float head)
        {
            Vector2 way = Ways[c / Off.Length];
            float room = r.width * r.height, cost = (way.x == 0 ? 0.10f : 0.05f * Mathf.Abs(way.y)) + 0.12f * (c % Off.Length);
            // where one begins to read
            Rect first = way.x > 0 ? new Rect(r.xMin, r.yMin, head, r.height) : way.x < 0 ? new Rect(r.xMax - head, r.yMin, head, r.height) : new Rect(own.center.x - 0.5f * head, r.yMin, head, r.height);
            float away = Between(first, own);
            foreach (int j in near)
            {
                Rect other = crowns[j];
                cost += 3 * Shared(r, other) / room;
                // whose name is it? none that one sees as well may be as near
                if (other.width > 0.1f * head) cost += 0.5f * Mathf.Min(1, other.width / Mathf.Max(own.width, 0.2f * head)) * Mathf.Max(0, 1 - (Between(first, other) - away) / (0.35f * head));
            }

            for (int j = 0; j < k; j++) cost += 8 * Shared(r, taken[j]) / room;
            foreach (Rect w in words) cost += 6 * Shared(r, w) / room;
            // the golden ring runs through no letters: its band is some units broad, and between two places of it it runs straight on
            for (int j = 0; circled && j < ring.Length; j++)
            {
                if (UI.ChainReasons.Through(ring[j], ring[(j + 1) % ring.Length], r, RingAir * LabelSystem.UiScale)) cost += j % 2 == 0 ? 1.2f : 0.6f;
            }

            return r.xMin < 0.3f * head || r.xMax > words[1].width - 0.3f * head ? cost + 6 : cost;
        }

        /// <summary>
        /// Gives the names the places that were found, the text always beginning or ending at its crown. A crown is often a tiny thing in
        /// a wide field of chances: a thin line leads from each name that stands off it.
        /// </summary>
        void Set(CameraRig rig)
        {
            Camera cam = rig.Cam;
            float unit = LabelSystem.UiScale;
            ChainGpu gpu = ChainGpu.Now;
            hairs.Clear();
            for (int k = 0; k < count; k++)
            {
                LabelSpec l = specs[k];
                Rect r = taken[k];
                float side = Ways[place[k] / Off.Length].x;
                ChainLetters.Set(ctx, l, side > 0 ? TextAlignmentOptions.Left : side < 0 ? TextAlignmentOptions.Right : TextAlignmentOptions.Center, upright ? Tall : Broad);
                l.Data = ChainRoot.ToWorld(gpu.At[named[k]]);
                Vector3 at = cam.WorldToScreenPoint(l.Data);
                l.PixelOffset = (new Vector2(side > 0 ? r.xMin : side < 0 ? r.xMax : r.center.x, r.center.y) - (Vector2)at) / unit;
                // the crown itself, not the field of chances round it
                Vector2 half = new Vector2(gpu.Reach[named[k]], gpu.Tall[named[k]]) * (cam.pixelHeight / (2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f) * at.z));
                hairs.Tie(gpu.At[named[k]], new Rect(r.position - (Vector2)at, r.size), Vector2.zero, half, 8 * unit, 1);
            }

            hairs.Show();

            ctx.Labels.MarkDirty();
        }
    }
}
