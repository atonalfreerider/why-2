using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Where the names of the lands stand while the lands change their sizes and places: each on the largest part of its own land, in letters
    /// as large as that land is among all; a land smaller than its name has it on open water before its own coast, with a thin line to it.
    /// The larger land chooses first. One that is hardly there has no name until one points at it.
    /// </summary>
    sealed class FrontierLandNames
    {
        /// <summary>The name of a land and the place it has.</summary>
        public sealed class Word
        {
            public int Zone;
            public LabelSpec Label;

            /// <summary>Which of all lands it is by size, from 0; and its part of the whole map.</summary>
            public int Rank;

            public float Part;

            /// <summary>How high its letters are, pixels at 1080p, and the em of its label; its number's are as high as these of a hundred parts of that.</summary>
            public float Px = Least;

            public float Em => Px / Set;
            public int Number => Mathf.RoundToInt(100 * Small / Em);

            /// <summary>Whether it stands in two lines.</summary>
            public bool Stacked;

            /// <summary>How far it is there, 0 to 1: it goes before it comes back at another place.</summary>
            public float Seen;

            float Small => Mathf.Max(LeastNumber, 0.6f * Px);

            /// <summary>Widths of its one line, of the longer of two and of its number, in heights of their letters.</summary>
            float one, two, number;

            internal bool Stacks => two < one;

            /// <summary>Its box with its number, pixels at 1080p.</summary>
            internal Vector2 Size(bool stacked) => new Vector2(Mathf.Max((stacked ? two : one) * Px, number * Small), LineEm * ((stacked ? 2 : 1) * Px + (number > 0 ? Small : 0)));

            /// <summary>What it says: the lines of its name (parted by a line break) and its number, if it has one.</summary>
            public void Says(string stacked, string under)
            {
                one = Wide(stacked.Replace('\n', ' '));
                two = 0;
                foreach (string line in stacked.Split('\n')) two = Mathf.Max(two, Wide(line));
                number = under == null ? 0 : Wide(under);
            }

            /// <summary>About how wide a line is, in heights of its letters.</summary>
            static float Wide(string line)
            {
                float w = 0;
                foreach (char c in line) w += c == ' ' ? 0.28f : char.IsUpper(c) ? 0.66f : 0.53f;
                return w;
            }

            internal Spot At, Next;
            internal Rect Box;
            internal bool Stands;
        }

        /// <summary>A place for a name: in which tile (at the 2025 size), on land or on the water, in one line or in two.</summary>
        internal struct Spot
        {
            public int Tile;
            public Vector2 At;
            public bool Ashore, Stacked, There;

            public bool Like(Spot o) => There == o.There && (!There || Tile == o.Tile && Ashore == o.Ashore && Stacked == o.Stacked && (At - o.At).sqrMagnitude < 0.004f);
        }

        /// <summary>The label system holds letters between 12 and 22 pixels: a name is set so many times larger inside its label.</summary>
        public const float Set = 1.36f;

        /// <summary>The letters of the least land and of one that has a third of the world, pixels at 1080p; a tall screen's are smaller.</summary>
        const float Least = 12 * Set, Most = 22 * Set, Third = 0.33f, Tall = 0.8f;

        /// <summary>No number is smaller, pixels at 1080p.</summary>
        const float LeastNumber = 14;

        /// <summary>From further away only so many of the largest have a name.</summary>
        const float FromFar = 17;

        const int Few = 6;

        /// <summary>Of the map a land must be so large to be named unasked.</summary>
        const float Named = 0.005f;

        /// <summary>So much of a name must lie on its own land to stand there, and to stay; what is beside it is water, for of another's land it covers no more than this.</summary>
        const float Holds = 0.62f, Keeps = 0.5f, Foreign = 0.05f;

        /// <summary>On a tall screen the lands are small and their names are not: more of a name may stand over water.</summary>
        const float TallHolds = 0.48f, TallKeeps = 0.4f;

        /// <summary>From one place on the water to another a name goes only if that one is so much nearer to its land (world units).</summary>
        const float Nearer = 0.1f;

        /// <summary>World units a name on the water keeps to every coast, and to its own at first; pixels between two names.</summary>
        const float Clear = 0.02f, Before = 0.05f, Gap = 7;

        /// <summary>Ways from a land's middle on which water is looked for, how many steps further out on each, and what a step is (world units).</summary>
        const int Ways = 16, Rings = 9;

        const float Ring = 0.07f;

        /// <summary>How much further off than one in the south a name may be before it stands in the north, where the mountains hide the water (world units).</summary>
        const float North = 0.45f;

        /// <summary>Places looked at along a line of sight, from the height of the highest mountains down to the plane.</summary>
        const int Looks = 9;

        /// <summary>Names looked after in one frame.</summary>
        const int AFrame = 4;

        const float LineEm = 1.15f;

        /// <summary>Widths against heights of a box, in world units, for which the best place of every tile is known.</summary>
        static readonly float[] Shapes = { 1.2f, 2, 3.2f, 5, 8 };

        readonly FrontierLand land;
        readonly object owner;
        readonly Vector2[] best;                              // by tile and shape: the middle of the largest such box on its ground
        readonly Vector4[] reach;                             // by tile: how far its ground reaches, u and v, least and most
        readonly Word[] words, order;
        readonly float[] sizes;
        int turn, version = -1, seen = -1;
        float settled;

        public IReadOnlyList<Word> Words => words;

        /// <summary>Worker thread. <paramref name="owner"/>: whose pinned labels these are (<see cref="FrontierLabels"/>).</summary>
        public FrontierLandNames(FrontierLand land, object owner)
        {
            this.land = land;
            this.owner = owner;
            int n = land.Tiles.Count;
            best = new Vector2[n * Shapes.Length];
            reach = new Vector4[n];
            sizes = new float[land.Zones.Count];
            words = new Word[land.Zones.Count];
            for (int z = 0; z < words.Length; z++) words[z] = new Word { Zone = z, Rank = z };
            order = (Word[])words.Clone();
            Parallel.For(0, n, Measure);
        }

        /// <summary>Finds the largest box of each shape that lies on a tile's ground (worker thread).</summary>
        void Measure(int tile)
        {
            const int cells = 128;
            int n = land.Size, step = n / cells;
            float half = land.Tiles[tile].half, cell = 2 * half / cells;
            int[] sum = new int[(cells + 1) * (cells + 1)];
            Vector4 ends = new Vector4(half, half, -half, -half);
            Vector2 middle = Vector2.zero;
            int dry = 0;
            for (int y = 0; y < cells; y++)
            {
                for (int x = 0; x < cells; x++)
                {
                    bool on = land.Field[(tile * n + y * step + step / 2) * n + x * step + step / 2].y > 0;
                    sum[(y + 1) * (cells + 1) + x + 1] = (on ? 1 : 0) + sum[y * (cells + 1) + x + 1] + sum[(y + 1) * (cells + 1) + x] - sum[y * (cells + 1) + x];
                    if (!on) continue;
                    Vector2 p = new Vector2((x + 0.5f) * cell - half, (y + 0.5f) * cell - half);
                    ends = new Vector4(Mathf.Min(ends.x, p.x), Mathf.Min(ends.y, p.y), Mathf.Max(ends.z, p.x), Mathf.Max(ends.w, p.y));
                    middle += p;
                    dry++;
                }
            }

            reach[tile] = ends;
            middle /= Mathf.Max(1, dry);
            for (int s = 0; s < Shapes.Length; s++)
            {
                float most = -1;
                for (int y = 0; y < cells; y += 2)
                {
                    for (int x = 0; x < cells; x += 2)
                    {
                        Vector2 p = new Vector2((x + 0.5f) * cell - half, (y + 0.5f) * cell - half);
                        float near = 0.12f * (p - middle).magnitude;
                        // the widest box round this place with hardly any water in it
                        float lo = 0, hi = cells / 2f;
                        if ((hi * cell - near) <= most) continue;
                        for (int k = 0; k < 7; k++)
                        {
                            float w = 0.5f * (lo + hi), h = w / Shapes[s];
                            int x0 = Mathf.FloorToInt(x + 0.5f - w), x1 = Mathf.CeilToInt(x + 0.5f + w), y0 = Mathf.FloorToInt(y + 0.5f - h), y1 = Mathf.CeilToInt(y + 0.5f + h);
                            bool fits = x0 >= 0 && y0 >= 0 && x1 <= cells && y1 <= cells;
                            if (fits)
                            {
                                int on = sum[y1 * (cells + 1) + x1] - sum[y0 * (cells + 1) + x1] - sum[y1 * (cells + 1) + x0] + sum[y0 * (cells + 1) + x0];
                                fits = on >= 0.95f * (x1 - x0) * (y1 - y0);
                            }

                            if (fits) lo = w;
                            else hi = w;
                        }

                        float score = lo * cell - near;
                        if (score <= most) continue;
                        most = score;
                        best[tile * Shapes.Length + s] = p;
                    }
                }
            }
        }

        /// <summary>The middle of a tile's largest open ground.</summary>
        public Vector2 Heart(int tile) => best[tile * Shapes.Length];

        /// <summary>True while a name can be read: not from inside its land, and from very far only the largest.</summary>
        public bool Reads(Word w, float d) => w.Seen > 0 && d > Mathf.Clamp(0.55f * land.Tiles[w.At.Tile].half, 0.24f, 0.75f) && d < (w.Rank < Few || w.Zone == named ? 40 : FromFar);

        /// <summary>The land that was picked or pointed at when the last frame placed the names.</summary>
        int named = -1;

        // ---------------------------------------------------------------- every frame

        /// <summary>One frame: sizes of all names, places of a few; true while any of them is on its way.</summary>
        /// <param name="asked">The land that is picked or pointed at has its name however small it is.</param>
        public bool Tick(CameraRig rig, float dt, int asked)
        {
            named = asked;
            Sizes();
            bool jump = seen < 0 || Time.frameCount - seen > 3;
            seen = Time.frameCount;
            int stand = rig.Version + FrontierRoot.Version;
            settled = stand == version ? settled + 1 : 0;
            version = stand;
            // once more all round after the last move: what the larger ones left the smaller may take
            int left = jump ? 3 * order.Length : settled > 2 * order.Length / AFrame + 2 ? 0 : AFrame;
            for (; left > 0; left--)
            {
                Word w = order[turn];
                turn = (turn + 1) % order.Length;
                Choose(rig, w, asked);
            }

            bool moves = false;
            foreach (Word w in words)
            {
                bool there = w.At.Like(w.Next);
                float want = there && w.At.There ? 1 : 0;
                if (jump) w.Seen = 0;
                if (w.Seen != want)
                {
                    w.Seen = jump ? want : Mathf.MoveTowards(w.Seen, want, dt / 0.16f);
                    moves = true;
                }

                if (there || w.Seen > 0) continue;
                w.At = w.Next;
                w.Seen = jump && w.At.There ? 1 : 0;
                w.Stacked = w.At.Stacked;
                if (w.At.There && w.Label != null) FrontierLabels.Move(owner, w.Label, w.At.Tile, w.At.At.x, w.At.At.y, 0);
                moves = true;
            }

            return moves;
        }

        /// <summary>Every land's part of the map as it is drawn, in which order that puts them, and how large their letters are.</summary>
        void Sizes()
        {
            float all = 0, tall = ScreenLayout.IsPortrait ? Tall : 1;
            for (int z = 0; z < sizes.Length; z++)
            {
                sizes[z] = 0;
                foreach (int t in land.Zones[z].Tiles) sizes[z] += Size(t);
                all += sizes[z];
            }

            foreach (Word w in words)
            {
                w.Part = sizes[w.Zone] / all;
                w.Px = Mathf.Max(Least, tall * Mathf.Lerp(Least, Most, Mathf.Sqrt(w.Part / Third)));
            }

            // the order hardly changes from frame to frame; close to each other they keep it
            for (int i = 1; i < order.Length; i++)
            {
                for (int k = i; k > 0 && order[k].Part > 1.04f * order[k - 1].Part; k--) (order[k], order[k - 1]) = (order[k - 1], order[k]);
            }

            for (int i = 0; i < order.Length; i++)
            {
                order[i].Rank = i;
                if (order[i].Label != null) order[i].Label.Priority = 40 - i;
            }
        }

        float Size(int tile) => (float)land.Tiles[tile].area * land.Grow(tile) * land.Grow(tile);

        /// <summary>Looks for the place of one name.</summary>
        void Choose(CameraRig rig, Word w, int asked)
        {
            w.Stands = false;
            Spot none = default;
            if (w.Part < Named && w.Zone != asked && FrontierRoot.Between < 0.5f || ScreenLayout.IsPortrait && FrontierRoot.Distance > FromFar && w.Rank >= Few && w.Zone != asked)
            {
                w.Next = none;
                return;
            }

            int tile = land.Zones[w.Zone].Tiles[0];
            foreach (int t in land.Zones[w.Zone].Tiles) if (Size(t) > 1.1f * Size(tile)) tile = t;
            // where it stands, if that is still a good place; from the water it goes ashore as soon as there is room
            bool tall = ScreenLayout.IsPortrait, stays = Stays(rig, w, w.Next, tile, tall ? TallKeeps : Keeps, out Rect box);
            Spot at = w.Next;
            // all has come to rest: once more all round, whether there is a better place
            bool calm = settled > order.Length / AFrame + 1;
            if (stays && at.Ashore && !(calm && at.Stacked && w.Rank < Few))
            {
                Take(rig, w, at, box);
                return;
            }

            if (Ashore(rig, w, tile, tall ? TallHolds : Holds, out Spot shore, out Rect there))
            {
                Take(rig, w, shore, there);
                return;
            }

            // on the water it stays while anything moves
            if ((!stays || calm) && Afloat(rig, w, tile, stays ? Away(rig, w, at) - Nearer : float.PositiveInfinity, out Spot sea, out there)) Take(rig, w, sea, there);
            else if (stays || w.Part > 2 * Named && Ashore(rig, w, tile, 0, out at, out box)) Take(rig, w, at, box);
            else w.Next = none;
        }

        bool Stays(CameraRig rig, Word w, Spot at, int tile, float least, out Rect box)
        {
            box = default;
            return at.There && at.Tile == tile && Good(rig, w, at, least, out box);
        }

        /// <summary>Gives a name its place, and beside it those it may step to from a panel or the picture's edge: as far as its land goes.</summary>
        void Take(CameraRig rig, Word w, Spot at, Rect box)
        {
            w.Next = at;
            w.Box = box;
            w.Stands = true;
            Vector2[] beside = w.Label?.Fallbacks;
            if (beside == null || !at.There) return;
            Lay(rig, w, at, out Vector2 middle, out Vector2 right, out _);
            float free = at.Ashore ? Mathf.Max(0, 0.5f * (reach[at.Tile].z - reach[at.Tile].x) * land.Grow(at.Tile) / right.magnitude - 1) : 0, wide = 0.5f * box.width / LabelSystem.UiScale;
            for (int k = 0; k < beside.Length; k++)
            {
                float step = free * (k < 2 ? 0.45f : 0.9f) * (k % 2 == 0 ? 1 : -1);
                beside[k] = new Vector2(free > 0 && Dry(at.Tile, middle + right * step, right, default) > Keeps ? step * wide : 0, 0);
            }
        }

        /// <summary>On its own ground, in one line or in two.</summary>
        bool Ashore(CameraRig rig, Word w, int tile, float least, out Spot at, out Rect box)
        {
            box = default;
            at = default;
            float most = -1;
            for (int lines = 0; lines < (w.Stacks ? 2 : 1); lines++)
            {
                bool stacked = lines == 1;
                Vector2 size = Box(rig, w, stacked, tile);
                int shape = 0;
                for (int s = 1; s < Shapes.Length; s++) if (Mathf.Abs(Mathf.Log(size.x / size.y / Shapes[s])) < Mathf.Abs(Mathf.Log(size.x / size.y / Shapes[shape]))) shape = s;
                // the room of its own shape first; a name too large for it may lie better on that of another
                for (int k = 0; k < Shapes.Length; k++)
                {
                    int s = k == 0 ? shape : k <= shape ? k - 1 : k;
                    Spot spot = new Spot { Tile = tile, At = best[tile * Shapes.Length + s], Ashore = true, Stacked = stacked, There = true };
                    float dry = Dry(rig, w, spot);
                    // one line, unless two lie better on the land
                    if (dry <= most + 0.08f || !Good(rig, w, spot, least, out Rect r)) continue;
                    most = dry;
                    at = spot;
                    box = r;
                }

                // the greatest stand in one line wherever they can
                if (at.There && w.Rank < Few) break;
            }

            return at.There;
        }

        /// <summary>How far from the middle of its land the nearer edge of a name on the water is, world units; in the north that counts for more.</summary>
        float Away(CameraRig rig, Word w, Spot at)
        {
            Lay(rig, w, at, out Vector2 middle, out Vector2 right, out Vector2 ahead);
            Vector2 off = middle - land.Centre(at.Tile) - land.Grow(at.Tile) * Heart(at.Tile);
            float far = Mathf.Max(1e-3f, off.magnitude), across = right.magnitude, deep = ahead.magnitude, east = Vector2.Dot(off, right) / (far * across), south = -Vector2.Dot(off, ahead) / (far * deep);
            return far - Mathf.Min(across / Mathf.Max(1e-3f, Mathf.Abs(east)), deep / Mathf.Max(1e-3f, Mathf.Abs(south))) + 0.5f * North * (1 - south);
        }

        /// <summary>On open water as near before its own coast as there is room, rather in the south; false if nothing is nearer than <paramref name="least"/> (<see cref="Away"/>).</summary>
        bool Afloat(CameraRig rig, Word w, int tile, float least, out Spot at, out Rect box)
        {
            at = default;
            box = default;
            float g = land.Grow(tile), half = 1.42f * land.Tiles[tile].half * g, step = half / 40;
            Spot spot = new Spot { Tile = tile, Stacked = w.Stacks, There = true };
            Vector2 heart = Heart(tile);
            Lay(rig, w, new Spot { Tile = tile, At = heart, Stacked = w.Stacks }, out Vector2 middle, out Vector2 right, out Vector2 ahead);
            float across = right.magnitude, deep = ahead.magnitude;
            Vector2 x = right / across, y = ahead / deep;
            for (int k = 0; k < Ways; k++)
            {
                float turn = 2 * Mathf.PI * k / Ways, east = Mathf.Sin(turn), south = Mathf.Cos(turn);
                Vector2 way = x * east - y * south;
                // how far its own ground goes this way, and the name's box beyond it
                float coast = 0, inBox = Mathf.Min(across / Mathf.Max(1e-3f, Mathf.Abs(east)), deep / Mathf.Max(1e-3f, Mathf.Abs(south)));
                for (float s = 0; s < half; s += step) if (Coast(tile, middle + way * s) > 0) coast = s;
                for (int ring = 0; ring < Rings; ring++)
                {
                    float edge = coast + Before + Ring * ring, cost = edge + 0.5f * North * (1 - south);
                    if (cost >= least) break;
                    spot.At = heart + way * ((edge + inBox) / g);
                    if (!Good(rig, w, spot, 0, out Rect r)) continue;
                    least = cost;
                    at = spot;
                    box = r;
                    break;
                }
            }

            return at.There;
        }

        /// <summary>No larger land's name is there, and one sees it on its own ground (so much of it at the least) or all of it on the water.</summary>
        bool Good(CameraRig rig, Word w, Spot at, float least, out Rect box)
        {
            Vector2 p = Screen(rig, at), size = (w.Size(at.Stacked) + Vector2.one * Gap) * LabelSystem.UiScale;
            box = new Rect(p - 0.5f * size, size);
            // on a phone no name stands under the head of the page
            if (ScreenLayout.IsPortrait && box.yMax > rig.Cam.pixelHeight - Why.UI.FrontierReadout.HeadFoot * UiFactory.CanvasScale) return false;
            foreach (Word o in words) if (o != w && o.Stands && o.Rank < w.Rank && o.Box.Overlaps(box)) return false;
            if (at.Ashore && least <= 0) return true;
            Lay(rig, w, at, out Vector2 middle, out Vector2 right, out Vector2 ahead);
            if (at.Ashore ? Dry(at.Tile, middle, right, ahead) < least || Others(w.Zone, middle, right, ahead) > Foreign : !Open(rig, box) || !Wet(middle, right, ahead)) return false;
            // what the picture shows there may be a mountain of another land before it
            Vector3 eye = FrontierRoot.ToFrontier(rig.Cam.transform.position);
            for (int k = -1; k <= 1; k++)
            {
                int seen = Seen(eye, middle + right * (0.7f * k));
                if (seen >= 0 && seen != w.Zone || seen < 0 && at.Ashore && k == 0) return false;
            }

            return true;
        }

        /// <summary>The land one sees where a place of the plane lies: the ground there, or a mountain before it; -1 for water.</summary>
        int Seen(Vector3 eye, Vector2 p)
        {
            float end = Mathf.Min(0.6f, FrontierLaw.StepHeight * 4.6f * land.Lift / Mathf.Max(0.01f, eye.y));
            for (int k = Looks - 1; k >= 0; k--)
            {
                float t = end * k / (Looks - 1);
                int tile = land.TileAt(Vector2.Lerp(p, new Vector2(eye.x, eye.z), t), out Vector2 m, out _);
                if (tile >= 0 && (k == 0 || land.Height(tile, m) >= t * eye.y)) return land.Tiles[tile].Zone;
            }

            return -1;
        }

        /// <summary>Wholly in the picture, clear of its sides, and not under the foot of the page, where the label system would drop it.</summary>
        static bool Open(CameraRig rig, Rect r)
        {
            float w = rig.Cam.pixelWidth, h = rig.Cam.pixelHeight, s = LabelSystem.UiScale;
            if (r.xMin < 24 * s || r.xMax > w - 24 * s || r.yMin < 0 || r.yMax > h) return false;
            return ScreenLayout.IsPortrait ? r.yMin > 0.27f * h : r.yMin > 142 * s || r.xMax < 0.5f * w - 278 * s || r.xMin > 0.5f * w + 420 * s;
        }

        static Vector2 Screen(CameraRig rig, Spot at)
        {
            Vector3 p = rig.Cam.WorldToScreenPoint(FrontierRoot.WorldAt(at.Tile, at.At.x, at.At.y, 0));
            return p.z > 0 ? new Vector2(p.x, p.y) : new Vector2(-9e3f, -9e3f);
        }

        /// <summary>The box of a name with its number as it lies on the plane, world units: across the picture and into its depth.</summary>
        Vector2 Box(CameraRig rig, Word w, bool stacked, int tile)
        {
            Vector2 c = land.Centre(tile);
            float one = Mathf.Max(0.01f, rig.Cam.WorldToScreenPoint(FrontierRoot.ToWorld(new Vector3(c.x, 0, c.y))).z) / FrontierRoot.PixelsAtOne;
            Vector2 px = w.Size(stacked) * LabelSystem.UiScale;
            return new Vector2(px.x * one, px.y * one / Mathf.Max(0.3f, Mathf.Sin(rig.Pose.Pitch * Mathf.Deg2Rad)));
        }

        /// <summary>How much of a name lies on its own land.</summary>
        float Dry(CameraRig rig, Word w, Spot at)
        {
            Lay(rig, w, at, out Vector2 middle, out Vector2 right, out Vector2 ahead);
            return Dry(at.Tile, middle, right, ahead);
        }

        float Dry(int tile, Vector2 middle, Vector2 right, Vector2 ahead)
        {
            int on = 0;
            for (int k = 0; k < 21; k++) on += Coast(tile, middle + right * (0.92f * (k % 7 / 3f - 1)) + ahead * (0.8f * (k / 7 - 1))) > 0 ? 1 : 0;
            return on / 21f;
        }

        /// <summary>How much of a box lies on other lands than its own.</summary>
        float Others(int zone, Vector2 middle, Vector2 right, Vector2 ahead)
        {
            float far = (right + ahead).magnitude;
            int on = 0;
            for (int t = 0; t < land.Tiles.Count; t++)
            {
                Vector2 off = middle - land.Centre(t);
                float half = land.Tiles[t].half * land.Grow(t) + far;
                if (land.Tiles[t].Zone == zone || Mathf.Abs(off.x) > half || Mathf.Abs(off.y) > half) continue;
                for (int k = 0; k < 21; k++) if (Coast(t, middle + right * (0.92f * (k % 7 / 3f - 1)) + ahead * (0.8f * (k / 7 - 1))) > 0) on++;
            }

            return on / 21f;
        }

        bool Wet(Vector2 middle, Vector2 right, Vector2 ahead)
        {
            float far = (right + ahead).magnitude + Clear;
            for (int t = 0; t < land.Tiles.Count; t++)
            {
                Vector2 off = middle - land.Centre(t);
                float half = land.Tiles[t].half * land.Grow(t) + far;
                if (Mathf.Abs(off.x) > half || Mathf.Abs(off.y) > half) continue;
                for (int k = 0; k < 15; k++) if (Coast(t, middle + right * (k % 5 / 2f - 1) + ahead * (k / 5 - 1)) > -Clear) return false;
            }

            return true;
        }

        /// <summary>A name's middle on the plane, and half of it to the right and into the depth of the picture.</summary>
        void Lay(CameraRig rig, Word w, Spot at, out Vector2 middle, out Vector2 right, out Vector2 ahead)
        {
            Vector2 size = 0.5f * Box(rig, w, at.Stacked, at.Tile);
            float yaw = rig.Pose.Yaw * Mathf.Deg2Rad;
            middle = land.Centre(at.Tile) + land.Scaled(at.Tile, at.At.x, at.At.y);
            right = size.x * new Vector2(Mathf.Cos(yaw), -Mathf.Sin(yaw));
            ahead = size.y * new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
        }

        /// <summary>How far inside a tile's coast a place of the plane lies; far outside of it just far.</summary>
        float Coast(int tile, Vector2 p)
        {
            int n = land.Size;
            float g = land.Grow(tile), half = land.Tiles[tile].half * g;
            Vector2 m = p - land.Centre(tile);
            if (Mathf.Abs(m.x) >= half || Mathf.Abs(m.y) >= half) return -9;
            return g * land.Field[(tile * n + (int)((m.y / half * 0.5f + 0.5f) * n)) * n + (int)((m.x / half * 0.5f + 0.5f) * n)].y;
        }

        // ---------------------------------------------------------------- the line from a name on the water to its land

        /// <summary>From a land's coast to its name on the water, in the lands' own space; false for a name that stands on its land.</summary>
        public bool Line(CameraRig rig, Word w, out Vector2 from, out Vector2 to)
        {
            from = to = default;
            if (!w.At.There || w.At.Ashore) return false;
            Lay(rig, w, w.At, out Vector2 middle, out Vector2 right, out Vector2 ahead);
            int tile = w.At.Tile;
            Vector2 heart = land.Centre(tile) + land.Grow(tile) * new Vector2(0.5f * (reach[tile].x + reach[tile].z), 0.5f * (reach[tile].y + reach[tile].w));
            // down from the land's middle to its coast, and on to the edge of the name's box
            Vector2 way = middle - heart;
            from = heart;
            for (int k = 0; k <= 40; k++)
            {
                Vector2 p = heart + way * (k / 40f);
                if (Coast(tile, p) > 0) from = p;
            }

            float across = Mathf.Abs(Vector2.Dot(way, right.normalized)) / Mathf.Max(1e-4f, right.magnitude), deep = Mathf.Abs(Vector2.Dot(way, ahead.normalized)) / Mathf.Max(1e-4f, ahead.magnitude);
            to = middle - way / Mathf.Max(1.0001f, Mathf.Max(across, deep));
            return Vector2.Dot(to - from, way) > 0;
        }

        // ---------------------------------------------------------------- for the check

        /// <summary>The land under the middle of a name: its own, none (water), or another's.</summary>
        internal int Under(Word w)
        {
            if (!w.At.There) return -1;
            int t = land.TileAt(land.Centre(w.At.Tile) + land.Scaled(w.At.Tile, w.At.At.x, w.At.At.y), out _, out _);
            return t < 0 ? -1 : land.Tiles[t].Zone;
        }
    }
}
