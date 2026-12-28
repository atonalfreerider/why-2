using System.Collections.Generic;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Finds places for names before a view is drawn: each beside its own thing, on no other name, and as far as it goes on no leaves and
    /// no wood. All in label pixels from the middle of the screen, up is up.
    /// </summary>
    internal sealed class ChainSpots
    {
        /// <summary>
        /// To the left (-1) or right (1) of a thing, over (1) or under (-1) it, or in its middle (0, 0), and so much further off; both: at
        /// its side and a bit higher or lower. One that is over or under it may be shifted by a part of its width, or stand wholly to one
        /// side of its middle, where a limb goes up.
        /// </summary>
        internal readonly struct Spot
        {
            readonly float side, up, off, shift, beside;
            public readonly float Cost;

            public Spot(float side, float up, float off, float cost, float shift = 0, float beside = 0)
            {
                this.side = side;
                this.up = up;
                this.off = off;
                this.shift = shift;
                this.beside = beside;
                Cost = cost;
            }

            public Spot With(float cost) => new Spot(side, up, off, cost, shift, beside);

            /// <summary>Where the middle of the letters is from the middle of a thing that is so wide and so high, both halved, as the letters are.</summary>
            public Vector2 From(Vector2 thing, Vector2 letters) =>
                side == 0 && up == 0 ? Vector2.zero : side == 0 ? new Vector2(shift * thing.x + beside * (letters.x + 13), up * (thing.y + 13 + letters.y + off)) : new Vector2(side * (thing.x + 12 + letters.x + off), up * Mathf.Max(0.5f * thing.y, letters.y));
        }

        static readonly Spot[] Spots =
        {
            new Spot(0, 1, 0, 0), new Spot(1, 0, 0, 1.5f), new Spot(-1, 0, 0, 1.5f), new Spot(1, 1, 0, 2), new Spot(-1, 1, 0, 2), new Spot(1, -1, 0, 2.5f), new Spot(-1, -1, 0, 2.5f),
            new Spot(0, -1, 0, 4), new Spot(0, 1, 0, 1.5f, 0.7f), new Spot(0, 1, 0, 1.5f, -0.7f), new Spot(0, 1, 0, 1.6f, 0, 1), new Spot(0, 1, 0, 1.6f, 0, -1), new Spot(0, 1, 26, 4),
            new Spot(0, -1, 40, 8), new Spot(0, 1, 60, 8), new Spot(1, 0, 40, 9), new Spot(-1, 0, 40, 9), new Spot(1, 1, 40, 10), new Spot(-1, 1, 40, 10), new Spot(1, -1, 40, 10), new Spot(-1, -1, 40, 10),
            new Spot(0, -1, 90, 15), new Spot(1, 0, 90, 16), new Spot(-1, 0, 90, 16)
        };

        /// <summary>In the middle of it: only for a hole.</summary>
        static readonly Spot Within = new Spot(0, 0, 0, -3);

        /// <summary>How many places are kept for each name, the best first.</summary>
        const int Kept = 7;

        /// <summary>How far leaves stand out over the outline of a crown, of their size.</summary>
        public const float Out = 0.75f;

        /// <summary>What it costs to write on a thing one tells of.</summary>
        public const float Told = 40;

        /// <summary>
        /// From this cost on a place lies on another name or off the screen; what it costs to stand where one can only take it for the name of
        /// something larger; and what it costs at most to write on wood, and so much more if all of it is thick.
        /// </summary>
        public const float None = 40, Wrong = 30, Tangled = 20, Trunk = 16;

        /// <summary>A crown as one sees it: the lobes it is made of, how far it reaches, how near it is, and what it costs to lie on it.</summary>
        sealed class Crown
        {
            public int Key;
            public Vector2 At, Size;
            public Rect Box;
            public ChainPad Pad;
            public float Deep, Cost;

            public bool Holds(Vector2 p, float more)
            {
                p -= At;
                Vector2 size = Size + new Vector2(more, more);
                p = new Vector2(p.x / size.x, p.y / size.y);
                if (Pad == null) return p.sqrMagnitude < 1;
                for (int k = 0; k < Pad.Lobe.Length; k++)
                {
                    if ((p - (Vector2)Pad.Lobe[k]).sqrMagnitude < Pad.Wide[k] * Pad.Wide[k]) return true;
                }

                return false;
            }
        }

        /// <summary>The leaves that fall from a crown to the ground, and the heap they come to lie in: what is written there is hard to read, but nothing is lost.</summary>
        readonly struct Rain
        {
            readonly Vector2 top, foot, heap;
            readonly float half;
            public readonly float Cost;

            public Rain(Vector2 top, Vector2 foot, float half, Vector2 heap, float cost)
            {
                this.top = top;
                this.foot = foot;
                this.half = half;
                this.heap = heap;
                Cost = cost;
            }

            public bool Holds(Vector2 p)
            {
                Vector2 lies = p - foot;
                if (lies.x * lies.x / (heap.x * heap.x) + lies.y * lies.y / (heap.y * heap.y) < 1) return true;
                float down = (top.y - p.y) / Mathf.Max(1, top.y - foot.y);
                return down > 0 && down < 1 && Mathf.Abs(p.x - Mathf.Lerp(top.x, foot.x, down)) < Mathf.Lerp(half, heap.x, down);
            }
        }

        readonly List<Rect> taken = new List<Rect>();
        readonly List<Rain> rain = new List<Rain>();
        readonly List<(Vector2 at, float half, float cost)> wood = new List<(Vector2, float, float)>();
        readonly List<(Vector2 at, float half, float deep)> limbs = new List<(Vector2, float, float)>();
        readonly List<Crown> crowns = new List<Crown>();
        readonly List<Spot> order = new List<Spot>();
        readonly ChainNet net;
        readonly CameraPose pose;
        readonly float high;
        readonly Rect free;

        /// <summary>For a view with this free part of the screen (as in <see cref="ChainRoot.Free"/>).</summary>
        public ChainSpots(ChainNet net, CameraPose pose, Rect part)
        {
            this.net = net;
            this.pose = pose;
            high = ScreenLayout.Height / Mathf.Max(0.1f, ScreenLayout.LabelScale);
            float wide = high * ScreenLayout.Aspect;
            free = new Rect((part.x - 0.5f) * wide, (part.y - 0.5f) * high, part.width * wide, part.height * high);
            if (ChainRoot.Upright) return;
            // at the left the interface has the headline, and at the foot, higher on a narrow screen, what a leaf is (FrontierReadout)
            taken.Add(Rect.MinMaxRect(-0.5f * wide, 0.5f * high - 178, -0.5f * wide + 400, 0.5f * high));
            taken.Add(Rect.MinMaxRect(-0.5f * wide, -0.5f * high, -0.5f * wide + 400, -0.5f * high + (wide < 1640 ? 194 : 76)));
        }

        public Vector2 On(Vector3 place) => ChainRoot.OnScreen(place, pose) * high;

        /// <summary>A place given in heights of the screen from its middle, in label pixels.</summary>
        public Vector2 Point(Vector2 heights) => heights * high;

        /// <summary>The point of the flat the tree stands in that is seen at a place.</summary>
        public Vector3 Seen(Vector2 at)
        {
            float tall = 2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f);
            Vector3 eye = ChainRoot.EyeOf(pose), ray = Quaternion.Euler(pose.Pitch, pose.Yaw, 0) * new Vector3(at.x / high * tall, at.y / high * tall, 1);
            return eye - ray * (eye.z / ray.z);
        }

        /// <summary>
        /// The best of the places for letters that lies on no other words, and keeps it for them; -1: none does. They may stand lower than
        /// the names of the picture, down to the floor given (label pixels), where only the interface is below.
        /// </summary>
        public int Free(IReadOnlyList<(Vector2 at, float cost)> places, Vector2 letters, float floor)
        {
            int best = -1;
            float least = float.PositiveInfinity;
            for (int i = 0; i < places.Count; i++)
            {
                Rect r = new Rect(places[i].at - letters, 2 * letters);
                if (r.xMin < free.xMin || r.xMax > free.xMax || r.yMin < Mathf.Min(floor, free.yMin) || r.yMax > free.yMax || taken.Exists(t => t.Overlaps(r))) continue;
                float cost = places[i].cost + Costs(places[i].at, letters);
                if (cost < least) (best, least) = (i, cost);
            }

            if (best >= 0) Keep(places[best].at, letters + new Vector2(6, 2));
            return best;
        }

        /// <summary>What a crown covers, seen from the front, in its own room, in which it reaches as far as 1: an uneven one less than that.</summary>
        public static Rect Outline(ChainPad pad)
        {
            if (pad == null) return new Rect(-1, -1, 2, 2);
            Vector2 least = new Vector2(1, 1), most = -least;
            for (int k = 0; k < pad.Lobe.Length; k++)
            {
                Vector2 c = pad.Lobe[k], r = new Vector2(pad.Wide[k], pad.Wide[k]);
                least = Vector2.Min(least, c - r);
                most = Vector2.Max(most, c + r);
            }

            return Rect.MinMaxRect(least.x, least.y, most.x, most.y);
        }

        /// <summary>A limb no name should lie on, half so thick.</summary>
        public void Limb(Vector3[] way, float thick)
        {
            for (int k = 0; way != null && k < way.Length; k++)
            {
                Vector2 at = On(way[k]);
                float half = (On(way[k] + new Vector3(thick, 0, 0)) - at).magnitude;
                wood.Add((at, half, 1.2f));
                limbs.Add((at, half, way[k].z));
            }
        }

        /// <summary>A place nothing should cover.</summary>
        public void Open(Vector3 place) => wood.Add((On(place), 9, 3.5f));

        /// <summary>The line of the ground.</summary>
        public void Ground(float y)
        {
            for (float x = -6; x <= 6; x += 0.15f) wood.Add((On(new Vector3(x, y, 0)), 4, 1));
        }

        /// <summary>The fingers of a root: from its middle, as far as they go, to both sides and down.</summary>
        public void Fingers(Vector3 at, float far)
        {
            for (int f = -2; f <= 2; f++)
            {
                for (float u = 0.15f; u < 1; u += 0.15f) wood.Add((On(at + far * u * new Vector3(Mathf.Sin(0.62f * f), -0.75f * Mathf.Cos(0.62f * f) - 0.22f * u, 0)), 3, 0.9f));
            }
        }

        /// <summary>A crown no name should lie on, and what it costs to lie on it altogether: the brighter it is, the more.</summary>
        public void Thing(ChainNet.Node n, in ChainForm.Body b, float cost)
        {
            ChainPad pad = ChainLeavesLayer.PadOf(net, n.Index);
            // its outermost leaves stand out over its outline
            Vector2 at = On(b.At), size = new Vector2((On(b.At + new Vector3(b.Broad + Out * b.Leaf, 0, 0)) - at).magnitude, (On(b.At + new Vector3(0, b.Tall + Out * b.Leaf, 0)) - at).magnitude);
            if (size.x < 0.5f || size.y < 0.5f) return;
            Rect shape = Outline(pad);
            crowns.Add(new Crown { Key = n.Index, At = at, Size = size, Pad = pad, Deep = b.At.z, Cost = cost, Box = new Rect(at + Vector2.Scale(shape.min, size), Vector2.Scale(shape.size, size)) });
        }

        /// <summary>The leaves of a crown fall there, onto a heap that is so broad.</summary>
        public void Fall(in ChainForm.Body b, float ground, float broad, float cost)
        {
            const float Flat = 0.3f;
            Vector2 top = On(b.At), foot = On(new Vector3(b.At.x, ground, b.At.z));
            float half = 0.85f * (On(b.At + new Vector3(b.Broad, 0, 0)) - top).magnitude, heap = (On(new Vector3(b.At.x + broad, ground, b.At.z)) - foot).magnitude;
            if (heap > 1) rain.Add(new Rain(top, foot, half, new Vector2(heap, Flat * heap), cost));
        }

        /// <summary>A limb stands before most of it: nobody would find what a name there means.</summary>
        public bool Behind(int key)
        {
            const int Side = 5;
            Crown c = crowns.Find(o => o.Key == key);
            int hidden = 0;
            for (int i = 0; c != null && i < Side * Side; i++)
            {
                Vector2 p = c.Box.min + Vector2.Scale(c.Box.size, new Vector2(i % Side + 0.5f, i / Side + 0.5f)) / Side;
                if (limbs.Exists(l => l.deep < c.Deep && (p - l.at).sqrMagnitude < 2.5f * l.half * l.half)) hidden++;
            }

            return hidden > 0.6f * Side * Side;
        }

        /// <summary>Something small that has a name too, with a key no thing has: nothing is written on it, and no other name stands nearer to it than its own.</summary>
        public void Mark(int key, Vector2 at, Vector2 half) => crowns.Add(new Crown { Key = key, At = at, Size = half, Deep = float.PositiveInfinity, Cost = Told, Box = new Rect(at - half, 2 * half) });

        /// <summary>Letters stand there already.</summary>
        public void Keep(Vector2 at, Vector2 half) => taken.Add(new Rect(at - half, 2 * half));

        /// <summary>The same for a part of the screen, in heights of it from its middle.</summary>
        public void Keep(Rect part) => taken.Add(new Rect(part.position * high, part.size * high));

        /// <summary>The middle and half the size of what one sees of a crown.</summary>
        public (Vector2 at, Vector2 half) Of(int key)
        {
            foreach (Crown c in crowns) if (c.Key == key) return (c.Box.center, 0.5f * c.Box.size);
            return default;
        }

        /// <summary>Leaves that are nearer hide what stands there.</summary>
        public bool Hidden(Vector3 place, float half)
        {
            Vector2 at = On(place);
            foreach (Crown c in crowns) if (c.Deep < place.z + 0.4f && c.Holds(at, half)) return true;
            return false;
        }

        /// <summary>The places for letters that are so wide and so high, both halved, beside something; the best first. It keeps the best one if there is any.</summary>
        public Spot[] For(Vector2 at, Vector2 half, Vector2 letters, bool within, int key = -1)
        {
            order.Clear();
            if (within) Try(Within);
            foreach (Spot spot in Spots) Try(spot);
            order.Sort((a, b) => a.Cost.CompareTo(b.Cost));
            if (order[0].Cost < None) Keep(at + order[0].From(half, letters), letters + new Vector2(6, 2));
            return order.GetRange(0, Kept).ToArray();

            void Try(Spot spot)
            {
                Vector2 middle = at + spot.From(half, letters);
                order.Add(spot.With(spot.Cost + Costs(middle, letters, spot.Cost < 0 ? key : -1) + (key >= 0 ? Mistaken(middle, letters, key) : 0)));
            }
        }

        /// <summary>
        /// What it costs that one could take them for the name of another: they stand nearer to that one than to their own. If that one has a
        /// name too they must stand clearly further from it; if it has none it counts only if it is not far smaller, and the most where they
        /// lie on it. And far from something small nobody would look for its name.
        /// </summary>
        float Mistaken(Vector2 at, Vector2 letters, int key)
        {
            const float Far = 40, Clearly = 16, Lost = 60;
            float own = float.PositiveInfinity, other = float.PositiveInfinity, any = float.PositiveInfinity, small = 0.5f * Of(key).half.x;
            foreach (Crown c in crowns)
            {
                if (c.Key == key) own = Away(c, at, letters, own);
                else if (c.Cost >= Told) other = Away(c, at, letters, other);
                else if (c.Size.x > small) any = Away(c, at, letters, any);
            }

            // far from its own and on another crown it is that one's name, however near the next named one is
            return (own > Far && any <= 0 ? Wrong : other < 0.8f * own ? 25 : other < own + Clearly ? 12 : any <= 0 && own > 0 || own > Far && any < 0.4f * own ? Wrong : any < own ? 4 : 0) + (key >= net.Nodes.Count && own > Lost ? 12 : 0);
        }

        /// <summary>How far letters are from the nearest leaves of a crown, or <paramref name="least"/> if that is nearer.</summary>
        static float Away(Crown c, Vector2 at, Vector2 letters, float least)
        {
            // all its lobes are in its box
            if (Gap(at - c.Box.center, letters + 0.5f * c.Box.size).magnitude >= least) return least;
            if (c.Pad == null) return Mathf.Min(least, ToOval(at - c.At, letters, c.Size));
            for (int k = 0; k < c.Pad.Lobe.Length; k++) least = Mathf.Min(least, ToOval(at - c.At - Vector2.Scale(c.Pad.Lobe[k], c.Size), letters, c.Pad.Wide[k] * c.Size));
            return least;
        }

        /// <summary>From the edge of letters to an oval that is so wide and so high, both halved.</summary>
        static float ToOval(Vector2 off, Vector2 letters, Vector2 oval)
        {
            Vector2 gap = Gap(off, letters);
            float far = gap.magnitude;
            return far < 0.01f ? 0 : Mathf.Max(0, far - far / new Vector2(gap.x / oval.x, gap.y / oval.y).magnitude);
        }

        static Vector2 Gap(Vector2 off, Vector2 half) => Vector2.Max(Vector2.zero, new Vector2(Mathf.Abs(off.x), Mathf.Abs(off.y)) - half);

        /// <summary>What it costs to write there; nothing for the crown that hung in this hole (-1: it is none).</summary>
        float Costs(Vector2 at, Vector2 letters, int hole = -1)
        {
            Rect r = new Rect(at - letters, 2 * letters);
            float cost = 0, crossed = 0;
            if (r.xMin < free.xMin || r.xMax > free.xMax || r.yMin < free.yMin || r.yMax > free.yMax) cost += 60;
            foreach (Rect t in taken) cost += t.Overlaps(r) ? 45 : 0;
            cost += Dark * Shade(at);
            under.Clear();
            foreach ((Vector2 w, float h, float much) in wood)
            {
                if (w.x <= r.xMin - h || w.x >= r.xMax + h || w.y <= r.yMin - h || w.y >= r.yMax + h) continue;
                crossed += much;
                if (h > 3) under.Add((w, h));
            }

            cost += Mathf.Min(crossed, Tangled) + Trunk * Covered(under, r);
            foreach (Crown c in crowns)
            {
                float covers = c.Key == hole || !c.Box.Overlaps(r) ? 0 : Covered(c, r);
                // a word that only touches it is hard to read too
                if (covers > 0) cost += c.Cost * Mathf.Max(0.12f, covers);
            }

            foreach (Rain falls in rain) cost += falls.Cost * Covered(falls, r);
            return cost;
        }

        /// <summary>What it costs to write where the shade behind the headline is deepest.</summary>
        const float Dark = 16;

        /// <summary>How deep that shade is there, 0 to 1: on a wide screen it spreads from the corner (FrontierUi.CornerShade).</summary>
        float Shade(Vector2 at)
        {
            if (ScreenLayout.IsPortrait) return 0;
            float x = (at.x + 0.5f * high * ScreenLayout.Aspect) / 900, y = (0.5f * high - at.y) / 330;
            return Mathf.SmoothStep(1, 0, Mathf.Clamp01(new Vector2(Mathf.Max(0, x - 0.3f) / 0.7f, Mathf.Max(0, y - 0.4f) / 0.6f).magnitude));
        }

        readonly List<(Vector2 at, float half)> under = new List<(Vector2, float)>();

        /// <summary>The part of the letters that lies on thick wood.</summary>
        static float Covered(List<(Vector2 at, float half)> wood, Rect r)
        {
            const int Along = 11, Lines = 4;
            int on = 0;
            for (int i = 0; wood.Count > 0 && i < Along * Lines; i++)
            {
                Vector2 p = new Vector2(r.x + r.width * (i % Along + 0.5f) / Along, r.y + r.height * (i / Along + 0.5f) / Lines);
                foreach ((Vector2 at, float half) in wood)
                {
                    // the places known of a limb stand further apart than it is thick
                    if ((p - at).sqrMagnitude > 2.5f * half * half) continue;
                    on++;
                    break;
                }
            }

            return on / (float)(Along * Lines);
        }

        static float Covered(in Rain falls, Rect r)
        {
            const int Along = 11, Lines = 4;
            int on = 0;
            for (int i = 0; i < Along * Lines; i++)
            {
                if (falls.Holds(new Vector2(r.x + r.width * (i % Along + 0.5f) / Along, r.y + r.height * (i / Along + 0.5f) / Lines))) on++;
            }

            return on / (float)(Along * Lines);
        }

        /// <summary>The part of the letters that lies on its leaves.</summary>
        static float Covered(Crown c, Rect r)
        {
            const int Along = 11, Lines = 4;
            int on = 0;
            for (int i = 0; i < Along * Lines; i++)
            {
                if (c.Holds(new Vector2(r.x + r.width * (i % Along + 0.5f) / Along, r.y + r.height * (i / Along + 0.5f) / Lines), 1)) on++;
            }

            return on / (float)(Along * Lines);
        }
    }
}
