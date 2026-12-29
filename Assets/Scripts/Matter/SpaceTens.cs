using System;
using System.Collections.Generic;
using System.Globalization;
using TMPro;
using UnityEngine;
using Why.Laws;

namespace Why.Matter
{
    /// <summary>
    /// The powers of ten at the blades of space, as the numbers on an axis: on the rim of each how many metres things are across there, and in one gap what lies
    /// between two blades: ten times, ten times, ten times. Once the camera has come to rest the numbers look for their places together, so that they stand in one
    /// row that can be read along: as far out as there is room, off the names, the icons and the drawing of the rules, and none far from the ones beside it. Where
    /// not all have room every second one stands there, or every third, and the others in a row of their own a little further in, by turns; or, where the icons take
    /// two blades side by side, the row goes on past those. A number that is pointed at is its blade.
    /// </summary>
    public sealed class SpaceTens
    {
        /// <summary>The gaps (by the smaller of the two blades) in which the steps of ten may stand in a view, the best first, and how far out along them they look for room
        /// (shares of the whole length): from the best place on, to both sides.</summary>
        static readonly (string view, double[] gaps, float[] along)[] Views =
        {
            ("overview", new double[] { 3, 6, 0, 9, 12, 15 }, From(0.82f, 0.56f, 0.97f)), ("cosmos", new double[] { 12, 9, 15, 6, 3 }, From(0.44f, 0.32f, 0.74f)),
            ("stars", new double[] { 0, 3, 6 }, From(0.44f, 0.32f, 0.74f)), ("earth", new double[] { 0, 3, 6 }, From(0.44f, 0.32f, 0.74f))
        };

        static float[] From(float best, float least, float most)
        {
            const float step = 0.02f;
            List<float> all = new List<float> { best };
            for (float off = step; off < 1; off += step)
            {
                if (best + off <= most) all.Add(best + off);
                if (best - off >= least) all.Add(best - off);
            }

            return all.ToArray();
        }

        /// <summary>Where a number may stand along its rim: from close to the tip inward in equal steps (shares of the whole length).</summary>
        const float AtTip = 0.97f, Apart = 0.03f;
        const int Places = 23;

        /// <summary>What a row of numbers costs: a step in from the tip; a step of difference between two neighbours, squared; a turn of the row, squared; a place close to the
        /// little picture of another size, which it would be read for; a number that stands further in, out of the row; and one that is left out.</summary>
        const float Inward = 0.5f, Slope = 0.4f, Bend = 1, ByIcon = 12, Second = 3, LeftOut = 22;

        /// <summary>So many numbers at the two ends together may be left out of a row, and so many stand in it at least.</summary>
        const int AtEnds = 6, Fewest = 3;

        /// <summary>Two neighbours in the row are at most so many steps apart, by how many blades there are from one to the next.</summary>
        static readonly int[] Reach = { 3, 5, 6 };
        const int Widest = 13;

        /// <summary>How large the numbers are on a wide screen and on a tall one, at least so many pixels where the window is small (px at 1080p); how far a number keeps
        /// from the icon of another size, and a step of ten from a number.</summary>
        const float TipWide = 16, TipTall = 17, StepWide = 14, StepTall = 15, LeastPx = 13.5f, OffIcons = 24, OffNumbers = 34;

        /// <summary>What it keeps from the edges of the picture, from the title above and from the line of time below (canvas units).</summary>
        const float Edge = 20, Head = 104, Foot = 150;

        /// <summary>Before these a number comes when the names are placed. In "Everything" it comes before the names that only the pointer brings: they give way.</summary>
        const float Comes = 44, ComesFirst = 70;

        /// <summary>So long after the camera has come to rest the numbers look for their places (seconds): again and again, since the icons and their names are still on their
        /// way to theirs. A number slides by so much of the rim's length a second.</summary>
        static readonly float[] LookAt = { 0.25f, 0.8f, 1.5f, 2.5f, 4 };
        const float Slides = 0.9f;

