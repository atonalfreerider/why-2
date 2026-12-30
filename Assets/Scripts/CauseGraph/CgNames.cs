using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Why.Laws;
using Why.UI;

namespace Why.CauseGraph
{
    /// <summary>
    /// The names and equations at the bodies (order S42). Few names, the right ones for what is shown (<see cref="Choose"/>), each beside its
    /// stone and on nothing: neither on another name, nor on a stone, a head or a panel (<see cref="Lay"/>). The great laws of the shut graph,
    /// and any law pointed at or chosen, have their equation in white over the name (<see cref="CgNameEquations"/>).
    /// </summary>
    public sealed class CgNames : ICgPart
    {
        /// <summary>The names of the clock that stay while the graph rises out of it; at the stair only the first, the others would lie under its stones.</summary>
        static readonly string[] kept = { "Big Bang", "Life begins", "The present" };

        // names of any part of the graph may stand: a part owns its own group
        static readonly Func<LabelSpec, bool> silent = s => !(s.Owner is ICgPart) && !(s.Owner is ICgOwnNames)
            && !(CgState.Blend < 0.25f && Array.IndexOf(kept, s.Text) >= 0 || CgState.Blend < 0.75f && s.Text == kept[0]);

        static readonly Color PlayerInk = new Color(1f, 1f, 1f), LawInk = new Color(0.90f, 0.92f, 0.96f), DriveInk = new Color(0.78f, 0.81f, 0.88f),
            CauseInk = new Color(0.66f, 0.70f, 0.78f), GoldInk = new Color(1f, 0.72f, 0.28f), PlateInk = new Color(0.015f, 0.018f, 0.028f, 0.92f);

        /// <summary>At the stair no two named stones stand nearer than this (px at 1080p), and so many are named.</summary>
        const float StairApart = 60;

        const int StairNames = 10;

        /// <summary>A letter of an equation (px at 1080p): as large and as small as it may be, and how wide the whole may be.</summary>
        const float EmLarge = 20, EmSmall = 15, EquationWide = 260;

        sealed class Entry
        {
            public int node;
            public float priority;
            public bool must, plate;
            public LabelSpec spec;
            public Law law;          // with an equation
            public int place = -1;   // where it stood last, tried first
            public Color ink;
            public CgNameEquations.One equation;
            public bool eqPlaced;
        }

        CgLayer graph;
        readonly List<Entry> entries = new List<Entry>(64);
        readonly List<LabelSpec> specs = new List<LabelSpec>(64);
        readonly List<(LabelSpec spec, Rect letters, float em)> shown = new List<(LabelSpec, Rect, float)>(128);
        readonly HashSet<LabelSpec> standing = new HashSet<LabelSpec>();
        CgNameEquations equations;
        Vector4[] stones;
        int stoneCount;
        Rect[] taken = new Rect[256];
        int takenCount;
        int stage = -1, mask = -1, hot = -2, chosen = -2, when = -1;
        int camera = -1, width, height, version = -1, settle;
        bool quietBook;

        public void Build(CgLayer of)
        {
            graph = of;
            entries.Clear();
            stage = mask = -1;
            hot = chosen = -2;
            camera = version = -1;
            stones = new Vector4[of.Book.nodes.Length];
            equations = new CgNameEquations(of.transform);
        }

        public void Tick(CgLayer of, CameraRig rig, float seconds, bool on)
        {
            Silence(of, on && CgState.Blend > 0.05f);
            int now = !on || CgState.Blend < 0.35f ? 0 : CgState.Blend < 0.75f ? 1 : 2;
            int open = 0;
            for (int g = 0; g < CgState.Asked.Length; g++) if (CgState.Asked[g]) open |= 1 << g;
            int at = now == 0 ? -1 : CgState.Hot, picked = now == 0 ? -1 : CgState.Chosen;
            if (now != stage || open != mask || at != hot || picked != chosen || CgState.When != when || quietBook != (LawDesk.Book == null))
            {
                (stage, mask, hot, chosen, when, quietBook) = (now, open, at, picked, CgState.When, LawDesk.Book == null);
                Choose();
            }

            if (entries.Count == 0) return;
            if (rig.Version != camera || CgPlaces.Moved || Screen.width != width || Screen.height != height || CgState.Version != version)
            {
                (camera, width, height, version) = (rig.Version, Screen.width, Screen.height, CgState.Version);
                settle = 4;
            }

            // (a few frames more: the names are measured and placed a frame after they are asked for, and what takes room may come a frame late)
            if (settle > 0)
            {
                settle--;
                Lay(rig);
            }

            Shade();
        }

