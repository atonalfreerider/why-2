using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The words beside a moat seen from near, each at what it speaks of: whose it is and how deep it is over its crown; at the right, each
    /// with a line to the rings it speaks of, what keeps others out and what wears that; what is kept, at the crown; and the names of those
    /// who try, over their own small crowns. On a screen held upright there is no room beside the rings: there the words stand under them.
    /// </summary>
    sealed class ChainMoatSaid
    {
        /// <summary>How high the letters are (px of a screen 1080 high), and how many of them make a line, on a wide screen and on an upright one.</summary>
        const float Kinds = 20, Small = 17, Names = 18, Whose = 34, Depth = 22;

        const int Line = 34, LineTall = 28;

        const int MostNames = 4;

        /// <summary>So many lines lead from the words to the rings: one for each kind, and one to where they are worn.</summary>
        const int Spokes = 4;

        readonly LabelSpec[] names = new LabelSpec[MostNames], kinds = new LabelSpec[3];
        readonly LabelSpec wears, keeps, crowd, whose, depth;
        readonly LabelSpec[] right;
        readonly float[] high = new float[5], at = new float[5];
        readonly Rect[] laid = new Rect[MostNames];
        readonly ChainNet.Node[] lead = new ChainNet.Node[MostNames];
        readonly Mesh hairs = new Mesh { name = "Lines to the rings" };
        readonly MeshRenderer hair;
        readonly Vector3[] corners = new Vector3[4 * Spokes];
        readonly Vector4[] ends = new Vector4[4 * Spokes];
        readonly Vector2[] which = new Vector2[4 * Spokes];
        ChainMoatStage stage;
        bool upright, shown, dirty;

        /// <summary>A short screen held upright has room for one line over the rings: whose it is and how deep stand on it side by side.</summary>
        bool single;

        static bool Single(ChainField.Moat m) => m.Any && ChainMoatStage.Squat;

        /// <summary>What the words beside it cover, all together, and its name with the word under that (px from the lower left corner of the screen).</summary>
        public Rect Beside { get; private set; }
        public Rect Above => Rect.MinMaxRect(Mathf.Min(title.xMin, verdict.xMin), verdict.yMin, Mathf.Max(title.xMax, verdict.xMax), title.yMax);

        public ChainMoatSaid(object owner, GraphContext ctx, Func<string, Mesh, Material, MeshRenderer> add)
        {
            int[] index = new int[6 * Spokes];
            for (int k = 0; k < Spokes; k++)
            {
                for (int c = 0; c < 6; c++) index[6 * k + c] = 4 * k + (c < 3 ? c : 6 - c);
            }

            hairs.MarkDynamic();
            hairs.SetVertices(corners);
            hairs.SetUVs(0, ends);
            hairs.SetUVs(1, which);
            hairs.SetIndices(index, MeshTopology.Triangles, 0, false);
            hairs.bounds = ChainGpu.Stage;
            hair = add("MoatLines", hairs, new Material(Shader.Find("Why/ChMoatHair")) { name = "Lines to the rings", renderQueue = 3950 });
            hair.enabled = false;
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
            hair.enabled = false;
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

        /// <summary>The name of one of those who try as it stands over its crown: in short lines, and with a sign if one can go there.</summary>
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
                Set(kinds[k], there ? Broken(ChainMoatWords.Kind(m.kinds[k], m.id), letters) : m.Any || k > 0 ? "" : ChainMoatWords.Anyone, Kinds);
            }

            if (!m.Any) kinds[0].Color = ChainMoatWords.Ink(null);
            letters = !upright ? Line + 2 : m.Any ? LineTall - 1 : 40;
            Set(wears, Broken(ChainMoatWords.Wears(m), letters), Small);
            Set(keeps, Broken(Keeps(stage.Node, m), letters), Small);
            string name = stage.Node.Said.Length < 25 ? stage.Node.Said : ChainWords.Title(stage.Node), deep = ChainMoatWords.Depth(m);
            single = Single(m);
            // the longer the name the smaller, so that both stay within the margins
            Set(whose, single ? $"{name}  <size={100 * Depth / Whose:0}%><color=#{UiFactory.Hex(depth.Color)}>{deep}</color></size>" : name, single && name.Length > 14 ? 0.82f * Whose : Whose);
            Set(depth, single ? "" : deep, Depth);
            string all = stage.Named == 0 ? ChainMoatStage.Nobody(m) : null;
            Set(crowd, Broken(all, upright ? 14 : 22), Small);
            for (int k = 0; k < MostNames; k++)
            {
                ChainMoatStage.Rival r = k < stage.Named ? stage.Rivals[k] : null;
                lead[k] = r != null && Leads(r) ? r.Node : null;
                Set(names[k], r == null ? "" : Called(r, stage.Named), Names);
            }
        }

        public void Tick(GraphContext ctx, CameraRig rig, float scale)
        {
            if (stage == null || stage.Moat == null) return;
            if (dirty || upright != ChainRoot.Upright || single != Single(stage.Moat)) Write(ctx);
            shown = true;
            bool on = stage.Open > 0.75f;
            ChainField.Moat m = stage.Moat;
            MoatRings.Shape ring = stage.Ring;
            ChainGpu g = ChainGpu.Now;
            int i = stage.Node.Index;
            float z = stage.Zoom, unit = stage.Unit, line = 1.22f * ChainLetters.Px(Small), reach = stage.Middle / unit * z, heads = 0;
            Vector3 centre = stage.Centre, above = new Vector3(g.At[i].x, centre.y, centre.z);
            Vector2 mid = stage.See(centre), top = stage.See(above);

            // ---- the names of those who try, each over its own crown; where two would lie on each other the later goes up
            for (int k = 0; k < MostNames; k++)
            {
                if (k >= stage.Named)
                {
                    Put(ctx, names[k], false, Vector3.zero, Vector2.zero);
                    continue;
                }

                Lie(k, reach, mid);
                ChainMoatStage.Rival r = stage.Rivals[k];
                heads = Mathf.Max(heads, laid[k].yMax - mid.y);
                Put(ctx, names[k], on && r.Dip < 24, r.Rest, laid[k].center - stage.See(r.Rest));
            }

            // where there is no room beside what is in the middle the words stand under one another
            bool column = upright;
            float words = 0;
            for (int k = 0; k < 5; k++)
            {
                high[k] = Lines(right[k].Text) * 1.24f * right[k].SizePx;
                if (column && !m.Any && high[k] > 0) words += high[k] + 0.3f * line;
            }

            // ---- whose it is and how deep, over its crown and its rings; over the names of the many where there are many
            float over = Mathf.Max((stage.Head + stage.Free) * z, m.Any ? 0 : heads + 12) + words, under = over + 0.62f * depth.SizePx,
                name = single ? over + 0.62f * whose.SizePx - 14 : under + 0.62f * (depth.SizePx + whose.SizePx) + 18;
            Put(ctx, depth, on && !single, above, new Vector2(0, under));
            Put(ctx, whose, on, above, new Vector2(0, name));
            verdict = new Rect(top.x - 0.5f * depth.Width, top.y + under - 0.62f * depth.SizePx, depth.Width, 1.24f * depth.SizePx);
            title = new Rect(top.x - 0.5f * whose.Width, top.y + name - 0.62f * whose.SizePx, whose.Width, 1.24f * whose.SizePx);
            if (single) verdict = title;

            // ---- what is kept, what wears it, and each kind
            int all = MoatRings.Rings(ring.Years);
            Array.Clear(which, 0, which.Length);
            if (column)
            {
                // under the front of the outermost ring; without rings under the word for that
                float low = m.Any ? stage.See(MoatRings.Place(ring, all - 1, -0.5f * Mathf.PI)).y - 0.6f * line : verdict.yMin - 0.1f * line;
                for (int j = 0; j < 5; j++)
                {
                    int k = Column[j];
                    if (high[k] <= 0) continue;
                    // beside the stem, so that none of it lies on the wood
                    side[k] = m.Any ? mid.x + 58 * z : top.x;
                    at[k] = low - 0.3f * line - 0.5f * high[k];
                    low = at[k] - 0.5f * high[k];
                }
            }
            else if (m.Any) AtRight(ring, line, mid, on);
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
                Put(ctx, right[k], on && high[k] > 0, centre, new Vector2(side[k], at[k]) - mid);
                if (high[k] <= 0) continue;
                bool middled = column && !m.Any;
                from = Vector2.Min(from, new Vector2(side[k] - (middled ? 0.5f * right[k].Width : 0), at[k] - 0.5f * high[k]));
                to = Vector2.Max(to, new Vector2(side[k] + (middled ? 0.5f : 1) * right[k].Width, at[k] + 0.5f * high[k]));
            }

            Beside = Rect.MinMaxRect(from.x, from.y, to.x, to.y);
            Vector3 none = m.Any ? MoatRings.Place(ring, all - 1, Mathf.PI) : g.Foot[i];
            Put(ctx, crowd, on && crowd.Text.Length > 0, none, new Vector2(-(m.Any ? 0 : g.Reach[i] / unit) * z - (upright ? 90 : 170), 0));

            hair.enabled = on && m.Any && !column;
            if (!hair.enabled) return;
            hairs.SetVertices(corners);
            hairs.SetUVs(0, ends);
            hairs.SetUVs(1, which);
        }

        /// <summary>
        /// At the right of the rings, from the crown down: what is kept; each kind, level with its rings and with a line to them; and what
        /// wears it, with a line to where panels are gone. None lies on another.
        /// </summary>
        void AtRight(in MoatRings.Shape ring, float line, Vector2 mid, bool on)
        {
            int all = MoatRings.Rings(ring.Years);
            float scale = LabelSystem.UiScale, x = mid.x, before = float.PositiveInfinity;
            for (int k = -2; k <= 2; k++) x = Mathf.Max(x, stage.See(MoatRings.Place(ring, all - 1, 0.18f * k)).x);
            x += 40;
            // from the top down: what is kept, the kinds from the middle outwards, what wears it
            for (int j = 0; j < 5; j++)
            {
                int k = j == 0 ? 0 : j < 4 ? j + 1 : 1;
                if (high[k] <= 0) continue;
                float wish = mid.y + stage.Head * stage.Zoom * 0.7f, turn = 0, of = 0;
                if (k >= 2)
                {
                    (int from, int to) = MoatRings.Band(k - 2, ring.Kinds, ring.Years);
                    if (to <= from) (from, to) = (0, all);
                    (of, turn) = (0.5f * (from + to - 1), k == 2 ? 0.55f : k == 3 ? 0.12f : -0.20f);
                    wish = stage.See(MoatRings.Place(ring, of, turn)).y;
                }
                else if (k == 1)
                {
                    (of, turn) = (all - 1, ring.Side);
                    wish = stage.See(MoatRings.Place(ring, of, turn)).y;
                }

                side[k] = x;
                at[k] = Mathf.Min(wish, before - 0.5f * high[k]);
                before = at[k] - 0.5f * high[k] - 0.7f * line;
                if (k == 0 || !on) continue;
                int n = k == 1 ? 3 : k - 2;
                Vector3 place = MoatRings.Place(ring, of, turn, ring.Thick);
                Vector2 off = scale * (new Vector2(x - 9, at[k]) - stage.See(place));
                for (int c = 0; c < 4; c++)
                {
                    corners[4 * n + c] = place;
                    ends[4 * n + c] = new Vector4(0, 0, off.x, off.y);
                    which[4 * n + c] = new Vector2(c, 1.6f);
                }
            }
        }

        /// <summary>In one column the kind comes first, then what it means, then what is kept.</summary>
        static readonly int[] Column = { 2, 3, 4, 1, 0 };

        /// <summary>Where its name and the word for its depth stand, and where each line of words begins (px from the lower left corner of the screen).</summary>
        Rect title, verdict;
        readonly float[] side = new float[5];

        /// <summary>How far to the right the last of the many stands (px).</summary>
        float Row()
        {
            float most = 0;
            foreach (ChainMoatStage.Rival r in stage.Rivals) most = Mathf.Max(most, stage.See(r.Rest).x);
            return most - stage.See(ChainGpu.Now.At[stage.Node.Index]).x;
        }

        /// <summary>Where the name of one of those who try stands: over its crown, clear of the names before it; beside many, clear of what is in the middle.</summary>
        void Lie(int k, float reach, Vector2 mid)
        {
            ChainMoatStage.Rival r = stage.Rivals[k];
            Vector2 tip = stage.See(r.Rest);
            float z = stage.Zoom, half = 0.5f * names[k].Width, tall = Half(names[k]), y = stage.Moat.Any ? Mathf.Max(tip.y + 30 * z, stage.See(stage.Crest(r)).y + 14) : tip.y + 50 * z, x = tip.x;
            if (!stage.Moat.Any)
            {
                float middle = stage.See(ChainGpu.Now.At[stage.Node.Index]).x;
                x = middle + Mathf.Sign(x - middle) * Mathf.Max(Mathf.Abs(x - middle), reach + 8 + half);
            }

            if (stage.Moat.Any && !ChainRoot.Upright) x = stage.Beside(x, half, y - 6, y + 2 * tall + 6);
            x = Mathf.Max(x, 12 + half);
            for (int n = 0; n < 4; n++)
            {
                laid[k] = new Rect(x - half, y, 2 * half, 2 * tall);
                float up = 0;
                for (int j = 0; j < k; j++)
                {
                    Rect o = laid[j];
                    if (laid[k].xMin < o.xMax + Beyond && laid[k].xMax > o.xMin - Beyond && laid[k].yMin < o.yMax + Over && laid[k].yMax > o.yMin - Over) up = Mathf.Max(up, o.yMax + Over - y);
                }

                if (up <= 0) return;
                y += up;
            }
        }

        /// <summary>Two names need so much room between them (px).</summary>
        const float Beyond = 10, Over = 9;

        /// <summary>Whether a name is there, and what it covers (px from the lower left corner of the screen).</summary>
        public bool Stands(int k, out Rect r)
        {
            r = laid[k];
            return shown && !names[k].Hidden && !FrontierShots.Bared;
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