        static readonly Color Tip = new Color(0.8f, 0.78f, 0.78f), Lit = Color.white, Step = new Color(0.8f, 0.76f, 0.76f), Under = new Color(0.02f, 0.012f, 0.014f, 0.6f);

        sealed class Mark
        {
            public LabelSpec Label;
            public double Size;
            public float At = AtTip, To = AtTip;
            public bool Free;
        }

        static SpaceTens current;
        static readonly Predicate<LabelSpec> Ours = spec => spec.Mark;

        readonly ViewNames names = new ViewNames();
        readonly List<Mark> tips = new List<Mark>(), steps = new List<Mark>();
        readonly List<Rect> taken = new List<Rect>(), numbers = new List<Rect>();
        readonly List<Vector2[]> ways = new List<Vector2[]>();
        ViewPreset view;
        double[] gaps = Array.Empty<double>();
        float[] along = Array.Empty<float>();
        double gap;
        int law = -1, seen = -1, looks;
        float rested, scale = -1;
        bool here;

        // the places of the numbers on the screen, number after number from the smallest: where each is, what it takes there, whether it can stand there and at what cost
        Vector2[] at;
        Rect[] boxes;
        bool[] drawn, free;
        float[] costs, cheapest;

        // the row that is being looked for: for each number, place and difference to the one before what the row costs up to there, and the difference before that
        float[] sums, sumsNext;
        sbyte[] before;

        // the same for the row that goes on past blades without room, and for each of its numbers which one it comes after, with the difference before that (below 0: it is the first)
        float[] past;
        short[] after;
        readonly List<int> there = new List<int>(), row = new List<int>();
        int[] places, best, tried;

        public void Prepare(GraphContext ctx, IReadOnlyList<SpaceShell> blades)
        {
            foreach (SpaceShell blade in blades) tips.Add(Add(blade.Size, Power(blade.Size), Tip, Under, () => SpacePointer.Pick(blade)));
            for (int k = 0; k < SpaceShells.Step; k++) steps.Add(Add(k + 0.5, "\u00d710", Step, default, null));
            // all of them or none
            for (int k = 0; k < steps.Count; k++) steps[k].Label.With = steps[(k + 1) % steps.Count].Label;
            int all = tips.Count * Places;
            at = new Vector2[all];
            boxes = new Rect[all];
            drawn = new bool[all];
            free = new bool[all];
            costs = new float[all];
            cheapest = new float[tips.Count];
            sums = new float[Places * Widest];
            sumsNext = new float[Places * Widest];
            before = new sbyte[all * Widest];
            past = new float[all * Widest];
            after = new short[all * Widest];
            places = new int[tips.Count];
            best = new int[tips.Count];
            tried = new int[tips.Count];
            current = this;

            Mark Add(double size, string text, Color colour, Color plate, Action onClick)
            {
                LabelSpec label = new LabelSpec
                {
                    Text = text, Fixed = true, Priority = Comes, SizePx = TipWide, Color = colour, Align = TextAlignmentOptions.Center, Plate = plate, Mark = true, Hidden = true, OnClick = onClick
                };
                ctx.Labels.Add(label);
                return new Mark { Label = label, Size = size };
            }
        }

        /// <summary>What stands at the rim of a blade: the unit only at the two ends of the scale, except where a sentence says it.</summary>
        public static string Power(double size, bool unit = false) =>
            size < 0.5 ? "1 m" : "10<voffset=0.36em><size=88%>" + size.ToString("0", CultureInfo.InvariantCulture) + "</size></voffset>" + (unit || size > SpaceLaw.GreatestSize - 0.5 ? " m" : "");

        /// <summary>The size a number on the screen stands for; null for all other names.</summary>
        public static double? Named(LabelSpec label)
        {
            if (label == null || !label.Mark || current == null) return null;
            foreach (Mark m in current.tips)
                if (m.Label == label) return m.Size;

            return null;
        }