        /// <summary>The clock's own names are silent under the graph. Said again every frame, for others silence for themselves; given back only if it is still ours.</summary>
        static void Silence(CgLayer graph, bool quiet)
        {
            if (quiet == (LabelSystem.Silenced == silent)) return;
            if (quiet) LabelSystem.Silenced = silent;
            else LabelSystem.Silenced = null;
            graph.Root.Labels.MarkDirty();
        }

        public void Drop()
        {
            if (LabelSystem.Silenced == silent) LabelSystem.Silenced = null;
            if (graph != null && graph.Root != null) graph.Root.Labels.Clear(this);
            equations?.Drop();
            entries.Clear();
        }

        // ------------------------------------------------------------------ which names stand

        /// <summary>What is shown has changed: the set of names, made anew.</summary>
        void Choose()
        {
            entries.Clear();
            equations.HideAll();
            CgBook b = graph.Book;
            var have = new HashSet<int>();

            Entry Add(int node, float size, float priority, Color ink, bool must = false, bool equation = false, bool plate = false)
            {
                if (node < 0 || !have.Add(node)) return null;
                CgNode n = b.nodes[node];
                // (a stream writes its name and those of the proposals in it where it ends)
                if (CgStreams.Names && (n.Kind == CgKind.Good || n.Kind == CgKind.Proposal)) return null;
                var e = new Entry { node = node, priority = priority, must = must, plate = plate, ink = ink };
                e.spec = new LabelSpec
                {
                    Text = LawUi.Rich(n.name), Fixed = true, Data = CgPlaces.At[node], SizePx = size, Color = ink, Priority = 30 + priority,
                    Hidden = true, Plate = plate ? PlateInk : default, OnTop = true
                };
                if (equation && n.IsLaw) e.law = LawDesk.Book?.Of(n.id);
                entries.Add(e);
                return e;
            }

            if (stage == 1) Stair(b, Add);
            else if (stage == 2)
            {
                if (hot >= 0 && hot != chosen)
                {
                    CgNode h = b.nodes[hot];
                    Add(hot, 20, 100, PlayerInk, true, true, true);
                    if (chosen < 0) Neighbours(b, h, Add);
                }

                if (chosen >= 0) Way(b, b.nodes[chosen], Add);
                else if (hot < 0) Open(b, Add);
            }

            entries.Sort((x, y) => y.priority.CompareTo(x.priority));
            specs.Clear();
            foreach (Entry e in entries) specs.Add(e.spec);
            graph.Root.Labels.Replace(this, specs);
            camera = -1;
        }

        delegate Entry Adds(int node, float size, float priority, Color ink, bool must = false, bool equation = false, bool plate = false);

        static List<CgNode> Sorted(CgBook b, Func<CgNode, bool> which, Comparison<CgNode> by)
        {
            var list = new List<CgNode>();
            foreach (CgNode n in b.nodes) if (which(n)) list.Add(n);
            list.Sort((x, y) =>
            {
                int c = by(x, y);
                return c != 0 ? c : x.Index.CompareTo(y.Index);
            });
            return list;
        }

        static int ByCount(CgNode x, CgNode y) => y.count.CompareTo(x.count);

        static void Stair(CgBook b, Adds add)
        {
            List<CgNode> laws = Sorted(b, n => n.IsLaw, ByCount);
            for (int i = 0; i < laws.Count && i < 60; i++) add(laws[i].Index, 14, 60 - i, LawInk);
        }

