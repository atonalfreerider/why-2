using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why
{
    /// <summary>
    /// Which names a layer shows: a view's own few (<see cref="Own"/>), and finer ones while the tour or a hover points at them or the
    /// camera has come close (<see cref="Fine"/>). A name is a label like any other; this hides and shows it, and lays a soft shade
    /// under it where it stands among strands (<see cref="ShadeWith"/>), so that it reads without a box.
    /// </summary>
    public sealed class ViewNames
    {
        /// <summary>The names a view shows of its own accord: read first.</summary>
        public static readonly Color Bright = new Color(0.98f, 0.98f, 1f);

        /// <summary>Closer than this share of the view's own distance, the finer names appear.</summary>
        const float Close = 0.6f;

        /// <summary>The same for names there are hundreds of: only once a few of them fill the screen.</summary>
        public const float VeryClose = 0.14f;

        /// <summary>The names of a new view wait so many seconds while the camera is on its way there: from afar they would lie over one another.</summary>
        const float OnTheWay = 1.3f;

        /// <summary>The placed names are asked for every so many frames: a name that found no room casts no shade.</summary>
        const int LookEvery = 6;

        sealed class Entry
        {
            public LabelSpec Label;

            /// <summary>A view's own name shows in these; a finer one stays away from them (<see cref="Not"/>) or shows in one only.</summary>
            public string[] Views, Not;
            public string Only;
            public float Near = Close;
            public bool Here, Barred, Shaded, Watched, Bare, Wide, Tall, InTour, Still;

            /// <summary>Where beside its point the last layout put it.</summary>
            public Vector2 At;
        }

        static readonly int SizeScaleId = Shader.PropertyToID("_SizeScale");
        static readonly List<(LabelSpec spec, Vector2 offset)> Placed = new List<(LabelSpec, Vector2)>(160);
        static int placedAt = -1;

        /// <summary>So far from the view's own pose (degrees; share of its distance) the camera has left it.</summary>
        const float TurnedAway = 7, MovedAway = 0.2f;

        readonly List<Entry> entries = new List<Entry>();
        float distance = float.MaxValue, since;
        CameraPose own;
        ViewWatch watch;
        readonly MoteMeshBuilder shading = new MoteMeshBuilder(32);
        Mesh shades;
        MeshRenderer shadesRenderer;
        Color32 shade;
        int looked;
        bool redraw;

        /// <summary>False while the camera is still far from the view.</summary>
        public bool There { get; private set; } = true;

        /// <summary>A name of <paramref name="views"/>: there it stands whatever is pointed at, and nowhere else.</summary>
        public LabelSpec Own(GraphContext ctx, LabelSpec label, params string[] views) => Add(ctx, new Entry { Label = label, Views = views });

        /// <summary>A name that comes up while a highlight begins with its ids (pointing at the birds names the birds, not every
        /// family of them) and closer than a share of the view's distance; not in the views where another name says it, or in one
        /// view only.</summary>
        public LabelSpec Fine(GraphContext ctx, LabelSpec label, string[] not = null, string only = null, float near = Close) =>
            Add(ctx, new Entry { Label = label, Not = not, Only = only, Near = near });

        LabelSpec Add(GraphContext ctx, Entry entry)
        {
            entry.Label.Hidden = true;
            entries.Add(entry);
            ctx.Labels.Add(entry.Label);
            return entry.Label;
        }

        /// <summary>Adds a label whose layer shows and hides it itself: it only gets its shade here.</summary>
        public void Watch(GraphContext ctx, LabelSpec label)
        {
            entries.Add(new Entry { Label = label, Watched = true });
            ctx.Labels.Add(label);
        }

        /// <summary>A name that stands on black ground: no shade under it.</summary>
        public void Bare(LabelSpec label)
        {
            foreach (Entry e in entries) e.Bare |= e.Label == label;
        }

        /// <summary>A name a narrow screen has no room for.</summary>
        public void Wide(LabelSpec label)
        {
            foreach (Entry e in entries) e.Wide |= e.Label == label;
        }

        /// <summary>A name that stands there on a narrow screen only.</summary>
        public void Tall(LabelSpec label)
        {
            foreach (Entry e in entries) e.Tall |= e.Label == label;
        }

        /// <summary>A name that another part says as well, except in the tour, where that part keeps silent.</summary>
        public void InTour(LabelSpec label)
        {
            foreach (Entry e in entries) e.InTour |= e.Label == label;
        }

        /// <summary>A name that belongs to the view's own pose: it goes when the camera has left that, and in the tour, which has words of its own.</summary>
        public void Still(LabelSpec label)
        {
            foreach (Entry e in entries) e.Still |= e.Label == label;
        }

        /// <summary>The view a preset is treated as: its own, or for a stretch of time the user unrolled the one that covers most of it.</summary>
        public static string Like(ViewPreset preset)
        {
            if (preset.Id != "lens") return preset.Id;
            float from = DeepTime.Arc(preset.YaNew), to = DeepTime.Arc(preset.YaOld), most = 0.2f;
            string like = "";
            foreach (ViewPreset p in ViewPresets.All)
            {
                if (p.Polar) continue;
                float a = DeepTime.Arc(p.YaNew), b = DeepTime.Arc(p.YaOld), share = (Mathf.Min(b, to) - Mathf.Max(a, from)) / (Mathf.Max(b, to) - Mathf.Min(a, from));
                if (share <= most) continue;
                most = share;
                like = p.Id;
            }

            return like;
        }

        /// <summary>Gives the names a soft shade in the colour of the ground they stand on (from the layer's Upload).</summary>
        public void ShadeWith(Func<string, Mesh, Material, MeshRenderer> add, string name, int queue, Color32 ground)
        {
            Material material = MoteMaterials.Motes(queue);
            if (material == null) return;
            shade = ground;
            shades = new Mesh { name = name };
            shades.MarkDynamic();
            shadesRenderer = add(name, shades, material);
            shadesRenderer.enabled = false;
        }

        public void OnFocus(ViewPreset preset)
        {
            if (preset == null) return;
            redraw = true;
            since = 0;
            There = false;
            own = preset.Pose();
            distance = own.Distance;
            string view = Like(preset);
            bool tour = GraphRoot.Instance != null && GraphRoot.Instance.TourActive;
            foreach (Entry e in entries)
            {
                e.Here = e.Views != null && Array.IndexOf(e.Views, view) >= 0 && !(ScreenLayout.IsPortrait ? e.Wide : e.Tall) && (tour || !e.InTour);
                e.Barred = e.Views != null || (e.Not != null && Array.IndexOf(e.Not, view) >= 0) || (e.Only != null && e.Only != view);
            }
        }

        /// <summary>A name's place beside its point has changed.</summary>
        public void Moved(GraphContext ctx)
        {
            redraw = true;
            ctx.Labels.MarkDirty();
        }

        public void Tick(GraphContext ctx, CameraRig rig)
        {
            if (watch.Again() is ViewPreset view) OnFocus(view);
            since += GraphTime.Delta;
            There = rig == null || !rig.Flying || since > OnTheWay;
            float away = rig != null ? rig.Pose.Distance / distance : 1;
            // (while the graph grows from the Big Bang a name fixed in the world would stand there before the thing it names)
            // (the present has names of its own: close to a thing there one is close to nothing of the clock)
            bool present = Frontier.FrontierRoot.Here, any = Highlighter.HasHighlight, still = rig == null || Stands(rig.Pose) && !GraphRoot.Instance.TourActive, grows = GraphReveal.On, changed = false;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                if (e.Watched) continue;
                bool show = !(grows && e.Label.Fixed) && ((e.Here && (There || !e.Label.Hidden) && (still || !e.Still)) || (!e.Barred && !present && (away < e.Near || (any && PointedAt(e.Label.Ids)))));
                if (e.Label.Hidden != show) continue;
                e.Label.Hidden = !show;
                changed = true;
            }

            if (changed) Moved(ctx);
            if (shades == null) return;
            if (++looked >= LookEvery) LookForRoom(ctx);
            if (redraw) DrawShades();
        }

        /// <summary>The camera stands about where the view set it.</summary>
        bool Stands(CameraPose now) => Mathf.Abs(Mathf.DeltaAngle(now.Yaw, own.Yaw)) < TurnedAway && Mathf.Abs(now.Pitch - own.Pitch) < TurnedAway &&
            Mathf.Abs(now.Distance / own.Distance - 1) < MovedAway && (now.Target - own.Target).magnitude < MovedAway * own.Distance;

        /// <summary>Which names the last layout found room for.</summary>
        void LookForRoom(GraphContext ctx)
        {
            looked = 0;
            if (placedAt != Time.frameCount)
            {
                placedAt = Time.frameCount;
                Placed.Clear();
                ctx.Labels.Places(Placed);
            }

            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                Vector2 at = e.At;
                // (a name the first picture holds back keeps its place in the last layout, but casts nothing; a name fixed in the
                // world casts none either: the shade is laid in data space and would lie somewhere else, a bar with no name on it)
                bool shaded = !e.Bare && !e.Label.Fixed && !e.Label.Hidden && (e.Label.Soft < 0 || e.Label.Soft > 0.5f) && IsPlaced(e.Label, out at);
                redraw |= shaded != e.Shaded || shaded && at != e.At;
                e.Shaded = shaded;
                e.At = at;
            }
        }

        /// <summary>Lays the shades where the names stand now: these keep moving with their bodies between two layouts.</summary>
        void DrawShades()
        {
            redraw = false;
            shading.Clear();
            foreach (Entry e in entries)
            {
                if (!e.Shaded || e.Label.Hidden) continue;
                LabelSpec l = e.Label;
                float half = 0.5f * l.Width;
                Vector2 centre = e.At;
                if (l.Align == TextAlignmentOptions.Left) centre.x += half;
                else if (l.Align == TextAlignmentOptions.Right) centre.x -= half;
                shading.Shade(l.Data, centre, new Vector2(half + 0.8f * l.SizePx, 1.25f * l.SizePx), shade);
            }

            shadesRenderer.enabled = shading.Count > 0;
            if (shading.Count == 0) return;
            shading.Into(shades);
            shadesRenderer.sharedMaterial.SetFloat(SizeScaleId, LabelSystem.UiScale * 1080f / Mathf.Max(Screen.height, 1));
        }

        static bool IsPlaced(LabelSpec label, out Vector2 at)
        {
            at = label.PixelOffset;
            for (int i = 0; i < Placed.Count; i++)
            {
                if (!ReferenceEquals(Placed[i].spec, label)) continue;
                at = Placed[i].offset;
                return true;
            }

            return false;
        }

        static bool PointedAt(IdRange ids) =>
            !ids.IsEmpty && Highlighter.IsHighlighted(IdRange.Single(ids.Min)) && !Highlighter.IsHighlighted(IdRange.Single(ids.Min - 1));
    }
}