        /// <summary>Where the number of a blade stands (in the world), or null without one.</summary>
        public static Vector3? At(SpaceShell shell)
        {
            if (current == null || shell == null) return null;
            foreach (Mark m in current.tips)
                if (!m.Label.Hidden && Math.Abs(m.Size - shell.Size) < 0.01) return m.Label.Data;

            return null;
        }

        public void OnFocus(ViewPreset preset)
        {
            names.OnFocus(preset);
            view = ViewPresets.Get(ViewNames.Like(preset));
            int i = Array.FindIndex(Views, v => v.view == view.Id);
            here = i >= 0;
            gaps = here ? Views[i].gaps : Array.Empty<double>();
            along = here ? Views[i].along : Array.Empty<float>();
            looks = 0;
            rested = 0;
            foreach (Mark m in tips) m.Free = false;
            foreach (Mark m in steps) m.Free = false;
        }

        public void Tick(GraphContext ctx, CameraRig rig, SpaceSight sight)
        {
            names.Tick(ctx, rig);
            if (rig == null || rig.Cam == null) return;
            Dress(ctx.Labels);
            SpaceLaw now = SpaceLaw.Now;
            bool moved = law != SpaceLaw.Version;
            rested = rig.Version != seen || moved ? 0 : rested + GraphTime.Delta;
            if (rested == 0) looks = 0;
            law = SpaceLaw.Version;
            seen = rig.Version;
            if (here && looks < LookAt.Length && rested >= LookAt[looks])
            {
                looks++;
                moved = true;
                Look(ctx, rig, sight, now);
            }

            foreach (Mark m in tips)
            {
                if (m.At != m.To) moved = true;
                m.At = m.Label.Hidden ? m.To : Mathf.MoveTowards(m.At, m.To, Slides * GraphTime.Delta);
            }

            bool changed = moved;
            foreach (Mark m in tips) changed |= Set(m, m.Size);
            foreach (Mark m in steps) changed |= Set(m, gap + m.Size);
            if (changed) ctx.Labels.MarkDirty();

            bool Set(Mark m, double size)
            {
                if (moved) m.Label.Data = Place(now, size, m.At);
                bool hidden = !(here && names.There && m.Free), other = m.Label.Hidden != hidden;
                m.Label.Hidden = hidden;
                return other;
            }
        }

        /// <summary>Their size on this screen, what gives way to them in this view, and the light on the number of the blade that is pointed at.</summary>
        void Dress(LabelSystem labels)
        {
            float px = LabelSystem.UiScale * (ScreenLayout.IsPortrait ? -1 : 1);
            if (px != scale)
            {
                scale = px;
                float least = LeastPx / LabelSystem.UiScale;
                foreach (Mark m in tips) labels.Resize(m.Label, Mathf.Max(ScreenLayout.IsPortrait ? TipTall : TipWide, least));
                foreach (Mark m in steps) labels.Resize(m.Label, Mathf.Max(ScreenLayout.IsPortrait ? StepTall : StepWide, least));
                looks = 0;
            }

            SpaceShell over = SpacePointer.Over;
            foreach (Mark m in tips) m.Label.Color = over != null && Math.Abs(over.Size - m.Size) < 0.01 ? Lit : Tip;
            float comes = view != null && view.Id == "overview" ? ComesFirst : Comes;
            foreach (Mark m in tips) labels.Prefer(m.Label, comes);
            foreach (Mark m in steps) labels.Prefer(m.Label, comes);
        }