        /// <summary>The names while nothing is pointed at or chosen: by what is open.</summary>
        void Open(CgBook b, Adds add)
        {
            int names = b.GroupOf("names"), streams = b.GroupOf("streams"), players = 0;
            var open = new List<string>(4);
            for (int g = 0; g < b.groups.Length; g++)
                if (CgState.Asked[g] && g != names && g != streams) open.Add(b.groups[g].id);
            bool byName = names >= 0 && CgState.Asked[names], flows = streams >= 0 && CgState.Asked[streams];

            foreach (CgNode n in b.nodes)
                if (n.Kind == CgKind.Player && (open.Count != 1 || n.id == open[0]))
                {
                    add(n.Index, 18, 95, PlayerInk, true);
                    players++;
                }

            List<CgNode> laws = Sorted(b, n => n.IsLaw, ByCount);
            if (open.Count == 0 && !byName && !flows)
            {
                // the laws that carry most: three of each colour first, then the largest of the rest, fourteen names with the players
                var most = new List<CgNode>();
                var of = new int[3];
                foreach (CgNode n in laws)
                    if (of[Mathf.Clamp(n.tier, 0, 2)] < 3)
                    {
                        of[Mathf.Clamp(n.tier, 0, 2)]++;
                        most.Add(n);
                    }

                foreach (CgNode n in laws)
                {
                    if (most.Count >= 14 - players) break;
                    if (!most.Contains(n)) most.Add(n);
                }

                most.Sort(ByCount);
                for (int i = 0; i < most.Count; i++) add(most[i].Index, Mathf.Lerp(17, 14, i / (float)Mathf.Max(1, most.Count - 1)), 80 - i, LawInk, false, i < 6);
                return;
            }

            foreach (CgNode n in Sorted(b, n => n.Kind == CgKind.Drive && open.Contains(n.level), (x, y) => y.size.CompareTo(x.size))) add(n.Index, 15, 70, DriveInk);

            if (open.Count == 1)
            {
                string id = open[0];
                foreach (CgNode n in Sorted(b, n => n.Kind == CgKind.Outcome && n.level == id, ByCount)) add(n.Index, 15, 60, LawInk);
                List<CgNode> causes = Sorted(b, n => n.Kind == CgKind.Cause && n.level == id, (x, y) =>
                    x.strength != y.strength ? y.strength.CompareTo(x.strength) : Grade(y).CompareTo(Grade(x)));
                for (int i = 0; i < causes.Count && i < 12; i++) add(causes[i].Index, 14, 40 - i, CauseInk);
                for (int i = 0; i < laws.Count && i < 3; i++) add(laws[i].Index, 14, 30 - i, LawInk);
            }

            if (byName)
                foreach ((string level, int many) in new[] { ("firm", 12), ("state", 8) })
                {
                    int w = CgState.When;
                    List<CgNode> who = Sorted(b, n => n.Kind == CgKind.Named && n.level == level && n.when.Length > 0, (x, y) => Of(y, w).CompareTo(Of(x, w)));
                    for (int i = 0; i < who.Count && i < many; i++) add(who[i].Index, 14, 55 - i, LawInk);
                    who.Sort((x, y) => Growth(x, w).CompareTo(Growth(y, w)));
                    for (int i = 0; i < who.Count && i < 2; i++)
                        if (Growth(who[i], w) < 0) add(who[i].Index, 14, 57, CauseInk);
                }

            if (flows)
            {
                foreach (CgNode n in b.nodes)
                    if (n.Kind == CgKind.Proposal) add(n.Index, 15, 75, GoldInk);
                foreach (CgNode n in Sorted(b, n => n.Kind == CgKind.Good, (x, y) => y.room.CompareTo(x.room))) add(n.Index, 14, 50, LawInk);
            }
        }

        static float Of(CgNode n, int when) => n.sizes.Length > 0 ? n.sizes[Mathf.Min(when, n.sizes.Length - 1)] : n.size;

        static float Growth(CgNode n, int when) => n.when[Mathf.Min(when, n.when.Length - 1)].growth;

        static int Grade(CgNode n) => n.grade == "well" ? 2 : n.grade == "part" ? 1 : 0;

        /// <summary>Up to twelve of the nearest of those it is linked to.</summary>
        static void Neighbours(CgBook b, CgNode h, Adds add)
        {
            var near = new List<(float far, int node)>();
            foreach (int[] links in new[] { h.Below, h.Above, h.Beside })
                foreach (int k in links)
                {
                    int o = b.links[k].A == h.Index ? b.links[k].B : b.links[k].A;
                    if (CgPlaces.Radius[o] > 0.001f) near.Add(((CgPlaces.At[o] - CgPlaces.At[h.Index]).sqrMagnitude, o));
                }

            near.Sort((x, y) => x.far != y.far ? x.far.CompareTo(y.far) : x.node.CompareTo(y.node));
            int n = 0;
            foreach ((float _, int node) in near)
            {
                if (n >= 12) break;
                if (add(node, 14, 60 - n, Ink(b.nodes[node])) != null) n++;
            }
        }

