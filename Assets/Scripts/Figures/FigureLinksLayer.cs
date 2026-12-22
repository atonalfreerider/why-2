using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using Why.Director;
using Why.Humans.Bands;
using Why.Humans.Lives;

namespace Why.Figures
{
    /// <summary>
    /// Who shaped whom. While a famous life is pointed at or followed, threads come to it from the lives that shaped it, each
    /// from the moment it did, and go on to the lives it shaped, with a pulse that runs forward in time; the lives at the other
    /// ends stand out with their names, and one can be pointed at next. Where the tour lights several figures, the threads
    /// between them show. Otherwise nothing is drawn. A click on a famous name, wherever it stands, follows that life
    /// (<see cref="FigureTracker"/>), but in a headset, which has no room for the card that goes with it.
    /// </summary>
    public sealed class FigureLinksLayer : GraphLayer
    {
        public const string SharedKey = "figures.list";

        const int Samples = 40, MostNames = 12;

        /// <summary>
        /// The pointer rests on a life this long before its threads come, they come and go in this time, and stay this long after
        /// it left (time to reach a life at their other end).
        /// </summary>
        const float RestSeconds = 0.12f, FadeSeconds = 0.25f, StaySeconds = 1.6f;

        /// <summary>A name that comes up under a pointer nearer than this to where it chose the subject is not chosen (px at 1080p).</summary>
        const float MovedPx = 8f;

        /// <summary>How far a thread arches over the streams (data height), and how far one between lives of the same years bows (world units along time).</summary>
        const float Arch = 0.05f, Bow = 0.12f;

        const float WidthPx = 1.5f, PulsesPerSecond = 0.4f;
        const float NamePriority = 380f, NameSize = 14f, NameGap = 22f, NameStep = 17f;

        /// <summary>Room for the mark of the role between a thread's end and the name after it (px at 1080p).</summary>
        const float MarkRoom = 14f;

        static readonly Color32 Thread = new Color32(196, 218, 255, 255);

        /// <summary>After the lifelines, whose famous lives it links.</summary>
        public override int Order => 50;

        public override IEnumerable<string> RequiredTexts => new[] { FigureData.Path };

        readonly Dictionary<string, Figure> byKey = new Dictionary<string, Figure>(StringComparer.Ordinal);
        readonly Dictionary<Figure, FamousLife> lives = new Dictionary<Figure, FamousLife>();
        readonly List<Figure> figures = new List<Figure>(), lit = new List<Figure>();
        readonly List<(Figure from, Figure to)> threads = new List<(Figure, Figure)>();
        readonly List<int> called = new List<int>();

        /// <summary>A name for each linked life beside its threads (the HUD looks up a label's anchor once, so each has its own).</summary>
        readonly Dictionary<Figure, LabelSpec> names = new Dictionary<Figure, LabelSpec>();

        /// <summary>The lives named beside their threads now, and for the marks of their roles where along the life that is.</summary>
        readonly List<Figure> named = new List<Figure>();

        readonly List<(LabelSpec name, int life, float along)> places = new List<(LabelSpec, int, float)>();

        readonly List<LinePoint> points = new List<LinePoint>(Samples + 1);
        readonly LineMeshBuilder lines = new LineMeshBuilder(1024);

        /// <summary>
        /// A followed life, those linked to it and their threads, or the threads of the tour, which the names on the graph keep
        /// clear of (every so manieth point of them).
        /// </summary>
        readonly List<(Vector3 a, Vector3 b)> crossings = new List<(Vector3, Vector3)>();

        const int CrossingStep = 4;

        /// <summary>How strong the threads of a followed life are beside its own line.</summary>
        const float Followed = 0.55f;

        FigurePaths paths;
        FamousLives drawn;
        StreamNames streamNames;
        FigureTracker tracker;
        Material material;
        MeshRenderer threadRenderer;
        MeshFilter filter;

        /// <summary>
        /// What the threads belong to now: a figure, or the tour's lit ones (their hash; 0 none); and the figure the pointer chose
        /// last, and the one it rests on.
        /// </summary>
        Figure subject, chosen, resting;
        int litHash, warp;
        float restingSince, leftAt, alpha;
        Vector2 chosenAt;