        /// <summary>For the self-check: which blades have a number, and those whose number has a place and does not stand there all the same.</summary>
        public string Missing(GraphContext ctx, out bool wrong)
        {
            List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>();
            ctx.Labels.Shown(shown);
            wrong = false;
            if (!here || looks < LookAt.Length) return null;
            List<string> with = new List<string>();
            foreach (Mark m in tips)
            {
                bool stands = shown.Exists(s => s.spec == m.Label);
                if (m.Free) with.Add($"10^{m.Size:0} at {m.To:0.00}{(stands ? "" : " (pushed out)")}");
                wrong |= m.Free && !stands;
            }

            int times = steps.FindAll(m => shown.Exists(s => s.spec == m.Label)).Count;
            wrong |= steps[0].Free && times < steps.Count;
            return $"{with.Count} of {tips.Count} blades ({string.Join(", ", with)}), and {times} times ten in the gap after 10^{gap:0}";
        }

        static Vector3 Place(SpaceLaw law, double size, float share) =>
            GraphWarp.OnPath(law.Along(size, share * law.Ends), law.Outward(share * law.Ends), GraphStyle.MatterY);

        static float Share(int place) => AtTip - Apart * place;

        /// <summary>From here on a blade is followed outward, in such steps (shares of its length), until so little of it shows.</summary>
        const float Begins = 0.1f, Paces = 0.02f, Dark = 0.2f;

        /// <summary>Finds the numbers their row, and then a gap with room for the three steps.</summary>
        void Look(GraphContext ctx, CameraRig rig, SpaceSight sight, SpaceLaw law)
        {
            // the small drawing of the rules with its equations, and the strand from it to the Big Bang
            taken.Clear();
            ways.Clear();
            numbers.Clear();
            foreach (Mark m in tips) ctx.Labels.SetText(m.Label, Power(m.Size));
            RootsLayer.Keeps(view, GraphWarp.Current, rig.Pose, taken, ways);
            sight.Refresh();
            Survey(ctx, rig, sight, law);
            bool found = Choose();
            for (int i = 0; i < tips.Count; i++)
            {
                tips[i].Free = found && best[i] >= 0;
                if (!tips[i].Free) continue;
                tips[i].To = Share(best[i]);
                numbers.Add(boxes[i * Places + best[i]]);
            }

            // the unit stands at the greatest that has room for it (at the two ends of the scale it always does)
            for (int i = tips.Count - 1, j = numbers.Count - 1; found && i >= 0; i--)
            {
                if (!tips[i].Free) continue;
                Rect plain = numbers[j];
                ctx.Labels.SetText(tips[i].Label, Power(tips[i].Size, true));
                numbers.RemoveAt(j);
                Seen(ctx, rig, sight, law, tips[i], tips[i].Size, tips[i].To, out _, out Rect wide, out bool drawn, out bool clear);
                bool fits = drawn && clear && !numbers.Exists(n => n.Overlaps(wide));
                numbers.Insert(j--, fits ? wide : plain);
                if (fits) break;
                ctx.Labels.SetText(tips[i].Label, Power(tips[i].Size));
            }

            float off = OffNumbers * LabelSystem.UiScale;
            foreach (Rect n in numbers) taken.Add(new Rect(n.x - off, n.y - off, n.width + 2 * off, n.height + 2 * off));

            foreach (Mark m in steps) m.Free = false;
            foreach (double from in gaps)
                foreach (float share in along)
                {
                    bool room = true;
                    Rect last = default;
                    for (int k = 0; k < steps.Count && room; k++)
                    {
                        Seen(ctx, rig, sight, law, steps[k], from + steps[k].Size, share, out _, out Rect box, out bool drawn, out bool clear);
                        room = drawn && clear && !(k > 0 && box.Overlaps(last));
                        last = box;
                    }

                    if (!room) continue;
                    gap = from;
                    foreach (Mark m in steps)
                    {
                        m.At = m.To = share;
                        m.Free = true;
                    }

                    return;
                }
        }