        /// <summary>A chosen body: its name, and of what it stands on and what rests right on it the sixteen that carry most.</summary>
        static void Way(CgBook b, CgNode c, Adds add)
        {
            add(c.Index, 20, 99, PlayerInk, true, true, true);
            var right = new List<CgNode>();
            foreach (int k in c.Below) right.Add(b.nodes[b.links[k].A]);
            foreach (int k in c.Above) right.Add(b.nodes[b.links[k].B]);
            right.Sort((x, y) => x.count != y.count ? y.count.CompareTo(x.count) : x.Index.CompareTo(y.Index));
            int n = 0;
            foreach (CgNode o in right)
            {
                if (n >= 16) break;
                // (what is in a shut group is not there)
                if (o.Group >= 0 && !CgState.Asked[o.Group]) continue;
                if (add(o.Index, 14, 60 - n, Ink(o)) != null) n++;
            }
        }

        static Color Ink(CgNode n) => n.Kind == CgKind.Player ? PlayerInk : n.Kind == CgKind.Cause ? CauseInk : n.Kind == CgKind.Drive ? DriveInk
            : n.Kind == CgKind.Proposal ? GoldInk : LawInk;

        // ------------------------------------------------------------------ where they stand

        /// <summary>The names follow their stones: each beside it, at the first of a few places where it lies on nothing, or not at all.</summary>
        void Lay(CameraRig rig)
        {
            LabelSystem labels = graph.Root.Labels;
            var map = new ScreenMap(rig.Cam);
            float k = LabelSystem.UiScale, w = rig.Cam.pixelWidth, h = rig.Cam.pixelHeight;

            // all that is seen of the graph: bodies and heads, as discs on the screen
            stoneCount = 0;
            CgBook b = graph.Book;
            for (int i = 0; i < b.nodes.Length; i++)
            {
                float r = CgPlaces.Radius[i];
                if (r <= 0.001f || CgHeads.Half(i) > 0 || graph.Draw.Dim(i) < 0.3f) continue;
                Vector3 p = map.Point(CgPlaces.At[i]);
                if (p.z <= 0) continue;
                float disc = r * rig.PixelsPerUnit(CgPlaces.At[i]);
                if (disc < 4.5f * k) continue;
                stones[stoneCount++] = new Vector4(p.x, p.y, disc, i);
            }

            // names of others that stand (the clock's at the stair) keep their room
            takenCount = 0;
            Look(labels);
            foreach ((LabelSpec spec, Rect letters, float _) in shown)
                if (spec.Owner != (object)this) Take(letters);
            for (int i = 0; i < b.nodes.Length; i++)
            {
                float head = CgHeads.Half(i);
                Vector3 p = head > 0 ? map.Point(CgPlaces.At[i]) : default;
                if (head <= 0 || p.z <= 0) continue;
                float tall = head * rig.PixelsPerUnit(CgPlaces.At[i]);
                float broad = CgHeads.Broad(i) * tall;
                Take(new Rect(p.x - broad, p.y - tall, 2 * broad, 2 * tall));
            }

            lineCount = 0;

            float middle = 0.5f * w;
            int named = 0;
            foreach (Entry e in entries)
            {
                LabelSpec s = e.spec;
                s.Data = CgPlaces.At[e.node];
                float radius = CgPlaces.Radius[e.node], head = CgHeads.Half(e.node);
                if (head > 0) radius = head;
                Vector3 p = map.Point(CgPlaces.At[e.node]);
                bool stands = radius > 0.001f && p.z > 0 && s.Width > 0 && p.x > 0 && p.x < w && p.y > 0 && p.y < h;
                if (s.Width <= 0) settle = Mathf.Max(settle, 2);
                float disc = stands ? radius * rig.PixelsPerUnit(CgPlaces.At[e.node]) : 0;
                // (a head is narrower than it is tall)
                float aside = head > 0 ? CgHeads.Broad(e.node) * disc : disc;
                if (stands && stage == 1)
                {
                    stands = named < StairNames;
                    for (int i = 0; stands && i < named; i++) stands = ((Vector2)p - marked[i]).sqrMagnitude >= StairApart * k * StairApart * k;
                }

                float wide = s.Width * k, high = 1.15f * s.SizePx * k, wideEq = 0, highEq = 0;
                if (e.law?.formula != null)
                {
                    LawFormula f = e.law.formula;
                    float em = Mathf.Min(EmLarge, EquationWide * LawFormula.Letter / Mathf.Max(1, f.w));
                    if (em >= EmSmall) (wideEq, highEq) = (f.w * em * k / LawFormula.Letter, f.h * em * k / LawFormula.Letter);
                }

                Rect name = default, eq = default;
                TextAlignmentOptions align = TextAlignmentOptions.Left;
                bool found = false;
                // first with its equation; without it if there is no room for both; the few that must stand may at last lie on small stones
                // (a plate covers what is under it: a law pointed at or chosen keeps its equation before it keeps clear of stones)
                for (int pass = 0; stands && !found && pass < 4; pass++)
                {
                    bool with = highEq > 0 && pass < 2, small = (pass & 1) == 1;
                    if (pass < 2 && highEq <= 0 || small && !e.must) continue;
                    float least = !small ? 0 : (e.plate ? 30f : 12f) * k;
                    for (int c = -1; c < Places && !found; c++)
                    {
                        int place = c < 0 ? e.place : c;
                        if (place < 0 || c >= 0 && c == e.place) continue;
                        Try(place, p, disc, aside, middle, wide, high, with ? wideEq : 0, with ? highEq : 0, k, out name, out eq, out align);
                        if (!Free(name, w, h, k, e.node, least) || with && !Free(eq, w, h, k, e.node, least)) continue;
                        if (place >= NearPlaces && !LineFree(p, name)) continue;
                        found = true;
                        e.place = place;
                    }
                }

                s.Hidden = !found;
                if (!found)
                {
                    e.place = -1;
                    e.eqPlaced = false;
                    continue;
                }

                bool led = e.place >= NearPlaces;
                s.Led = led;
                if (led) TakeLine(p, name);
                if (stage == 1) marked[named] = p;
                named++;
                Take(name);
                s.Align = align;
                float anchor = align == TextAlignmentOptions.Left ? name.xMin : align == TextAlignmentOptions.Right ? name.xMax : name.center.x;
                s.PixelOffset = new Vector2(anchor - p.x, name.center.y - p.y) / k;
                if (eq.height > 0)
                {
                    Take(eq);
                    e.equation ??= equations.Take(e.law);
                    e.equation?.Place(CgPlaces.At[e.node], new Rect(eq.x - p.x, eq.y - p.y, eq.width, eq.height), k);
                }

                e.eqPlaced = eq.height > 0 && e.equation != null;
            }

            labels.MarkDirty();
        }