        public override void Prepare(GraphContext ctx)
        {
            List<Figure> all = FigureData.Parse(ctx.Text(FigureData.Path));
            ctx.Share(SharedKey, all);
            paths = ctx.Shared<FigurePaths>(FigurePaths.SharedKey);
            drawn = ctx.Shared<FamousLives>(FamousLives.DrawnKey);
            List<FamousLife> famous = ctx.Shared<List<FamousLife>>(FamousLives.SharedKey);
            if (paths == null || drawn == null || famous == null) return;
            Dictionary<string, FamousLife> byId = famous.ToDictionary(l => l.Id);
            foreach (Figure f in all)
            {
                if (!byId.TryGetValue(f.id, out FamousLife life)) continue;
                byKey[f.AnchorKey] = f;
                lives[f] = life;
                figures.Add(f);
                if (!Xr.XrSession.Active) life.Label.OnClick = () => Follow(f);
                if (f.Influencers.Count + f.Influenced.Count == 0) continue;
                names[f] = new LabelSpec
                {
                    Text = life.Label.Text, Priority = NamePriority, SizePx = NameSize, Color = Color.white, Hidden = true, Undimmed = true,
                    Plate = new Color(0.008f, 0.016f, 0.05f, 0.7f), Fallbacks = new Vector2[4], AnchorKey = life.Label.AnchorKey, Ids = life.Label.Ids,
                    OnClick = life.Label.OnClick
                };
                ctx.Labels?.Add(names[f]);
            }
        }

        void Follow(Figure f)
        {
            if (tracker != null) tracker.Follow(f);
        }

        public override void Upload(GraphContext ctx)
        {
            if (figures.Count == 0) return;
            streamNames = ctx.Shared<StreamNames>(StreamNames.SharedKey);
            // placed in the world here: a shader reckons the years within a life too roughly for a smooth line
            material = GraphMaterials.Raw(GraphMaterials.Line(Color.white, 1f, GraphMaterials.QueueHumans + 6, true, 0f, 1f));
            material.SetFloat("_FlowFreq", 1f);
            material.SetFloat("_FlowSpeed", FlowClock.SeamlessRate(PulsesPerSecond));
            threadRenderer = AddMesh("InfluenceThreads", null, material);
            threadRenderer.enabled = false;
            filter = threadRenderer.GetComponent<MeshFilter>();
        }

        void OnDestroy()
        {
            if (filter != null) Destroy(filter.sharedMesh);
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (material == null) return;
            GraphRoot root = GraphRoot.Instance;
            if (tracker == null && root != null) tracker = root.Modules.OfType<FigureTracker>().FirstOrDefault();
            Figure next = null;
            int hash = 0;
            if (root != null && root.CurrentPreset != null && StreamViews.Presence(root.CurrentPreset.Id) > 0.5f && GraphWarp.Current.Unroll > 0.5f)
            {
                if (root.TourActive) hash = LookForLit();
                else next = Pointed(ctx.Labels) ?? (tracker != null ? tracker.Following : null);
            }

            // while the lens moves there are none
            bool any = next != null || hash != 0, same = next == subject && hash == litHash && (!any || warp == GraphWarp.Version);
            alpha = Mathf.MoveTowards(alpha, same && threads.Count > 0 ? 1 : 0, GraphTime.Delta / FadeSeconds);
            if (!same)
            {
                HideNames(ctx.Labels);
                if (alpha <= 0 && (!any || !GraphWarp.Animating))
                {
                    subject = next;
                    litHash = hash;
                    warp = GraphWarp.Version;
                    Draw(ctx);
                }
            }

            GraphMaterials.SetAlpha(material, alpha * (tracker != null && tracker.Following != null ? Followed : 1));
            threadRenderer.enabled = alpha > 0.002f;
            YieldNames(ctx.Labels);
        }

        /// <summary>A life whose name comes up beside its birth, or at the tour's arrow, is not named a second time beside its thread.</summary>
        void YieldNames(LabelSystem labels)
        {
            if (named.Count == 0) return;
            bool changed = false;
            string told = DirectorMode.Current?.AttentionTarget?.Key;
            foreach (Figure f in named)
            {
                LabelSpec own = lives[f].Label;
                bool hide = !own.Hidden || told != null && own.AnchorKey == told;
                changed |= names[f].Hidden != hide;
                names[f].Hidden = hide;
            }

            if (changed) labels?.MarkDirty();
        }