        /// <summary>Looks at each place of each number.</summary>
        void Survey(GraphContext ctx, CameraRig rig, SpaceSight sight, SpaceLaw law)
        {
            there.Clear();
            for (int i = 0; i < tips.Count; i++)
            {
                bool any = false;
                float ends = Followed(rig.Cam, law, tips[i].Size);
                cheapest[i] = float.MaxValue;
                for (int k = 0; k < Places; k++)
                {
                    int n = i * Places + k;
                    Seen(ctx, rig, sight, law, tips[i], tips[i].Size, Share(k), out at[n], out boxes[n], out drawn[n], out free[n]);
                    any |= drawn[n];
                    free[n] &= Share(k) <= ends;
                    float off = OffIcons * LabelSystem.UiScale;
                    Rect round = boxes[n];
                    costs[n] = Inward * k + (free[n] && MatterBodiesLayer.AnotherBeside(new Rect(round.x - off, round.y - off, round.width + 2 * off, round.height + 2 * off), tips[i].Size) ? ByIcon : 0);
                    if (free[n]) cheapest[i] = Mathf.Min(cheapest[i], costs[n]);
                }

                if (any) there.Add(i);
            }
        }

        /// <summary>
        /// How far out (a share of its length) the eye can follow a blade: until it runs into the room that the small rules keep dark. In "Everything" the greatest come out again on
        /// the other side of that room, over the lands; a number there would be read as the size of whatever lies beside it.
        /// </summary>
        static float Followed(Camera cam, SpaceLaw law, double size)
        {
            for (float share = Begins; share < AtTip; share += Paces)
            {
                Vector3 p = cam.WorldToScreenPoint(Place(law, size, share));
                if (p.z > 0 && RootsLayer.Open(p) < Dark) return share;
            }

            return 1;
        }

        /// <summary>
        /// The places of the numbers (<see cref="best"/>, below 0 none), so that the least speaks against them: in one row as far out as it can be, or by turns in that row, of
        /// every second or every third blade, and in one further in. The outer row may stop short of a few at the ends, where nothing is missed between two numbers; and where that
        /// says less against it, one row goes on past the blades that have no room (<see cref="Past"/>).
        /// </summary>
        bool Choose()
        {
            for (int i = 0; i < best.Length; i++) best[i] = -1;
            // where a stop of the tour has gone close to something else, no blade is in the picture at all
            if (there.Count == 0) return false;
            float least = float.MaxValue;
            for (int every = 1; every <= Reach.Length; every++)
                for (int first = 0; first < every; first++)
                    for (int ends = 0; ends < (AtEnds + 1) * (AtEnds + 1); ends++)
                    {
                        int foot = ends / (AtEnds + 1), head = ends % (AtEnds + 1);
                        if (foot + head > AtEnds) continue;
                        row.Clear();
                        for (int j = there.Count - 1 - first - every * head; j >= every * foot; j -= every) row.Add(there[j]);
                        if (row.Count < Mathf.Min(Fewest, there.Count) || AtLeast() >= least) continue;
                        Better(Lay(Reach[every - 1]));
                    }

            Better(Past());
            return least < float.MaxValue;

            void Better(float cost)
            {
                if (cost >= least) return;
                cost += Fill();
                if (cost >= least) return;
                least = cost;
                Array.Copy(tried, best, best.Length);
            }
        }

        /// <summary>What <see cref="row"/> costs at the very least, however its numbers stand: most rows need not be laid at all.</summary>
        float AtLeast()
        {
            float cost = Second * (there.Count - row.Count);
            foreach (int i in row)
            {
                if (cheapest[i] == float.MaxValue) return float.MaxValue;
                cost += cheapest[i];
            }

            return cost;
        }