        /// <summary>Which names the label system shows now.</summary>
        void Look(LabelSystem labels)
        {
            shown.Clear();
            standing.Clear();
            labels.Shown(shown);
            foreach ((LabelSpec spec, Rect _, float _) in shown) standing.Add(spec);
        }

        /// <summary>The first eight places stand by the stone; the rest farther off, with a line back to it.</summary>
        const int Places = 28, NearPlaces = 8;

        /// <summary>
        /// The places a name may take, the best first: beside its stone, outward from the middle of the picture; a little higher or lower; the
        /// other side; over and under it; and farther out.
        /// </summary>
        static void Try(int place, Vector3 p, float disc, float aside, float middle, float wide, float high, float wideEq, float highEq, float k,
            out Rect name, out Rect eq, out TextAlignmentOptions align)
        {
            float side = p.x >= middle ? 1 : -1, gap = aside + 8 * k, over = disc + 8 * k, y = p.y, block = high + (highEq > 0 ? highEq + 3 * k : 0), x;
            align = TextAlignmentOptions.Left;
            switch (place)
            {
                case 0: break;
                case 1: y += Mathf.Max(0.7f * disc, block); break;
                case 2: y -= Mathf.Max(0.7f * disc, block); break;
                case 3: side = -side; break;
                case 4: side = 0; y = p.y + over + 0.5f * high; break;
                case 5: side = 0; y = p.y - over - block + 0.5f * high; break;
                case 6: gap += 34 * k; break;
                case 7: side = -side; gap += 34 * k; break;
                case int c when c >= 20:
                    // over and under, far off: the way for a long name on a narrow screen
                    int step = (c - 20) / 2;
                    side = 0;
                    float lift = over + (step == 0 ? 60 : step == 1 ? 130 : step == 2 ? 220 : 320) * k;
                    y = c % 2 == 0 ? p.y + lift + 0.5f * high : p.y - lift - block + 0.5f * high;
                    break;
                default:
                    // farther off: two rings of six, the own side first, level, above and below
                    int far = place - NearPlaces, ring = far / 6, spot = far % 6;
                    if (spot >= 3) side = -side;
                    gap += (ring == 0 ? 70 : 150) * k;
                    y += (spot % 3 == 1 ? 1 : spot % 3 == 2 ? -1 : 0) * (ring == 0 ? 56 : 96) * k;
                    break;
            }

            if (side == 0) align = TextAlignmentOptions.Center;
            else if (side < 0) align = TextAlignmentOptions.Right;
            // (a centred name may slide along to stay on the screen: middle is half its width)
            float widest = Mathf.Max(wide, wideEq), centre = Mathf.Clamp(p.x, 0.5f * widest + 11 * k, Mathf.Max(0.5f * widest + 11 * k, 2 * middle - 0.5f * widest - 11 * k));
            x = side > 0 ? p.x + gap : side < 0 ? p.x - gap - wide : centre - 0.5f * wide;
            name = new Rect(x, y - 0.5f * high, wide, high);
            eq = default;
            if (highEq <= 0) return;
            float ex = side > 0 ? x : side < 0 ? p.x - gap - wideEq : centre - 0.5f * wideEq;
            eq = new Rect(ex, name.yMax + 3 * k, wideEq, highEq);
        }

