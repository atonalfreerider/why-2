using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The words beside a cup seen from near, each at what it speaks of: whose it is and how deep it is over its crown, the kinds at their
    /// rows, what wears it at the worn place, what is kept at the crown, and the names of those who climb.
    /// </summary>
    sealed class ChainMoatSaid
    {
        /// <summary>How high the letters are (px of a screen 1080 high), and how many of them make a line, on a wide screen and on an upright one.</summary>
        const float Kinds = 20, Small = 17, Names = 18, Whose = 34, Depth = 22;

        const int Line = 34, LineTall = 28;

        const int MostNames = 4;

        /// <summary>
        /// Where the name of the one that climbs may stand if there is no room for it over its leaves: over its tip (0) or to its left (-1);
        /// how far up (px of a screen 1080 high); and what it costs to be there and not where it stands at rest.
        /// </summary>
        static readonly (int side, float up, float cost)[] Spots = { (-1, 34, 300), (0, 50, 360), (0, 78, 480), (-1, 64, 560), (0, 106, 760) };

        /// <summary>Another spot is taken only where so much less lies under the name, and is wanted for so many seconds; then the name goes out, and comes again over there.</summary>
        const float Freer = 380, Wait = 0.08f, Gone = 0.27f;

        /// <summary>What it costs not to go along at all.</summary>
        const float Stays = 1500;

        readonly LabelSpec[] names = new LabelSpec[MostNames], kinds = new LabelSpec[3];
        readonly LabelSpec wears, keeps, crowd, whose, depth;
        readonly LabelSpec[] right;
        readonly float[] high = new float[5], at = new float[5], moving = new float[MostNames], covered = new float[MostNames], aside = new float[MostNames];
        readonly int[] spot = new int[MostNames];
        readonly Rect[] laid = new Rect[MostNames];
        readonly bool[] bare = new bool[MostNames];
        readonly ChainNet.Node[] lead = new ChainNet.Node[MostNames];
        ChainMoatStage stage;
        bool upright, shown, dirty;

        /// <summary>What the words beside it cover, all together, and its name with the word under that (px from the lower left corner of the screen).</summary>
        public Rect Beside { get; private set; }
        public Rect Above => Rect.MinMaxRect(Mathf.Min(title.xMin, verdict.xMin), verdict.yMin, Mathf.Max(title.xMax, verdict.xMax), title.yMax);

        public ChainMoatSaid(object owner, GraphContext ctx)
        {
            LabelSpec Spec(float px, Color colour, TextAlignmentOptions side) => new LabelSpec
            {
                // an empty one would not be taken in
                Text = ".", Fixed = true, Hidden = true, OnTop = true, SizePx = px, Color = colour, Align = side, Candidates = false, Priority = 400
            };
            for (int k = 0; k < MostNames; k++)
            {
                int which = k;
                names[k] = Spec(Names, Color.Lerp(GraphStyle.Text, Color.white, 0.25f), TextAlignmentOptions.Center);
                names[k].OnClick = () => ChainMoat.Open(lead[which]);
            }

            for (int k = 0; k < 3; k++) kinds[k] = Spec(Kinds, Color.white, TextAlignmentOptions.Left);
            wears = Spec(Small, new Color(0.72f, 0.74f, 0.80f), TextAlignmentOptions.Left);
            keeps = Spec(Small, new Color(1f, 0.80f, 0.47f), TextAlignmentOptions.Left);
            crowd = Spec(Small, GraphStyle.Text, TextAlignmentOptions.Center);
            whose = Spec(Whose, Color.white, TextAlignmentOptions.Center);
            depth = Spec(Depth, Color.Lerp(GraphStyle.Text, Color.white, 0.25f), TextAlignmentOptions.Center);
            whose.Priority = depth.Priority = 440;
            right = new[] { keeps, wears, kinds[0], kinds[1], kinds[2] };
            List<LabelSpec> all = new List<LabelSpec>(right) { crowd, whose, depth };
            all.AddRange(names);
            ctx.Labels.Replace(owner, all);
        }

        /// <summary>Another one is told of.</summary>
        public void Of(ChainMoatStage of)
        {
            stage = of;
            dirty = true;
        }

        public void Hide(GraphContext ctx)
        {
            if (!shown) return;
            shown = false;
            foreach (LabelSpec s in right) s.Hidden = true;
            foreach (LabelSpec s in names) s.Hidden = true;
            crowd.Hidden = whose.Hidden = depth.Hidden = true;
            ctx.Labels.MarkDirty();
        }

        /// <summary>Words broken into lines of about the same length, none longer than so many letters if that can be.</summary>
        internal static string Broken(string text, int letters)
        {
            if (string.IsNullOrEmpty(text) || text.Length <= letters) return text;
            string[] words = text.Split(' ');
            for (int lines = Mathf.CeilToInt(text.Length / (float)letters); ; lines++)
            {
                // where so many lines do not take it all one more does, and then all are shorter
                string s = Broken(words, text.Length / (float)lines, letters, lines);
                if (Lines(s) <= lines || lines >= words.Length) return s;
            }
        }

        static string Broken(string[] words, float each, int letters, int lines)
        {
            StringBuilder s = new StringBuilder();
            int line = 0, gone = 0;
            foreach (string w in words)
            {
                // a word goes to the next line where that brings the end of this one nearer to its share
                if (line > 0 && (line + 1 + w.Length > letters || line + 0.5f * w.Length > each && gone + 1 < lines))
                {
                    s.Append('\n');
                    line = 0;
                    gone++;
                }
                else if (line > 0)
                {
                    s.Append(' ');
                    line++;
                }

                s.Append(w);
                line += w.Length;
            }

            return s.ToString();
        }

        /// <summary>The name of one of those who try as it stands over its leaves: in short lines, and with a sign if one can go there.</summary>
        static string Called(ChainMoatStage.Rival r, int named) => Broken(r.Name, !ChainRoot.Upright || named < 2 ? 14 : r.Name.Length > 18 ? 12 : 9) + (Leads(r) ? " \u203A" : "");

        static bool Leads(ChainMoatStage.Rival r) => r.Node != null && ChainMoat.Known(r.Node);

        /// <summary>About how broad that is, px of a screen 1080 high.</summary>
        internal static float Broad(ChainMoatStage.Rival r, int named)
        {
            int most = 0;
            foreach (string line in Called(r, named).Split('\n')) most = Mathf.Max(most, line.Length);
            return 0.5f * most * ChainLetters.Px(Names) * LabelSystem.UiScale * 1080 / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height));
        }

        static int Lines(string s)
        {
            int n = string.IsNullOrEmpty(s) ? 0 : 1;
            for (int i = 0; s != null && i < s.Length; i++) n += s[i] == '\n' ? 1 : 0;
            return n;
        }

        /// <summary>Half the height of the letters of a label.</summary>
        static float Half(LabelSpec s) => 0.62f * Lines(s.Text) * s.SizePx;

        /// <summary>
        /// What it keeps of what comes in and how that was counted, for what the work leaves and what is there before tax are two things;
        /// or null. Of a trade only whose books were read; of an old year the year.
        /// </summary>
        internal static string Keeps(ChainNet.Node n, ChainField.Moat m)
        {
            bool firm = n.kind == "company", others = !string.IsNullOrEmpty(m.keptBy);
            // where the count is of something larger, or another count says something else, it is left out
            if (firm && others) return null;
            // the tree counts what the work leaves; of a loss all that is gone
            if (n.usd > 0 && Math.Abs(n.kept) > 1e-9) return ChainWords.Kept(n, out _) + (n.kept < 0 ? "" : ChainWords.Many(n) ? " from their work" : " from its work");
            if (m.margin == null || m.margin.Length == 0 || !firm && !others) return null;
            float[] last = m.margin[m.margin.Length - 1];
            int year = (int)last[0], of = Mathf.RoundToInt(Mathf.Abs(100 * last[1]));
            string who = firm ? null : m.keptBy, count = m.keptIs == "work" ? firm ? " from its work" : " from the work" : m.keptIs == "tax" ? " before tax" : m.keptIs == "net" ? " after tax" : null;
            if (count == null && who != null && who.IndexOf(" after ", StringComparison.Ordinal) is int after && after > 0)
            {
                // "US maize after all costs, counting land rent and the farmer's own hours"
                count = Until(who.Substring(after), ",");
                who = who.Substring(0, after);
            }

            if (of == 0 || count == null) return null;
            if (who != null)
            {
                // what follows is a note
                who = Until(Until(who, " ("), ";");
                who = char.ToUpperInvariant(who[0]) + who.Substring(1) + (who.IndexOf(',') > 0 ? ", " : " ");
            }

            string does = last[1] < 0 ? firm ? "Loses" : "lost" : firm ? "Keeps" : "kept";
            return $"{who}{does} ${of} {(last[1] < 0 ? "on" : "of")} each $100{count}{(year < 2025 || !firm ? " in " + year : "")}";
        }

        static string Until(string text, string end)
        {
            int at = text.IndexOf(end, StringComparison.Ordinal);
            return at > 0 ? text.Substring(0, at) : text;
        }

        void Write(GraphContext ctx)
        {
            dirty = false;
            upright = ChainRoot.Upright;
            ChainField.Moat m = stage.Moat;
            int letters = upright ? LineTall : Line;
            foreach (LabelSpec s in right) s.Align = m.Any || !upright ? TextAlignmentOptions.Left : TextAlignmentOptions.Center;
            void Set(LabelSpec s, string text, float px)
            {
                s.SizePx = ChainLetters.Px(px);
                ctx.Labels.SetText(s, "");
                ctx.Labels.SetText(s, text ?? "");
            }

            for (int k = 0; k < 3; k++)
            {
                bool there = m.Any && k < m.kinds.Length;
                kinds[k].Color = there ? ChainMoatWords.Ink(m.kinds[k]) : Color.white;
                Set(kinds[k], there ? Broken(ChainMoatWords.Kind(m.kinds[k]), letters) : m.Any || k > 0 ? "" : ChainMoatWords.Anyone, Kinds);
            }

            if (!m.Any) kinds[0].Color = ChainMoatWords.Ink(null);
            letters = !upright ? Line + 2 : m.Any ? LineTall - 1 : 40;
            Set(wears, Broken(ChainMoatWords.Wears(m), letters), Small);
            Set(keeps, Broken(Keeps(stage.Node, m), letters), Small);
            Set(whose, stage.Node.Said.Length < 25 ? stage.Node.Said : ChainWords.Title(stage.Node), Whose);
            Set(depth, ChainMoatWords.Depth(m), Depth);
            string all = stage.Named == 0 ? ChainMoatStage.Nobody(m) : null;
            Set(crowd, Broken(all, upright ? 14 : 22), Small);
            for (int k = 0; k < MostNames; k++)
            {
                ChainMoatStage.Rival r = k < stage.Named ? stage.Rivals[k] : null;
                lead[k] = r != null && Leads(r) ? r.Node : null;
                spot[k] = 0;
                moving[k] = covered[k] = 0;
                Set(names[k], r == null ? "" : Called(r, stage.Named), Names);
            }
        }

        public void Tick(GraphContext ctx, CameraRig rig, float scale)
        {
            if (stage == null || stage.Moat == null) return;
            if (dirty || upright != ChainRoot.Upright) Write(ctx);
            shown = true;
            bool on = stage.Open > 0.75f;
            ChainField.Moat m = stage.Moat;
            MoatForm f = stage.Form;
            ChainGpu g = ChainGpu.Now;
            int i = stage.Node.Index;
            float z = stage.Zoom, unit = stage.Unit, line = 1.22f * ChainLetters.Px(Small), reach = stage.Middle / unit * z, heads = 0;
            Vector3 rim = m.Any ? f.Rim : g.At[i], above = new Vector3(stage.Crowned(g.At[i]).x, rim.y, rim.z);
            Vector2 mid = stage.See(rim), top = stage.See(above);
            Outline(g.At[i], g.Reach[i], g.Tall[i]);
            int climbs = -1;
            for (int k = 0; k < stage.Named; k++)
            {
                Lie(k, reach);
                if (!bare[k]) heads = Mathf.Max(heads, laid[k].yMax - mid.y);
                if (m.Any && stage.Rivals[k].Got > 0.015f) climbs = k;
            }

            // beside many like it there is no room for words on a screen held upright: there they stand under its name
            bool column = !m.Any && upright;
            float words = 0;
            for (int k = 0; k < 5; k++)
            {
                high[k] = Lines(right[k].Text) * 1.24f * right[k].SizePx;
                if (column && high[k] > 0) words += high[k] + 0.3f * line;
            }

            // ---- whose it is and how deep, over its highest leaf; over the names of the many where there are many
            float under = Mathf.Max((stage.Head + stage.Free) * z, m.Any ? 0 : heads + 12) + words + 0.62f * depth.SizePx, name = under + 0.62f * (depth.SizePx + whose.SizePx) + 9;
            Put(ctx, depth, on, above, new Vector2(0, under));
            Put(ctx, whose, on, above, new Vector2(0, name));
            verdict = new Rect(top.x - 0.5f * depth.Width, top.y + under - 0.62f * depth.SizePx, depth.Width, 1.24f * depth.SizePx);
            title = new Rect(top.x - 0.5f * whose.Width, top.y + name - 0.62f * whose.SizePx, whose.Width, 1.24f * whose.SizePx);

            // ---- the names of those who try, over their leaves
            if (climbs >= 0) Climber(ctx, climbs, on);
            else fast = -1;
            for (int k = 0; k < MostNames; k++)
            {
                if (k == climbs) continue;
                if (!on || k >= stage.Named) Put(ctx, names[k], false, Vector3.zero, Vector2.zero);
                else Rests(ctx, k, climbs);
            }

            // ---- what is kept, what wears it, and each kind
            if (column)
            {
                float low = verdict.yMin - 0.1f * line;
                for (int j = 0; j < 5; j++)
                {
                    int k = Column[j];
                    if (high[k] <= 0) continue;
                    side[k] = top.x;
                    at[k] = low - 0.3f * line - 0.5f * high[k];
                    low = at[k] - 0.5f * high[k];
                }
            }
            else if (m.Any) Stack(mid, f, z, line, Mathf.Max(46, (stage.Crowned(g.At[i]).y - rim.y) / unit * z));
            else
            {
                float low = mid.y + 40, end = mid.x + Row() + 48;
                for (int k = 0; k < 5; k++)
                {
                    if (high[k] <= 0) continue;
                    side[k] = end;
                    at[k] = low - 0.5f * high[k];
                    low -= high[k] + 0.55f * line;
                }
            }

            Vector2 from = new Vector2(1e4f, 1e4f), to = -from;
            for (int k = 0; k < 5; k++)
            {
                Put(ctx, right[k], on && high[k] > 0, rim, new Vector2(side[k], at[k]) - mid);
                if (high[k] <= 0) continue;
                from = Vector2.Min(from, new Vector2(side[k] - (column ? 0.5f * right[k].Width : 0), at[k] - 0.5f * high[k]));
                to = Vector2.Max(to, new Vector2(side[k] + (column ? 0.5f : 1) * right[k].Width, at[k] + 0.5f * high[k]));
            }

            Beside = Rect.MinMaxRect(from.x, from.y, to.x, to.y);
            Vector3 none = m.Any ? f.Rim - Vector3.up * f.Deep : g.Foot[i];
            Put(ctx, crowd, on && crowd.Text.Length > 0, none, new Vector2(-(m.Any ? f.Wide / unit : g.Reach[i] / unit) * z - (upright ? 90 : 170), 0));
        }

        /// <summary>In one column the kind comes first, then what it means, then what is kept.</summary>
        static readonly int[] Column = { 2, 3, 4, 1, 0 };

        /// <summary>Where its name and the word for its depth stand, and where each line of words begins (px from the lower left corner of the screen).</summary>
        Rect title, verdict;
        readonly float[] side = new float[5];

        /// <summary>
        /// At the right of a cup, from the crown down: what is kept, what wears it at the rim, and each kind at its rows. None lies on
        /// another, on the word over the crown or under leaves that hang down there; where the crown leaves no room beside it what is kept
        /// comes last.
        /// </summary>
        void Stack(Vector2 mid, in MoatForm f, float z, float line, float crown)
        {
            float unit = stage.Unit, wide = Screen.width / LabelSystem.UiScale, left = Lip(f) + (upright ? 10 : 24), deep = f.Rows * f.Row / unit * z, before = float.PositiveInfinity;
            float above = left;
            bool last = false;
            if (high[0] > 0)
            {
                at[0] = mid.y + crown;
                side[0] = Mathf.Max(left, Brim(at[0] - 0.5f * high[0], at[0] + 0.5f * high[0]) + (upright ? 12 : 22));
                for (int o = 0; o < 2; o++)
                {
                    Rect over = o == 0 ? title : verdict;
                    if (side[0] < over.xMax + Beyond && side[0] + keeps.Width > over.xMin && at[0] - 0.5f * high[0] < over.yMax + Over) at[0] = Mathf.Min(at[0], over.yMin - Over - 0.5f * high[0]);
                }

                last = side[0] + keeps.Width > wide - 6;
                if (!last)
                {
                    // a step of a few pixels between them would look like a mistake
                    float broad = 0;
                    for (int k = 1; k < 5; k++) broad = high[k] > 0 ? Mathf.Max(broad, right[k].Width) : broad;
                    if (side[0] < left + 40 && side[0] + broad < wide - 6) left = side[0];
                    above = side[0];
                    before = at[0] - 0.5f * high[0] - 0.55f * line;
                }
            }

            for (int k = 1; k < 6; k++)
            {
                int n = k < 5 ? k : 0;
                if (high[n] <= 0 || n == 0 && !last) continue;
                float y = before - 0.5f * high[n];
                if (n == 1) y = Mathf.Min(y, mid.y + 0.5f * (line - high[1]));
                else if (n > 1)
                {
                    (float from, float to) = MoatForm.Band(n - 2, Mathf.Min(3, stage.Moat.kinds.Length), f.Rows);
                    y = Mathf.Min(y, mid.y - deep + 0.5f * (from + to) * f.Row / unit * z);
                }

                // under leaves that hang down there; and only if they hang too low beside them
                float low = 0, x = left;
                while (low < 60 && Brim(y - low - 0.5f * high[n], y - low + 0.5f * high[n]) > left - 4) low += 4;
                if (low < 60) y -= low;
                else
                {
                    x = Mathf.Max(left, Brim(y - 0.5f * high[n], y + 0.5f * high[n]) + (upright ? 8 : 18));
                    // in one line with what stands over it, where only a little is missing
                    if (x < above && x > above - 40) x = above;
                    x = Mathf.Min(x, Mathf.Max(left, wide - 6 - right[n].Width));
                }

                side[n] = above = x;
                at[n] = y;
                before = y - 0.5f * high[n] - 0.55f * line;
            }
        }

        /// <summary>How far to the right the scales at its rim reach as one sees them (px from the left edge of the screen).</summary>
        float Lip(in MoatForm f)
        {
            float x = 0;
            for (int k = -2; k <= 2; k++) x = Mathf.Max(x, stage.See(f.Place(f.Rows, 0.2f * k, 0.35f * f.Row)).x);
            return x;
        }

        /// <summary>How far to the right the last of the many stands (px).</summary>
        float Row()
        {
            float most = 0;
            foreach (ChainMoatStage.Rival r in stage.Rivals) most = Mathf.Max(most, stage.See(r.Rest).x);
            return most - stage.See(ChainGpu.Now.At[stage.Node.Index]).x;
        }

        /// <summary>
        /// The left edge of the cup as it is seen, from its foot to its rim; and of each layer of the crown over it how far its leaves
        /// reach to the left and to the right, and where it begins (px from the lower left corner of the screen).
        /// </summary>
        readonly Vector2[] wall = new Vector2[Front + 5];
        readonly Vector3[] layer = new Vector3[20];
        Vector2[] leaves = new Vector2[0];
        Vector4 seen;
        float thick;

        /// <summary>So many places of that edge are on the wall; the others go round the back of the rim, which is seen over the front of it.</summary>
        const int Front = 10;

        void Outline(Vector3 at, float broad, float tall)
        {
            MoatForm f = stage.Form;
            for (int k = 0; k < wall.Length; k++)
            {
                float part = Mathf.Min(1, k / (Front - 1f)), turn = Mathf.PI * (1 - 0.5f * Mathf.Max(0, k - Front + 1) / (wall.Length - Front));
                wall[k] = stage.See(f.Foot + f.Up * (part * f.Deep + (k < Front ? 0 : 0.4f * f.Row)) + (f.Right * Mathf.Cos(turn) + f.Away * Mathf.Sin(turn)) * (1.02f * f.Wall(part) + 0.4f * f.Row));
            }

            // each leaf where it is seen, again whenever that changes
            int n = stage.Crown.Count;
            Vector2 middle = stage.See(stage.Crowned(at)), side = stage.See(stage.Crowned(at + new Vector3(broad, tall, 0)));
            Vector4 now = new Vector4(middle.x, middle.y, side.x + 1e4f * stage.Node.Index, side.y);
            if ((now - seen).sqrMagnitude < 0.05f) return;
            seen = now;
            if (leaves.Length < n) leaves = new Vector2[n];
            float low = float.PositiveInfinity, top = float.NegativeInfinity, leaf = 1.4f * stage.Small * ChainGpu.Now.Leaf[stage.Node.Index] / stage.Unit * stage.Zoom;
            for (int j = 0; j < n; j++)
            {
                Vector3 p = stage.Crown.Leaf(j);
                leaves[j] = stage.See(stage.Crowned(at + new Vector3(p.x * broad, p.y * tall, p.z * broad)));
                low = Mathf.Min(low, leaves[j].y);
                top = Mathf.Max(top, leaves[j].y);
            }

            // it is held at its middle: half of it reaches further than that, and hangs lower
            float step = Mathf.Max(1e-2f, (top - low) / layer.Length);
            for (int l = 0; l < layer.Length; l++) layer[l] = new Vector3(1e4f, -1e4f, n == 0 ? -1e4f : low + l * step - 0.7f * leaf);
            for (int j = 0; j < n; j++)
            {
                ref Vector3 l = ref layer[Mathf.Clamp((int)((leaves[j].y - low) / step), 0, layer.Length - 1)];
                l.x = Mathf.Min(l.x, leaves[j].x - leaf);
                l.y = Mathf.Max(l.y, leaves[j].x + leaf);
            }

            thick = step + 1.4f * leaf;
        }

        /// <summary>How far to the left the cup and what stands in it reach between two heights.</summary>
        float Edge(float from, float to)
        {
            float x = 1e4f;
            foreach (Vector3 l in layer)
            {
                if (l.z < to && l.z + thick > from) x = Mathf.Min(x, l.x);
            }

            for (int k = 1; k < wall.Length; k++)
            {
                Vector2 a = wall[k - 1], b = wall[k];
                if (b.y < from || a.y > to) continue;
                float high = Mathf.Max(1e-3f, b.y - a.y);
                x = Mathf.Min(x, Mathf.Min(Mathf.Lerp(a.x, b.x, (from - a.y) / high), Mathf.Lerp(a.x, b.x, (to - a.y) / high)));
            }

            return x;
        }

        /// <summary>And how far its leaves reach to the right.</summary>
        float Brim(float from, float to)
        {
            float x = -1e4f;
            foreach (Vector3 l in layer)
            {
                if (l.z < to && l.z + thick > from) x = Mathf.Max(x, l.y);
            }

            return x;
        }

        /// <summary>Two names need so much room between them, or the one that comes later is not written (px).</summary>
        const float Beyond = 10, Over = 9;

        static Rect Grown(Rect r, float x, float down, float up) => new Rect(r.x - x, r.y - down, r.width + 2 * x, r.height + down + up);

        /// <summary>The leaves of one of those who try.</summary>
        Rect Leaves(int k)
        {
            float z = stage.Zoom * (stage.Moat.Any ? 1 : 0.74f);
            Vector2 tip = stage.See(stage.Rivals[k].Tip);
            // where there are many the lower ones sit further down its stem
            float low = 20 + 4.4f * Mathf.Max(0, stage.Rivals[k].Leaves - 4);
            return new Rect(tip.x - 38 * z, tip.y - low * z, 76 * z, (low + 36) * z);
        }

        /// <summary>
        /// Where a name stands at rest: over its leaves, clear of the wall or of the crown in the middle, a little aside of a name that
        /// passes, over the ones before it where those leave no room. One of many lines finds none there: it is seen when its turn to climb
        /// comes.
        /// </summary>
        void Lie(int k, float reach)
        {
            Vector2 tip = stage.See(stage.Rivals[k].Rest);
            float z = stage.Zoom, half = 0.5f * names[k].Width, tall = Half(names[k]), y = tip.y + 50 * z;
            bare[k] = false;
            for (int n = 0; ; n++)
            {
                float x = tip.x;
                if (stage.Moat.Any)
                {
                    // never so far aside that it is over another one
                    float room = Edge(y, y + 2 * tall) - 8;
                    bool Beside(Rect o) => o.yMax + Over > y && o.yMin - Over < y + 2 * tall;
                    for (int j = 0; j < k; j++)
                    {
                        if (!bare[j] && Beside(laid[j])) room = Mathf.Min(room, laid[j].xMin - Beyond - 1);
                    }

                    if (fast >= 0 && fast != k && spot[fast] <= Spots.Length && climber.center.x > x && Beside(climber)) room = Mathf.Min(room, climber.xMin - Beyond - 1);
                    x = Mathf.Max(Mathf.Min(x, room - half), 12 + half, x - 0.5f * half);
                }
                else
                {
                    float middle = stage.See(ChainGpu.Now.At[stage.Node.Index]).x;
                    x = middle + Mathf.Sign(x - middle) * Mathf.Max(Mathf.Abs(x - middle), reach + 8 + half);
                }

                laid[k] = new Rect(x - half, y, 2 * half, 2 * tall);
                float up = 0;
                for (int j = 0; j < k; j++)
                {
                    if (!bare[j] && Common(laid[k], Grown(laid[j], Beyond, Over - 1, Over - 1)) > 0) up = Mathf.Max(up, laid[j].yMax + Over - y);
                }

                if (up <= 0) return;
                bare[k] = n == 3 || stage.Moat.Any && Lines(names[k].Text) > 2;
                if (bare[k]) return;
                y += up;
            }
        }

        /// <summary>Whether a name is there, and what it covers (px from the lower left corner of the screen).</summary>
        public bool Stands(int k, out Rect r)
        {
            r = k == fast && spot[k] <= Spots.Length ? climber : laid[k];
            return shown && !names[k].Hidden;
        }

        /// <summary>A name at rest. While the leaves or the name of another one pass it, it is not there.</summary>
        void Rests(GraphContext ctx, int k, int climbs)
        {
            ChainMoatStage.Rival r = stage.Rivals[k];
            // it goes out before the other name is there, however fast that one falls
            Rect name = Grown(climber, Beyond, Over + Mathf.Clamp(-0.24f * speed, 0, 90), Over + Mathf.Clamp(0.24f * speed, 0, 90));
            bool under = climbs >= 0 && (Common(laid[k], Leaves(climbs)) > 0 || !names[climbs].Hidden && Common(laid[k], name) > 0);
            covered[k] = under ? 0.3f : covered[k] - GraphTime.Delta;
            // it has come back to where it stands at rest
            if (spot[k] != 0) (spot[k], covered[k]) = (0, spot[k] > Spots.Length ? 0 : 0.2f);
            moving[k] = 0;
            Vector2 off = laid[k].center - stage.See(r.Rest);
            aside[k] = names[k].Hidden ? off.x : Mathf.Lerp(off.x, aside[k], Mathf.Exp(-GraphTime.Delta / 0.08f));
            Put(ctx, names[k], !bare[k] && r.Dip < 24 && covered[k] <= 0, r.Rest, new Vector2(aside[k], off.y));
        }

        /// <summary>The name of the one that climbs goes along with its tip, on the side where least lies under it.</summary>
        void Climber(GraphContext ctx, int k, bool on)
        {
            ChainMoatStage.Rival r = stage.Rivals[k];
            LabelSpec s = names[k];
            float z = stage.Zoom, unit = stage.Unit, half = 0.5f * s.Width, tall = Half(s);
            // it does not sway with its leaves; where its stem is bent it stands over the bow, and over the rim away from the words in the middle
            float bow = Mathf.Clamp01((r.Top.y - r.Tip.y) / (24 * unit)), aside = stage.Enters ? half : 0;
            Vector3 at = Vector3.Lerp(Vector3.Lerp(r.Rest, r.Tip, ((r.Tip - r.Rest).magnitude / unit - 5) / 18), r.Top, bow);
            Vector2 tip = stage.See(at), own = laid[k].center - stage.See(r.Rest);

            Vector2 Off(int p)
            {
                if (p == 0) return new Vector2(Mathf.Lerp(own.x, -aside, bow), own.y - 38 * bow * z);
                (int side, float up, _) = Spots[p - 1];
                return side == 0 ? new Vector2(-aside * bow, (up - 38 * bow) * z + tall) : new Vector2(-half - 16 * z, up * z + tall);
            }

            Rect Lies(int p) => p > Spots.Length ? laid[k] : new Rect(tip.x + Off(p).x - half, tip.y + Off(p).y - tall, 2 * half, 2 * tall);

            // it goes out before it lies on something, not when it does
            Vector2 pace = fast == k ? (tip - last) / Mathf.Max(1e-3f, GraphTime.Delta) : Vector2.zero;
            goes = fast == k ? Vector2.Lerp(goes, pace, 1 - Mathf.Exp(-GraphTime.Delta / 0.12f)) : Vector2.zero;
            Vector2 soon = 0.25f * Vector2.ClampMagnitude(goes, 320);

            int best = 0;
            float least = float.PositiveInfinity, now = float.PositiveInfinity;
            for (int p = 0; p <= Spots.Length + 1; p++)
            {
                // where nothing is free along its way it stays where it was: its stem leads from there
                float cost = (p == 0 ? 0 : p > Spots.Length ? bare[k] ? 1e6f : Stays : Spots[p - 1].cost) * z * z, under = Cost(Lies(p), k);
                if (p <= Spots.Length)
                {
                    Rect then = Lies(p);
                    then.position += soon;
                    under = Mathf.Max(under, Cost(then, k));
                }

                cost += under;
                if (p == spot[k]) now = cost;
                if (cost >= least) continue;
                least = cost;
                best = p;
            }

            moving[k] = best != spot[k] && now - least > Freer * z * z || moving[k] > Wait ? moving[k] + GraphTime.Delta : 0;
            if (moving[k] > Gone) (spot[k], moving[k]) = (best, 0);
            bool stays = spot[k] > Spots.Length;
            climber = Lies(spot[k]);
            // the name of one that stays runs into no other, however fast its leaves go up
            speed = fast == k && !stays ? Mathf.Lerp(speed, pace.y, 0.4f) : 0;
            (fast, last) = (k, tip);
            covered[k] = 0;
            // where it slips its name goes out, and is there again where it began
            Put(ctx, s, on && r.Dip < 24 && moving[k] <= Wait && (stays || r.Peel <= 0), stays ? r.Rest : at, stays ? laid[k].center - stage.See(r.Rest) : Off(spot[k]));
        }

        /// <summary>Where the name of the one that climbs is, how fast that one goes up, and how fast it goes at all, even (px a second); where its tip was.</summary>
        Rect climber;
        float speed;
        Vector2 goes, last;
        int fast = -1;

        /// <summary>What lies under it: leaves and names of the others, the place over their heads, where it would be taken for theirs, the words over the crown, the cup and what stands in it, the edge of the screen (px squared).</summary>
        float Cost(Rect r, int k)
        {
            float z = stage.Zoom, cost = r.xMin < 12 ? 1e5f : 0;
            for (int j = 0; j < stage.Named; j++)
            {
                if (j == k) continue;
                cost += 2.5f * Common(r, Leaves(j));
                if (!bare[j]) cost += 0.6f * Common(r, Grown(laid[j], Beyond, Over, Over));
                Vector2 head = stage.See(stage.Rivals[j].Rest);
                cost += 3 * Common(r, new Rect(head.x - 30 * z, head.y + 36 * z, 60 * z, 100 * z));
            }

            float words = Common(r, Grown(verdict, Beyond, Over, Over)) + Common(r, Grown(title, Beyond, Over, Over));
            // a name that only touches them is not written
            if (words > 0) cost += 1200 * z * z + 6 * words;
            return cost + 4 * r.height * Mathf.Clamp(r.xMax + 18 * z - Edge(r.yMin, r.yMax), 0, r.width);
        }

        static float Common(Rect a, Rect b)
        {
            float w = Mathf.Min(a.xMax, b.xMax) - Mathf.Max(a.xMin, b.xMin), h = Mathf.Min(a.yMax, b.yMax) - Mathf.Max(a.yMin, b.yMin);
            return w > 0 && h > 0 ? w * h : 0;
        }

        static void Put(GraphContext ctx, LabelSpec s, bool show, Vector3 place, Vector2 off)
        {
            if (s.Hidden == show)
            {
                s.Hidden = !show;
                ctx.Labels.MarkDirty();
            }

            if (!show) return;
            Vector3 world = ChainRoot.ToWorld(place);
            if ((world - s.Data).sqrMagnitude < 1e-12f && (off - s.PixelOffset).sqrMagnitude < 0.02f) return;
            s.Data = world;
            s.PixelOffset = off;
            ctx.Labels.MarkDirty();
        }
    }
}