        /// <summary>
        /// Beside the row that was laid (into <see cref="tried"/>): each number that is not in it takes the outermost place that is left for it between its neighbours, on no
        /// number that stands and never beside the little picture of another size. What that costs, and what those cost that find none.
        /// </summary>
        float Fill()
        {
            for (int i = 0; i < tried.Length; i++) tried[i] = -1;
            for (int j = 0; j < row.Count; j++) tried[row[j]] = places[j];
            float cost = 0;
            for (int j = 0; j < there.Count; j++)
            {
                int i = there[j], under = j - 1, over = j + 1, found = -1;
                if (tried[i] >= 0) continue;
                while (under >= 0 && tried[there[under]] < 0) under--;
                while (over < there.Count && tried[there[over]] < 0) over++;
                for (int k = 0; k < Places && found < 0; k++)
                {
                    int n = i * Places + k;
                    if (free[n] && costs[n] < Inward * k + ByIcon && Alone(boxes[n]) && (under < 0 || Follows(there[under], tried[there[under]], i, k)) &&
                        (over >= there.Count || Follows(i, k, there[over], tried[there[over]]))) found = k;
                }

                tried[i] = found;
                cost += found < 0 ? LeftOut : Second + costs[i * Places + found];
            }

            return cost;
        }

        /// <summary>No number that has its place lies there.</summary>
        bool Alone(Rect box)
        {
            foreach (int i in there)
                if (tried[i] >= 0 && boxes[i * Places + tried[i]].Overlaps(box)) return false;

            return true;
        }

        /// <summary>The best places for the numbers of <see cref="row"/> (in <see cref="places"/>) and what they cost; without a way for all of them the greatest number.</summary>
        float Lay(int reach)
        {
            int wide = 2 * reach + 1;
            for (int k = 0; k < Places; k++)
                for (int d = 0; d < wide; d++) sums[k * Widest + d] = d == reach && free[row[0] * Places + k] ? costs[row[0] * Places + k] : float.MaxValue;
            for (int j = 1; j < row.Count; j++)
            {
                for (int k = 0; k < Places; k++)
                    for (int d = 0; d < wide; d++)
                    {
                        int from = k - (d - reach), to = k * Widest + d;
                        sumsNext[to] = float.MaxValue;
                        if (from < 0 || from >= Places || !free[row[j] * Places + k] || !free[row[j - 1] * Places + from] || !Follows(row[j - 1], from, row[j], k)) continue;
                        float own = costs[row[j] * Places + k] + Slope * (d - reach) * (d - reach);
                        for (int e = 0; e < wide; e++)
                        {
                            float so = sums[from * Widest + e];
                            if (so == float.MaxValue) continue;
                            so += own + (j == 1 ? 0 : Bend * (d - e) * (d - e));
                            if (so >= sumsNext[to]) continue;
                            sumsNext[to] = so;
                            before[j * Places * Widest + to] = (sbyte)e;
                        }
                    }

                (sums, sumsNext) = (sumsNext, sums);
            }

            float least = float.MaxValue;
            int at1 = 0, turn = 0;
            for (int k = 0; k < Places; k++)
                for (int d = 0; d < wide; d++)
                    if (sums[k * Widest + d] < least)
                    {
                        least = sums[k * Widest + d];
                        at1 = k;
                        turn = d;
                    }

            if (least == float.MaxValue) return least;
            for (int j = row.Count - 1; j >= 0; j--)
            {
                places[j] = at1;
                if (j == 0) break;
                int e = before[j * Places * Widest + at1 * Widest + turn];
                at1 -= turn - reach;
                turn = e;
            }

            return Loose() ? least : float.MaxValue;
        }

        /// <summary>No two numbers of the row lie on one another, also of those that are not neighbours.</summary>
        bool Loose()
        {
            for (int a = 0; a < row.Count; a++)
                for (int b = a + 2; b < row.Count; b++)
                    if (boxes[row[a] * Places + places[a]].Overlaps(boxes[row[b] * Places + places[b]])) return false;

            return true;
        }

