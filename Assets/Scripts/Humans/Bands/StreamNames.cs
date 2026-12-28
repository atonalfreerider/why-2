using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace Why.Humans.Bands
{
    /// <summary>
    /// The streams' names, written inside their own bands: one where a stream begins on the screen, one where it ends (the
    /// states alive now are named outside, at the present edge, by <see cref="BandAnnotations"/>). A name shows only where
    /// its band is wide and level enough to hold it, so it never lies over another stream, and where no greater stream's name
    /// stands close by; as the camera comes closer, more streams have room. The name is the stream's own of that year (Germany
    /// was East Francia once). Places are found again whenever the view moves, a few streams a frame.
    /// </summary>
    public sealed class StreamNames
    {
        /// <summary>Graph context key.</summary>
        public const string SharedKey = "humans.streamNames";

        const int Samples = 120;
        const int StreamsPerFrame = 7;
        const float SizeMin = 16f, SizeMax = 25f, ShareForMax = 0.45f, EveryoneSize = 18f;

        /// <summary>A name that finds no room at its own size is tried at these shares of it, down to the least a name may have (px).</summary>
        static readonly float[] Smaller = { 1f, 0.82f, 0.66f };

        const float Least = 14.5f;
        const float Priority = 50f, PriorityPerShare = 40f;

        /// <summary>Average advance of a letter in the label font, in text heights.</summary>
        const float LetterEm = 0.55f;

        /// <summary>
        /// The band must be this tall under its name (in text heights: the letters may touch its outline, and the gaps around a
        /// stream hold what reaches past it), and the two names of a stream this far apart (name widths). A state alive now is
        /// named at the present edge, so its other name stays this far from it (px at 1080p); all of humanity, alone in its
        /// time, needs a second name only this far from the first.
        /// </summary>
        const float Room = 0.72f, Apart = 1.6f, FromNowPx = 420f, EveryoneApartPx = 900f;

        /// <summary>
        /// Where a stream holds its name nowhere, the letters may reach this far past its edges (px at 1080p), into the gap that
        /// every stream keeps around itself.
        /// </summary>
        const float IntoGapPx = 8f;

        /// <summary>The same for a stream that winds too much for that anywhere in its first half: it is named where it holds the name best.</summary>
        const float WindingPx = 11f;

        /// <summary>Room between two names, as the label system asks for it: around each (px at 1080p), and the height of a line in text heights.</summary>
        const float BetweenPx = 9f, LineEm = 1.15f;

        /// <summary>Margins of the screen no name begins in (share of the width), clear of the frame's edge.</summary>
        const float SideMargin = 0.012f;

        sealed class Entry
        {
            public StreamInfo Info;
            public LabelSpec First, Last;
            public bool Extant;
            public float Size;        // the names' height where they have room for it (px at 1080p)
            public int[] At;          // the samples looked at, oldest first
            public Vector3[] Lo, Hi;  // the band's two edges at them, in the world as it was bent
            public bool[] Near;       // and whether the view's focus holds them
            public int Warp = -1;     // under this version of the bend
        }

        readonly HumanWorld world;

        /// <summary>The greatest streams first: each name keeps clear of those before it.</summary>
        readonly List<Entry> entries = new List<Entry>();

        /// <summary>The places the names stand in now (screen pixels).</summary>
        readonly Dictionary<LabelSpec, Rect> standing = new Dictionary<LabelSpec, Rect>();
        readonly Vector2[] mid = new Vector2[Samples];
        readonly float[] top = new float[Samples], bottom = new float[Samples];
        readonly bool[] seen = new bool[Samples];
        readonly TourRings rings = new TourRings();

        /// <summary>Straight pieces of the lines no name stands on, in the world and on the screen.</summary>
        readonly List<(Vector3 a, Vector3 b)> lines = new List<(Vector3, Vector3)>();

        readonly List<(Vector2 a, Vector2 b)> cuts = new List<(Vector2, Vector2)>();
        int cursor, pending;
        int camera = -1, warp = -1;
        bool shown;

        /// <summary>
        /// The ring with which the tour marks a stream may lie where its name stands: a name with no place clear of it may step
        /// <see cref="aside"/> of it (screen px), out of the band.
        /// </summary>
        bool mayStepAside;
        float aside;

        /// <summary>Counts up whenever a name comes, goes or moves.</summary>
        public int Version { get; private set; }

        /// <summary>True once every name has its last place in a view that holds still.</summary>
        public bool Settled => !shown || pending <= 0;

        /// <summary>Makes the labels (worker thread), hidden until a place is found.</summary>
        public StreamNames(HumanWorld world, List<StreamInfo> streams, LabelSystem labels)
        {
            this.world = world;
            foreach (StreamInfo s in streams)
            {
                if (s.U == null || s.U.Length < 4) continue;
                Civ c = s.Civ;
                bool everyone = c == world.Humanity;
                float size = everyone ? EveryoneSize : Mathf.Lerp(SizeMin, SizeMax, Mathf.Clamp01((float)s.MaxShare / ShareForMax));
                float priority = Priority + PriorityPerShare * (float)s.MaxShare;
                LabelSpec Name(double year, float order) => new LabelSpec
                {
                    Text = Short(BandAnnotations.NameAt(c, year), order > 0),
                    Priority = priority - order,
                    SizePx = size,
                    Color = Color.white,
                    Align = TextAlignmentOptions.Center,
                    AnchorKey = "civ:" + c.Id,
                    Ids = new IdRange(GraphIds.Civ(c.Index), GraphIds.CivEnd(c.Index)),
                    Hidden = true
                };

                Entry e = new Entry
                {
                    Info = s, Extant = c.Extant, Size = size, First = Name(c.StartYear, 0),
                    Last = c.Extant ? null : Name(c.EndYear, 8f)
                };
                if (e.Last != null) e.Last.SaidBy = e.First; // the second only where it says something else, or the first has no place
                int n = Mathf.Min(Samples, s.U.Length);
                e.At = new int[n];
                for (int i = 0; i < n; i++) e.At[i] = Mathf.RoundToInt(i * (s.U.Length - 1f) / (n - 1f));
                e.Lo = new Vector3[n];
                e.Hi = new Vector3[n];
                e.Near = new bool[n];
                entries.Add(e);
                labels.Add(e.First);
                if (e.Last != null) labels.Add(e.Last);
            }

            entries.Sort((a, b) =>
            {
                int c = b.First.Priority.CompareTo(a.First.Priority);
                return c != 0 ? c : a.Info.Civ.Index.CompareTo(b.Info.Civ.Index);
            });
        }

        /// <summary>What a stream is called on the graph in a year.</summary>
        public static string NameIn(Civ c, double year, double now) =>
            Short(BandAnnotations.NameAt(c, year), year > 0.5 * (c.StartYear + (c.Extant ? now : c.EndYear)));

        /// <summary>
        /// A name without what it adds in brackets, which only the tooltip needs; of two names around a slash (Romans /
        /// Byzantium) the first in the first half of the stream's time and the second in the later.
        /// </summary>
        static string Short(string name, bool later)
        {
            if (string.IsNullOrEmpty(name)) return "";
            int cut = name.IndexOf(" (", System.StringComparison.Ordinal);
            if (cut > 0) name = name.Substring(0, cut);
            int slash = name.IndexOf(" / ", System.StringComparison.Ordinal);
            return slash < 0 ? name : later ? name.Substring(slash + 3) : name.Substring(0, slash);
        }

        /// <summary>
        /// Lines the names keep clear of, in straight pieces (world space; none: an empty list): the life that is followed, and the
        /// threads to those linked to it.
        /// </summary>
        public void KeepClearOf(List<(Vector3 a, Vector3 b)> pieces)
        {
            if (lines.Count == 0 && pieces.Count == 0) return;
            lines.Clear();
            lines.AddRange(pieces);
            camera = -1; // looks for every place again
        }

        /// <summary>Finds the names' places again after the view moved. Main thread, once a frame.</summary>
        public void Tick(CameraRig rig, LabelSystem labels, bool visible)
        {
            if (labels == null) return;
            if (!visible)
            {
                if (!shown) return;
                shown = false;
                foreach (Entry e in entries) Hide(e);
                labels.MarkDirty();
                return;
            }

            if (rings.Follow() | !shown | rig.Version != camera | GraphWarp.Version != warp)
            {
                shown = true;
                camera = rig.Version;
                warp = GraphWarp.Version;
                pending = 2 * entries.Count;
            }

            if (pending <= 0) return;
            rings.Find(rig.Cam);
            Matrix4x4 view = rig.Cam.projectionMatrix * rig.Cam.worldToCameraMatrix;
            cuts.Clear();
            foreach ((Vector3 a, Vector3 b) in lines)
            {
                if (Project(view, a, Screen.width, Screen.height, out Vector2 from) & Project(view, b, Screen.width, Screen.height, out Vector2 to)) cuts.Add((from, to));
            }

            standing.Clear();
            foreach (Entry e in entries)
            {
                Stand(e.First, rig.Cam);
                if (e.Last != null) Stand(e.Last, rig.Cam);
            }

            bool changed = false;
            for (int i = 0; i < StreamsPerFrame && pending > 0; i++, pending--)
            {
                // once the view holds still, all of them again from the greatest down, each seeing those before it in their last places
                if (pending == entries.Count) cursor = 0;
                changed |= Place(entries[cursor], rig.Cam, labels);
                cursor = (cursor + 1) % entries.Count;
            }

            if (!changed) return;
            Version++;
            labels.MarkDirty();
        }

        /// <summary>Adds the places the names now stand in (screen pixels).</summary>
        public void Rects(Camera cam, List<Rect> output)
        {
            if (!shown) return;
            foreach (Entry e in entries)
            {
                if (PlaceOf(e.First, cam, 1, out Rect first)) output.Add(first);
                if (e.Last != null && PlaceOf(e.Last, cam, 1, out Rect last)) output.Add(last);
            }
        }

        /// <summary>The place a name stands in (screen pixels), its lines this many text heights tall; false while it shows nowhere.</summary>
        static bool PlaceOf(LabelSpec name, Camera cam, float line, out Rect place)
        {
            place = default;
            if (name.Hidden) return false;
            Vector3 p = cam.WorldToScreenPoint(GraphWarp.ToWorld(name.Data));
            if (p.z <= 0) return false;
            place = Around((Vector2)p + name.PixelOffset * LabelSystem.UiScale, name.Width * LabelSystem.UiScale, line * name.SizePx * LabelSystem.UiScale);
            return true;
        }

        static Rect Around(Vector2 at, float width, float height) => new Rect(at.x - 0.5f * width, at.y - 0.5f * height, width, height);

        void Stand(LabelSpec name, Camera cam)
        {
            if (PlaceOf(name, cam, LineEm, out Rect place)) standing[name] = place;
            else standing.Remove(name);
        }

        /// <summary>
        /// Whether no name that goes before this one stands too close to a place, nor a ring of the tour or its arrow, and none of
        /// the lines to keep clear of runs through it. Sets how far <see cref="aside"/> of it the name stands.
        /// </summary>
        bool Free(LabelSpec name, Vector2 at, float width, float size)
        {
            float step = rings.Aside(Around(at, width, size), name.AnchorKey), room = 2 * BetweenPx * LabelSystem.UiScale;
            if (step != 0 && !mayStepAside) return false;
            at.x += step;
            Rect place = Around(at, width + room, LineEm * size + room);
            foreach (KeyValuePair<LabelSpec, Rect> other in standing)
            {
                if (other.Key != name && other.Key.Priority >= name.Priority && other.Value.Overlaps(place)) return false;
            }

            if (rings.Meet(Around(at, width, size), name.AnchorKey)) return false;
            foreach ((Vector2 a, Vector2 b) in cuts)
            {
                if (Lives.FamousLives.Cuts(Around(at, width, size), a, b)) return false;
            }

            aside = step;
            return true;
        }

        static void Hide(Entry e)
        {
            e.First.Hidden = true;
            if (e.Last != null) e.Last.Hidden = true;
        }

        /// <summary>Finds where a band's edges lie in the world: they stay there as long as the clock is bent the same way.</summary>
        static void Lay(Entry e)
        {
            if (e.Warp == GraphWarp.Version) return;
            e.Warp = GraphWarp.Version;
            StreamInfo s = e.Info;
            WarpState state = GraphWarp.Current;
            for (int i = 0; i < e.At.Length; i++)
            {
                int k = e.At[i];

                // the band's cross-section is a straight line in the world, so two points give every place on it
                Vector3 west = GraphWarp.ToWorld(s.U[k], GraphStyle.HumansY, 0), across = GraphWarp.ToWorld(s.U[k], GraphStyle.HumansY, 1) - west;
                e.Lo[i] = west + across * s.Lo[k];
                e.Hi[i] = west + across * s.Hi[k];
                e.Near[i] = GraphWarp.FocusFade(s.U[k], state) > 0.45f;
            }
        }

        /// <summary>Looks for the two places of a stream's names. True if a label changed.</summary>
        bool Place(Entry e, Camera cam, LabelSystem labels)
        {
            StreamInfo s = e.Info;
            int n = e.At.Length;
            Matrix4x4 view = cam.projectionMatrix * cam.worldToCameraMatrix;
            float w = Screen.width, h = Screen.height;
            int first = -1, last = -1;
            Lay(e);
            for (int i = 0; i < n; i++)
            {
                bool front = Project(view, e.Lo[i], w, h, out Vector2 a) & Project(view, e.Hi[i], w, h, out Vector2 b);
                mid[i] = 0.5f * (a + b);
                top[i] = Mathf.Max(a.y, b.y);
                bottom[i] = Mathf.Min(a.y, b.y);
                seen[i] = front && mid[i].x > w * SideMargin && mid[i].x < w * (1 - SideMargin) && mid[i].y > 0 && mid[i].y < h && e.Near[i];
                if (!seen[i]) continue;
                if (first < 0) first = i;
                last = i;
            }

            float scale = LabelSystem.UiScale;
            int at = -1, from = -1;
            float room = 0, size = e.Size, sizeLast = e.Size, step = 0;
            if (first >= 0)
            {
                for (int pass = 0; pass < 2 && at < 0; pass++)
                {
                    mayStepAside = pass > 0;
                    if (mayStepAside && !rings.Mark(e.First.AnchorKey)) break;
                    for (int i = 0; i < Smaller.Length && at < 0; i++)
                    {
                        size = Mathf.Max(e.Size * Smaller[i], Least);
                        at = Fit(e.First, first, last, 1, size * scale, 0, out room);
                        if (at < 0) at = Fit(e.First, first, last, 1, size * scale, IntoGapPx * scale, out room);
                    }

                    if (at < 0) at = Best(e.First, first, last, size * scale, WindingPx * scale);
                    if (e.Extant && at >= 0 && last == n - 1 && mid[last].x - mid[at].x < FromNowPx * scale) at = -1;
                }

                if (at >= 0) step = aside / scale;
                mayStepAside = false;
                if (e.Last != null)
                {
                    for (int i = 0; i < Smaller.Length && from < 0; i++)
                    {
                        sizeLast = Mathf.Max(e.Size * Smaller[i], Least);
                        from = Fit(e.Last, last, first, -1, sizeLast * scale, 0, out _);
                    }

                    float apart = s.Civ == world.Humanity ? EveryoneApartPx * scale : Apart * room;
                    if (at >= 0 && from >= 0 && Mathf.Abs(mid[from].x - mid[at].x) < apart) from = -1;
                }
            }

            bool changed = Move(e.First, s, e, at, size, step, labels) | (e.Last != null && Move(e.Last, s, e, from, sizeLast, 0, labels));
            Stand(e.First, cam);
            if (e.Last != null) Stand(e.Last, cam);
            return changed;
        }

        /// <summary>
        /// The first sample from <paramref name="a"/> toward <paramref name="b"/> around which the band holds the whole
        /// name, level, and which is not yet past the middle of what is seen of the stream; -1 if there is none.
        /// </summary>
        /// <param name="size">height of the letters (screen px)</param>
        /// <param name="past">how far the letters may reach past the band's edges (px)</param>
        int Fit(LabelSpec name, int a, int b, int step, float size, float past, out float width)
        {
            width = name.Text.Length * LetterEm * size;
            float half = 0.5f * width + 0.3f * size, tall = 0.5f * size * Room - past;
            float limit = 0.5f * (mid[a].x + mid[b].x) + step * half;
            for (int i = a; i != b + step; i += step)
            {
                if (!seen[i]) continue;
                float x = mid[i].x, y = mid[i].y;
                if (step * (x - mid[a].x) < half) continue;       // it would begin before the stream does
                if (step * (x - limit) > 0) return -1;
                bool fits = top[i] - y >= tall && y - bottom[i] >= tall;
                for (int d = -1; d <= 1 && fits; d += 2)
                {
                    int j = i;
                    while (fits && j + d >= 0 && j + d < mid.Length && j + d <= Mathf.Max(a, b) && j + d >= Mathf.Min(a, b) &&
                           Mathf.Abs(mid[j].x - x) < half)
                    {
                        j += d;
                        fits = seen[j] && top[j] - y >= tall && y - bottom[j] >= tall;
                    }

                    fits &= Mathf.Abs(mid[j].x - x) >= half;
                }

                if (fits && Free(name, mid[i], width, size)) return i;
            }

            return -1;
        }

        /// <summary>The sample around which the whole name lies deepest inside its band, if it reaches no further past it than given; else -1.</summary>
        int Best(LabelSpec name, int first, int last, float size, float past)
        {
            float width = name.Text.Length * LetterEm * size, half = 0.5f * width + 0.3f * size;
            float deepest = 0.5f * size * Room - past;
            int best = -1;
            for (int i = first; i <= last; i++)
            {
                if (!seen[i] || mid[i].x - mid[first].x < half || mid[last].x - mid[i].x < half) continue;
                float y = mid[i].y, depth = Mathf.Min(top[i] - y, y - bottom[i]);
                for (int d = -1; d <= 1; d += 2)
                {
                    for (int j = i; j >= first && j <= last && depth > deepest && Mathf.Abs(mid[j].x - mid[i].x) < half; j += d)
                    {
                        depth = seen[j] ? Mathf.Min(depth, Mathf.Min(top[j] - y, y - bottom[j])) : float.MinValue;
                    }
                }

                if (depth <= deepest || !Free(name, mid[i], width, size)) continue;
                deepest = depth;
                best = i;
            }

            return best;
        }

        bool Move(LabelSpec name, StreamInfo s, Entry e, int at, float size, float step, LabelSystem labels)
        {
            if (at < 0)
            {
                if (name.Hidden) return false;
                name.Hidden = true;
                return true;
            }

            int k = e.At[at];
            Vector3 data = new Vector3(s.U[k], GraphStyle.HumansY, 0.5f * (s.Lo[k] + s.Hi[k]));
            if (!name.Hidden && name.Data == data && name.SizePx == size && name.PixelOffset.x == step) return false;
            name.Hidden = false;
            name.Data = data;
            name.PixelOffset = new Vector2(step, 0);
            name.SizePx = size;
            name.Width = name.WidthEm * size;
            string text = Called(s, k);
            if (text != name.Text) labels.SetText(name, text);
            return true;
        }

        /// <summary>What a stream is called at one of its samples.</summary>
        string Called(StreamInfo s, int k) => NameIn(s.Civ, world.NowYear - DeepTime.YearsAgo(s.U[k]), world.NowYear);

        static bool Project(in Matrix4x4 m, Vector3 p, float w, float h, out Vector2 screen)
        {
            float depth = m.m30 * p.x + m.m31 * p.y + m.m32 * p.z + m.m33;
            screen = default;
            if (!(depth > 1e-4f)) return false;
            screen = new Vector2(((m.m00 * p.x + m.m01 * p.y + m.m02 * p.z + m.m03) / depth * 0.5f + 0.5f) * w,
                ((m.m10 * p.x + m.m11 * p.y + m.m12 * p.z + m.m13) / depth * 0.5f + 0.5f) * h);
            return true;
        }
    }
}