        /// <summary>The figure under the pointer, once the pointer rests on it, and for a moment after it left.</summary>
        Figure Pointed(LabelSystem labels)
        {
            string key = labels != null ? labels.Hovered?.AnchorKey : null;
            Figure f = null;
            if (key != null) byKey.TryGetValue(key, out f);
            Vector2 at = PointerInput.Position;
            if (chosen != null && f != chosen && (at - chosenAt).magnitude < MovedPx * LabelSystem.UiScale) f = chosen;
            if (f != resting)
            {
                resting = f;
                restingSince = GraphTime.Now;
            }

            if (f != null && f == chosen) leftAt = GraphTime.Now;
            if (f == null || GraphTime.Now - restingSince <= RestSeconds)
            {
                if (GraphTime.Now - leftAt >= StaySeconds) chosen = null;
                return chosen;
            }

            if (f == chosen) return f;
            chosen = f;
            chosenAt = at;
            leftAt = GraphTime.Now;
            return f;
        }

        /// <summary>The figures the tour lights one by one, not with the whole of their civilization; returns their hash, 0 for none.</summary>
        int LookForLit()
        {
            lit.Clear();
            if (!Highlighter.HasHighlight) return 0;
            int hash = 0, block = GraphIds.Civ(1) - GraphIds.Civ(0);
            foreach (Figure f in figures)
            {
                int id = lives[f].HighlightId;
                if (!Highlighter.IsHighlighted(IdRange.Single(id)) || Highlighter.IsHighlighted(IdRange.Single(GraphIds.Civ((id - GraphIds.Civ(0)) / block)))) continue;
                lit.Add(f);
                hash = unchecked(hash * 31 + id);
            }

            return hash;
        }

        /// <summary>The threads of the subject, or of the lit figures, and the names at their other ends.</summary>
        void Draw(GraphContext ctx)
        {
            threads.Clear();
            called.Clear();
            places.Clear();
            lines.Clear();
            crossings.Clear();
            Figure following = tracker != null ? tracker.Following : null;
            bool follows = subject != null && subject == following, aside = follows || subject == null; // names make way, but not for one the pointer passes over
            if (subject != null) Collect(subject);
            else if (litHash != 0) CollectAmongLit();
            if (follows)
            {
                Cross(subject);
                foreach (Figure from in subject.Influencers) Cross(from);
                foreach (Figure to in subject.Influenced) Cross(to);
            }

            for (int i = 0; i < threads.Count; i++)
            {
                (Figure from, Figure to) = threads[i];
                double now = ctx.NowYear, leave = Math.Min(from.End(now), Math.Max(from.born + 15, to.born + 18)), arrive = Math.Min(to.End(now), Math.Max(to.born + 18, leave));
                if (!Draw(from, to, leave, arrive, now, i, out Vector3 start, out Vector3 end)) continue;
                for (int k = CrossingStep; aside && k < points.Count; k += CrossingStep) crossings.Add((points[k - CrossingStep].Data, points[k].Data));
                Name(from, start, leave, true);
                Name(to, end, arrive, false);
            }

            Destroy(filter.sharedMesh);
            filter.sharedMesh = lines.VertexCount > 0 ? lines.ToMesh("InfluenceThreads") : null;
            drawn.Call(called, places);
            if (follows || following == null) streamNames?.KeepClearOf(crossings); // not while the pointer is on another life
            if (follows) tracker.KeepClearOf(crossings, places);
            ctx.Labels?.MarkDirty();
        }

        void Cross(Figure f)
        {
            if (!lives.TryGetValue(f, out FamousLife life)) return;
            Vector3[] line = life.Points;
            for (int i = 0; i < line.Length - 1; i += CrossingStep) crossings.Add((GraphWarp.ToWorld(line[i]), GraphWarp.ToWorld(line[Math.Min(i + CrossingStep, line.Length - 1)])));
        }