        bool Free(Rect r, float w, float h, float k, int own, float leastStone)
        {
            float edge = 10 * k;
            if (r.xMin < edge || r.yMin < edge || r.xMax > w - edge || r.yMax > h - edge) return false;
            if (graph.Root.Labels.UnderHud(r)) return false;
            float pad = 6 * k;
            for (int i = 0; i < takenCount; i++)
            {
                Rect t = taken[i];
                if (r.xMin < t.xMax + pad && t.xMin < r.xMax + pad && r.yMin < t.yMax + pad && t.yMin < r.yMax + pad) return false;
            }

            for (int i = 0; i < stoneCount; i++)
            {
                Vector4 s = stones[i];
                if ((int)s.w == own || s.z < leastStone) continue;
                float dx = s.x - Mathf.Clamp(s.x, r.xMin, r.xMax), dy = s.y - Mathf.Clamp(s.y, r.yMin, r.yMax), reach = 0.9f * s.z;
                if (dx * dx + dy * dy < reach * reach) return false;
            }

            return true;
        }

        /// <summary>Whether the line from a stone to its far-off name crosses no other name, head or line.</summary>
        bool LineFree(Vector3 p, Rect name)
        {
            Vector2 a = p, b = End(p, name);
            for (int i = 1; i < 12; i++)
            {
                Vector2 q = Vector2.Lerp(a, b, i / 12f);
                for (int t = 0; t < takenCount; t++)
                    if (taken[t].Contains(q)) return false;
            }

            for (int i = 0; i < lineCount; i++)
            {
                Vector4 l = lines[i];
                Vector2 c = new Vector2(l.x, l.y), d = new Vector2(l.z, l.w);
                if (Side(a, b, c) * Side(a, b, d) < 0 && Side(c, d, a) * Side(c, d, b) < 0) return false;
            }

            return true;
        }

        static Vector2 End(Vector3 p, Rect name) => new Vector2(Mathf.Clamp(p.x, name.xMin, name.xMax), Mathf.Clamp(p.y, name.yMin, name.yMax));

        static float Side(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);

        /// <summary>No later name lies on such a line, and no later line crosses it.</summary>
        void TakeLine(Vector3 p, Rect name)
        {
            Vector2 a = p, b = End(p, name);
            if (lineCount < lines.Length) lines[lineCount++] = new Vector4(a.x, a.y, b.x, b.y);
            for (int i = 2; i < 12; i++)
            {
                Vector2 q = Vector2.Lerp(a, b, i / 12f);
                Take(new Rect(q.x - 1, q.y - 1, 2, 2));
            }
        }

        readonly Vector4[] lines = new Vector4[64];
        int lineCount;

        void Take(Rect r)
        {
            if (takenCount == taken.Length) Array.Resize(ref taken, 2 * taken.Length);
            taken[takenCount++] = r;
        }

        readonly Vector2[] marked = new Vector2[StairNames];

        /// <summary>The light of a name and of its equation is the light of its body: what steps back takes them along.</summary>
        void Shade()
        {
            Look(graph.Root.Labels);
            foreach (Entry e in entries)
            {
                float a = Mathf.Lerp(0.12f, 1, graph.Draw.Dim(e.node)) * (1 - CgPlaces.Fallen[e.node] * 0.7f);
                Color c = e.ink;
                c.a *= a;
                e.spec.Color = c;
                if (e.equation == null) continue;
                // it stands with its name, not without it
                e.equation.Want = e.eqPlaced && standing.Contains(e.spec);
                e.equation.Shine(a);
            }
        }
    }
}