        /// <summary>
        /// One row (into <see cref="row"/> and <see cref="places"/>, from the greatest on) that leaves out whichever blades have no room, each for what that costs, and what the numbers
        /// in it cost. Two of them may be as far apart in it as every second or every third one, by how many are left out between them.
        /// </summary>
        float Past()
        {
            const int even = Widest / 2;
            int count = there.Count, last = -1;
            float least = float.MaxValue;
            for (int j = 0; j < count; j++)
                for (int k = 0; k < Places; k++)
                    for (int d = 0; d < Widest; d++)
                    {
                        int n = there[j] * Places + k, to = (j * Places + k) * Widest + d, turn = Math.Abs(d - even), from = k - (d - even);
                        past[to] = d == even && free[n] ? costs[n] + LeftOut * j : float.MaxValue;
                        after[to] = -1;
                        if (!free[n]) continue;
                        float own = costs[n] + Slope * turn * turn;
                        for (int i = j - 1; i >= 0 && from >= 0 && from < Places; i--)
                        {
                            if (turn > Reach[Math.Min(j - i, Reach.Length) - 1] || !free[there[i] * Places + from] || !Follows(there[i], from, there[j], k)) continue;
                            for (int e = 0; e < Widest; e++)
                            {
                                int one = (i * Places + from) * Widest + e;
                                if (past[one] == float.MaxValue) continue;
                                float so = past[one] + own + LeftOut * (j - i - 1) + (after[one] < 0 ? 0 : Bend * (d - e) * (d - e));
                                if (so >= past[to]) continue;
                                past[to] = so;
                                after[to] = (short)one;
                            }
                        }

                        if (past[to] == float.MaxValue || past[to] + LeftOut * (count - 1 - j) >= least) continue;
                        least = past[to] + LeftOut * (count - 1 - j);
                        last = to;
                    }

            row.Clear();
            for (int one = last; one >= 0; one = after[one])
            {
                places[row.Count] = one / Widest % Places;
                row.Add(there[one / Widest / Places]);
            }

            return row.Count >= Mathf.Min(Fewest, count) && Loose() ? least - LeftOut * (count - row.Count) : float.MaxValue;
        }

        /// <summary>Whether the number of one blade at a place can be followed in the row by that of the next one at another: they do not lie on one another, and go on the way the
        /// blades do.</summary>
        bool Follows(int a, int placeA, int b, int placeB)
        {
            int an = a * Places, bn = b * Places;
            if (boxes[an + placeA].Overlaps(boxes[bn + placeB]) || !drawn[an + placeB] || !drawn[bn + placeA]) return false;
            Vector2 goes = at[bn + placeB] - at[an + placeA];
            return Vector2.Dot(goes, at[bn + placeA] - at[an + placeA]) > 0 && Vector2.Dot(goes, at[bn + placeB] - at[an + placeB]) > 0;
        }

        /// <summary>A place on the rim of a blade: where it is on the screen and what a number takes there, whether the rim is drawn there and in the picture, and whether the
        /// number has room, under no icon and on no name.</summary>
        void Seen(GraphContext ctx, CameraRig rig, SpaceSight sight, SpaceLaw law, Mark mark, double size, float share, out Vector2 at, out Rect box, out bool drawn, out bool clear)
        {
            float unit = UiFactory.CanvasScale;
            Vector3 p = rig.Cam.WorldToScreenPoint(Place(law, size, share));
            at = p;
            box = ctx.Labels.Room(mark.Label, p);
            clear = false;
            drawn = p.z > 0 && box.xMin >= Edge * unit && box.xMax <= rig.Cam.pixelWidth - Edge * unit && box.yMin >= Foot * unit && box.yMax <= rig.Cam.pixelHeight - Head * unit &&
                    sight.Runs(rig.Cam.transform.position, size, share * (float)law.Ends);
            if (!drawn || !ctx.Labels.HasRoom(box, Ours)) return;
            foreach (Rect t in taken)
                if (t.Overlaps(box)) return;

            foreach (Vector2[] way in ways)
                if (On(way, box)) return;

            clear = !MatterBodiesLayer.Covers(box);
        }

        /// <summary>Whether a line on the screen runs through a room.</summary>
        static bool On(Vector2[] line, Rect room)
        {
            for (int i = 1; i < line.Length; i++)
                if (SpaceChain.Runs(line[i - 1], line[i], room.center, 0.5f * room.size)) return true;

            return false;
        }
    }
}