        void Collect(Figure f)
        {
            foreach (Figure from in f.Influencers) Collect(from, f);
            foreach (Figure to in f.Influenced) Collect(f, to);
        }

        void CollectAmongLit()
        {
            foreach (Figure f in lit)
            {
                foreach (Figure to in f.Influenced)
                {
                    if (lit.Contains(to)) Collect(f, to);
                }
            }
        }

        void Collect(Figure from, Figure to)
        {
            if (lives.ContainsKey(from) && lives.ContainsKey(to) && !threads.Contains((from, to))) threads.Add((from, to));
        }

        /// <summary>
        /// One thread, from the life of the one who shaped to that of the one shaped, at the moment of influence: the youth of
        /// the second, while the first was alive if they met. Drawn evenly in the time of the view, and through the lens as it
        /// stands: its points are places in the world.
        /// </summary>
        bool Draw(Figure from, Figure to, double leave, double arrive, double now, int index, out Vector3 a, out Vector3 b)
        {
            b = default;
            if (!paths.TryGetPoint(from.id, leave, out a) || !paths.TryGetPoint(to.id, arrive, out b)) return false;
            double c = Math.Max(GraphWarp.Target.LogOffset, 1), first = Math.Log(Math.Max(now - leave, 0) + c), last = Math.Log(Math.Max(now - arrive, 0) + c);
            float length = 0, bow = Bow / Mathf.Max(GraphWarp.Target.KLin, 1e-3f);
            points.Clear();
            for (int i = 0; i <= Samples; i++)
            {
                float t = i / (float)Samples, s = t * t * (3 - 2 * t), arch = Mathf.Sin(Mathf.PI * t);
                double ya = Math.Max(Math.Exp(first + (last - first) * t - bow * arch) - c, 1e-3);
                float u = DeepTime.Arc(ya);
                Vector3 p = GraphWarp.ToWorld(u, Mathf.Lerp(a.y, b.y, s) + Arch * arch, Mathf.Lerp(a.z, b.z, s));
                Color32 color = Thread;
                color.a = (byte)(255 * (0.45f + 0.35f * arch) * GraphWarp.FocusFade(u, GraphWarp.Current));
                if (i > 0) length += Vector3.Distance(points[i - 1].Data, p);
                points.Add(new LinePoint(p, color, WidthPx));
            }

            lines.AddFlowPath(points, lives[lit.Contains(from) || from == subject ? from : to].HighlightId, 1f / Mathf.Max(length, 1e-4f), index * 0.37f % 1f);
            return true;
        }

        /// <summary>
        /// Brings out the life at the end of a thread and names it there, unless its name stands at its birth already (one is about
        /// to go from there where a life is followed).
        /// </summary>
        void Name(Figure f, Vector3 at, double year, bool before)
        {
            FamousLife life = lives[f];
            if (f == subject || called.Contains(life.Row)) return;
            called.Add(life.Row);
            bool follows = tracker != null && tracker.Following != null;
            if (named.Count >= MostNames || !life.Label.Hidden && !follows || !names.TryGetValue(f, out LabelSpec name)) return;
            float x = before ? -NameGap : NameGap + MarkRoom;
            name.Data = at;
            name.Align = before ? TextAlignmentOptions.Right : TextAlignmentOptions.Left;
            name.PixelOffset = new Vector2(x, 0);
            for (int i = 0; i < name.Fallbacks.Length; i++) name.Fallbacks[i] = new Vector2(x, NameStep * (i / 2 + 1) * (i % 2 == 0 ? 1 : -1));
            if (follows)
            {
                // lives are long there: under the life's own line, until its place is looked for (FollowedLife)
                name.PixelOffset = new Vector2(before ? -4 : MarkRoom, -NameStep);
            }
            FamousLives.Fit(name, before ? MarkRoom : 0);
            name.Hidden = false;
            named.Add(f);
            places.Add((name, life.Row, (float)((year - life.Born) / Math.Max(life.End - life.Born, 1e-3))));
        }

        void HideNames(LabelSystem labels)
        {
            if (named.Count == 0) return;
            foreach (Figure f in named) names[f].Hidden = true;
            named.Clear();
            labels?.MarkDirty();
        }
    }
}
