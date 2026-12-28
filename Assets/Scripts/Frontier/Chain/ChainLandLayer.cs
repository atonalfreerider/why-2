using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// A root from a firm down to the land it is at home in. While a firm is picked, the lands of "Where", as large as their power, rise as a slab
    /// of dark stone under the ground line, and a chain of narrow steel plates goes from the crown down through the ground to the one land that is
    /// lit, in steel: it says where a thing stands, not what it works on, so it is no root of the Tree's colours. While a whole land stands still,
    /// the chains of its firms break at the ground. What is made in many lands has none here: the card says so. Its words are
    /// <c>ChainLandWords</c>; the camera makes room for it (<see cref="ChainView"/>).
    /// </summary>
    public sealed class ChainLandLayer : GraphLayer
    {
        /// <summary>After the hands, which are steel too: it needs the coasts the power's layer traces.</summary>
        public override int Order => 73;

        internal static ChainLandLayer Now { get; private set; }

        /// <summary>Degrees the slab leans up from lying level; the depth it stands at behind the Tree; how much of the screen's width it takes, wide and upright.</summary>
        const float Tilt = 32, Behind = 2.2f, Share = 0.26f, ShareUpright = 0.36f;

        /// <summary>A land is so thick, and the slab under them, map units; a coast is cut in straight pieces that leave it by no more than this.</summary>
        const float Thick = 0.14f, Deep = 0.30f, Straight = 0.075f;

        /// <summary>The land that is told of stands so many times as high as the others (as ChLand.shader raises it).</summary>
        const float Raised = 4.5f;

        /// <summary>Plates of a chain, and how many chains at most: more would be a thicket before the Tree.</summary>
        const int Plates = 46, Roots = 4;

        /// <summary>Seconds it takes to come up, or to sink.</summary>
        const float Rises = 0.5f;

        static readonly int TileId = Shader.PropertyToID("_Tile"), PlateId = Shader.PropertyToID("_Plate"), OId = Shader.PropertyToID("_O"), RId = Shader.PropertyToID("_R"), NId = Shader.PropertyToID("_N"),
            UId = Shader.PropertyToID("_U"), GlowId = Shader.PropertyToID("_Glow"), BroadId = Shader.PropertyToID("_Broad"), StoneId = Shader.PropertyToID("_Stone"), P0Id = Shader.PropertyToID("_P0"), P1Id = Shader.PropertyToID("_P1"), P2Id = Shader.PropertyToID("_P2"),
            P3Id = Shader.PropertyToID("_P3"), LookId = Shader.PropertyToID("_Look");

        ChainNet net;
        FrontierLand land;
        Shoreline shore;
        MeshRenderer slab, links;

        readonly Vector4[] tiles = new Vector4[32], p0 = new Vector4[Roots], p1 = new Vector4[Roots], p2 = new Vector4[Roots], p3 = new Vector4[Roots], look = new Vector4[Roots];

        /// <summary>The lands are as large as their power, whatever "Where" measures them by at the time.</summary>
        static readonly float[] byPower = { 1, 0, 0, 0, 0, 0, 0, 0 };

        /// <summary>Of each tile the middle of its largest piece of land, and half the span of that piece, map units at its size of 2025.</summary>
        Vector2[] middle, half;

        Vector4 plate;

        // where the slab stands: its middle, and one map unit east, north and up, in chain space
        Vector3 origin, east, north, up;
        Vector3 toOrigin, toEast, toNorth, toUp;
        bool placed;

        /// <summary>What it was laid out for, and for which view the camera was sent to.</summary>
        (int zone, int node, int version, int screen, int moment, bool stop, Vector3 at, float far) laid;

        /// <summary>The nodes whose chains go down, and how far each has grown.</summary>
        readonly List<int> hangs = new List<int>();
        readonly float[] grown = new float[Roots];

        float there;

        /// <summary>The land that is told of, -1 none; it stands still.</summary>
        internal int Zone { get; private set; } = -1;

        internal bool Stopped { get; private set; }


        /// <summary>How much of it is there, 0 to 1.</summary>
        internal float There => there;

        /// <summary>Changes when the slab is laid anew.</summary>
        internal int Laid { get; private set; }

        /// <summary>The middle of the land that is lit, world; and half its breadth, chain space.</summary>
        internal Vector3 Land { get; private set; }

        internal float LandHalf { get; private set; }

        /// <summary>That middle, and the ends of the slab's near side, where it looks broadest, chain space, when all has come to rest.</summary>
        internal (Vector3 land, Vector3 left, Vector3 right) Ends
        {
            get
            {
                int main = middle != null && Zone >= 0 ? TileOf(Zone) : -1;
                Vector2 at = main < 0 ? new Vector2(plate.x, plate.y) : new Vector2(tiles[main].x, tiles[main].y) + middle[main] * tiles[main].z;
                // a land at the edge hangs a little over it
                float front = plate.y - plate.w, reach = main < 0 ? 0 : half[main].x * tiles[main].z;
                return (Then(at, Thick * Raised), Then(new Vector2(Mathf.Min(plate.x - plate.z, at.x - reach), front), Thick), Then(new Vector2(Mathf.Max(plate.x + plate.z, at.x + reach), front), Thick));
            }
        }


        Pick door;

        public override void Prepare(GraphContext ctx) { }

        public override void Upload(GraphContext ctx)
        {
            net = ChainState.Net;
            land = FrontierRoot.Land;
            Now = this;
            slab = links = null;
            placed = false;
            there = 0;
            Zone = -1;
            hangs.Clear();
            laid = (-1, -1, 0, 0, 0, false, default, 0);
            if (net == null || land == null || !(ChainForm.Now is ChainTree)) return;
            shore = ctx.Shared<Shoreline>(Shoreline.SharedKey);
            transform.SetParent(ChainRoot.Transform, false);
            // a click on the lit land goes there, as its name does
            door = new Pick { Kind = "hand", Data = this, Stand = () => Land, Reach = () => LandHalf * ChainRoot.Transform.lossyScale.x, Clicked = Go };
            FrontierPicks.Add(this, door, 14, 0, float.PositiveInfinity, () => Zone >= 0 && there > 0.9f && !Stopped, Mode.Why);
        }

        /// <summary>To "Where", with this land picked.</summary>
        internal void Go()
        {
            if (Zone < 0) return;
            (int zone, ChainNet.Node from) = (Zone, Stopped ? null : ChainState.Picked);
            FrontierMode.Now = Mode.Where;
            FrontierPlaces.Meet(FrontierPlaces.Land(zone));
            From = from;
        }

        /// <summary>The firm from whose land one has come to "Where", for as long as one stays there.</summary>
        internal static ChainNet.Node From { get; private set; }

        /// <summary>Back to that firm on the Tree.</summary>
        internal static void Return()
        {
            ChainNet.Node to = From;
            From = null;
            FrontierMode.Now = Mode.Why;
            FrontierState.Picked = ChainLayer.PickOf(to);
        }

        // ---- what it is for

        /// <summary>A picked firm has a land under it, where the lands know the year.</summary>
        internal static bool Takes(ChainNet.Node n)
        {
            ChainNet net = ChainState.Net;
            return net != null && n != null && n.kind == "company" && n.Zone >= 0 && ChainState.Shock == null && FrontierRoot.Land != null &&
                   net.Moments[net.Now].year >= FrontierRoot.Land.FirstYear && ChainForm.Now is ChainTree;
        }

        /// <summary>A whole land stands still: the first view of the stop keeps room under its line.</summary>
        internal static bool Stops => ChainState.Shock != null && ChainState.Shock.Land && ChainState.Shock.Stopped.Count > 0 && ChainState.Shock.Stopped[0].Zone >= 0;

        /// <summary>The year the lands are shown for: that of the Tree.</summary>
        internal static float Year => Mathf.Clamp(ChainState.Net.Moments[ChainState.Net.Now].year, FrontierRoot.Land.FirstYear, FrontierState.Today);

        // ---- the slab's size on the screen

        /// <summary>The slab's middle and half its size, map units, for a year; and the lit land's place.</summary>
        static Vector4 Plate(FrontierLand land, float year, Vector4[] into)
        {
            Vector2 low = new Vector2(float.PositiveInfinity, float.PositiveInfinity), high = -low;
            foreach (FrontierLand.Tile t in land.Tiles)
            {
                Vector2 at = land.Will(t.Index, year, byPower, out float size, out _);
                if (into != null) into[t.Index] = new Vector4(at.x, at.y, size, into[t.Index].w);
                float r = 0.62f * t.half * size;
                low = Vector2.Min(low, at - new Vector2(r, 0.8f * r));
                high = Vector2.Max(high, at + new Vector2(r, 0.8f * r));
            }

            Vector2 mid = 0.5f * (low + high), halves = 0.5f * (high - low);
            return new Vector4(mid.x, mid.y, halves.x, halves.y);
        }

        /// <summary>How broad and how high the slab is on a screen, in heights of the screen.</summary>
        internal static Vector2 Size(float year)
        {
            Vector4 p = Plate(FrontierRoot.Land, year, null);
            float broad = (ChainRoot.Upright ? ShareUpright : Share) * ScreenLayout.Aspect;
            return new Vector2(broad, broad * p.w / p.z * Mathf.Sin((Tilt + ChainRoot.Pitch) * Mathf.Deg2Rad) + 0.015f);
        }

        /// <summary>
        /// Below this, in heights from the middle of the screen, the interface has the picture: the slab ends over it. Upright a picked firm's card
        /// comes up from below; a stop has only the lines at the foot.
        /// </summary>
        internal static float Floor(bool stop) => !ChainRoot.Upright ? -0.385f : stop ? -0.27f : 0.502f - ChainReasons.SheetTall;

        /// <summary>Under the ground line; as little of its size as it comes down to where there is not room for all of it; and with less room than that it is not laid.</summary>
        const float Gap = 0.008f, Least = 0.6f, Crumb = 0.05f;

        /// <summary>There is room for the slab between the ground, at this height on the screen, and the interface.</summary>
        static bool Fits(float ground, bool stop) => ground > Floor(stop) + Crumb;

        /// <summary>Where the slab lies in a view, in heights of the screen from its middle.</summary>
        internal static Rect Lies(CameraPose pose, bool stop)
        {
            Vector2 size = Size(Year);
            float top = ChainRoot.OnScreen(Vector3.zero, pose).y - Gap, k = Mathf.Clamp((top - Floor(stop)) / size.y, Least, 1);
            return new Rect(-0.5f * k * size.x, top - k * size.y, k * size.x, k * size.y);
        }

        /// <summary>
        /// The camera looks from there: the ground higher by as much as the slab needs, and from a little further off where the top would be lost.
        /// top: as high as the highest of the places may come. In a stop the line about all that is lost may lie on the slab, which makes do with less.
        /// Where there is no room even so, the view stays as it was.
        /// </summary>
        internal static CameraPose Room(CameraPose pose, IReadOnlyList<Vector3> places, float top, bool stop = false)
        {
            float need = (stop ? 0.8f : 1) * Size(Year).y + Gap;
            float tall = 2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f);
            Quaternion look = Quaternion.Euler(pose.Pitch, pose.Yaw, 0);
            CameraPose was = pose;
            // it steps back by a tenth at most, on a narrow screen by a fifth
            float farthest = (ChainRoot.Upright ? 1.2f : 1.1f) * pose.Distance;
            for (int round = 0; round < 4; round++)
            {
                float ground = ChainRoot.OnScreen(Vector3.zero, pose).y, lift = Floor(stop) + need - ground;
                if (lift <= 0.001f) break;
                float high = ground;
                foreach (Vector3 at in places) high = Mathf.Max(high, ChainRoot.OnScreen(at, pose).y);
                if (high + lift > top) pose.Distance = Mathf.Min(farthest, pose.Distance * (high - ground) / Mathf.Max(0.1f, top - ground - lift));
                // no higher than the highest of the Tree may come: the slab is the smaller then
                high = -1;
                foreach (Vector3 at in places) high = Mathf.Max(high, ChainRoot.OnScreen(at, pose).y);
                lift = Mathf.Min(Floor(stop) + need - ChainRoot.OnScreen(Vector3.zero, pose).y, top - high);
                if (lift <= 0.001f) break;
                pose.Target -= look * new Vector3(0, lift * tall * pose.Distance, 0);
            }

            return Fits(ChainRoot.OnScreen(Vector3.zero, pose).y, stop) ? pose : was;
        }

        // ---- where it stands

        /// <summary>The slab is laid where it will be seen from a pose: in the middle, under a line (heights from the middle of the screen), behind the Tree.</summary>
        void Lay(CameraPose pose, float line, float year, bool stop)
        {
            Quaternion look = Quaternion.Euler(pose.Pitch, pose.Yaw, 0), turn = Quaternion.Euler(0, pose.Yaw, 0);
            float tall = 2 * Mathf.Tan(CameraRig.FieldOfView * Mathf.Deg2Rad * 0.5f);
            Vector3 eye = ChainRoot.EyeOf(pose);
            plate = Plate(land, year, tiles);
            float broad = Size(year).x, top = line - Gap, room = top - Floor(stop);
            Vector3 eastward = turn * Vector3.right;
            Vector3 northward = turn * new Vector3(0, Mathf.Sin(Tilt * Mathf.Deg2Rad), Mathf.Cos(Tilt * Mathf.Deg2Rad));
            Vector3 upward = turn * new Vector3(0, Mathf.Cos(Tilt * Mathf.Deg2Rad), -Mathf.Sin(Tilt * Mathf.Deg2Rad));
            Vector2 middleAt = new Vector2(0, top - 0.25f * broad);
            float scale = 0.2f;
            // laid, measured as it is seen, and laid again until it fills its place
            for (int round = 0; round < 5; round++)
            {
                Vector3 ray = look * new Vector3(middleAt.x * tall, middleAt.y * tall, 1);
                float far = (Behind - eye.z) / Mathf.Max(0.1f, ray.z);
                Vector3 at = eye + ray * far;
                toEast = eastward * scale;
                toNorth = northward * scale;
                toUp = upward * scale;
                toOrigin = at - toEast * plate.x - toNorth * plate.y;
                Vector2 low = new Vector2(float.PositiveInfinity, float.PositiveInfinity), high = -low;
                for (int c = 0; c < 8; c++)
                {
                    float x = plate.x + ((c & 1) == 0 ? -plate.z : plate.z), y = plate.y + ((c & 2) == 0 ? -plate.w : plate.w);
                    Vector2 on = ChainRoot.OnScreen(toOrigin + toEast * x + toNorth * y + toUp * ((c & 4) == 0 ? -Deep : Thick), pose);
                    low = Vector2.Min(low, on);
                    high = Vector2.Max(high, on);
                }

                Vector2 size = high - low;
                middleAt += new Vector2(-0.5f * (low.x + high.x), top - high.y);
                // as broad as it shall be, or as high as there is room for, but never a crumb
                scale *= Mathf.Max(Mathf.Min(broad / size.x, room / size.y), Least * broad / size.x);
            }
        }

        /// <summary>A place of the map in chain space, with the slab where it is now.</summary>
        Vector3 On(Vector2 map, float height) => origin + east * map.x + north * map.y + up * height;

        /// <summary>The same where it will come to rest.</summary>
        Vector3 Then(Vector2 map, float height) => toOrigin + toEast * map.x + toNorth * map.y + toUp * height;

        /// <summary>
        /// Points of the chains that hang on the land, chain space, so many of each from the crown down: no name of the Tree stands on them.
        /// coming: also of one that has been laid and is not there yet.
        /// </summary>
        internal static void Chains(List<Vector3> into, bool coming = false)
        {
            into.Clear();
            if (Now == null || Now.Zone < 0 || !coming && Now.there <= 0 || Now.TileOf(Now.Zone) < 0) return;
            for (int i = 0; i < Now.hangs.Count; i++)
            {
                ChainForm.Body b = ChainForm.Now.Of(Now.net.Nodes[Now.hangs[i]]);
                Vector3 from = b.At - new Vector3(0, 0.75f * b.Tall, 0), to = Now.Foot(i, true);
                (Vector3 one, Vector3 two) = Bent(from, to);
                for (int k = 0; k < Steps; k++)
                {
                    float t = (k + 0.5f) / Steps, s = 1 - t;
                    into.Add(s * s * s * from + 3 * s * s * t * one + 3 * s * t * t * two + t * t * t * to);
                }
            }
        }

        /// <summary>The corners of the slab when it has come to rest, chain space.</summary>
        internal void Corners(List<Vector3> into)
        {
            into.Clear();
            for (int c = 0; c < 8; c++) into.Add(Then(new Vector2(plate.x + ((c & 1) == 0 ? -plate.z : plate.z), plate.y + ((c & 2) == 0 ? -plate.w : plate.w)), (c & 4) == 0 ? -Deep : Thick));
        }

        internal const int Steps = 40;

        /// <summary>Where a chain ends on the land it belongs to: one in its middle, several side by side. Now, or when the slab has come to rest.</summary>
        Vector3 Foot(int i, bool then)
        {
            int tile = TileOf(Zone);
            Vector2 spread = hangs.Count > 1 ? new Vector2((i - 0.5f * (hangs.Count - 1)) / (hangs.Count - 1) * half[tile].x, 0.3f * half[tile].y * (i % 2 == 0 ? 1 : -1)) : Vector2.zero;
            Vector2 at = new Vector2(tiles[tile].x, tiles[tile].y) + (middle[tile] + spread) * tiles[tile].z;
            return then ? Then(at, Thick * Raised) : On(at, Thick * Raised);
        }

        /// <summary>How a chain hangs between a crown and the land: the two points that bend it.</summary>
        static (Vector3 one, Vector3 two) Bent(Vector3 from, Vector3 to)
        {
            float drop = Mathf.Max(0.4f, from.y - to.y);
            return (from + new Vector3(0.1f * (to.x - from.x), -0.42f * drop, 0.9f), to + new Vector3(0, 0.55f * drop, -0.15f));
        }

        /// <summary>The largest tile of a zone, which its name and its chains go to.</summary>
        int TileOf(int zone)
        {
            int best = -1;
            float most = 0;
            foreach (int t in land.Zones[zone].Tiles)
            {
                float area = land.Tiles[t].half * tiles[t].z;
                if (area <= most) continue;
                most = area;
                best = t;
            }

            return best;
        }

        // ---- each frame

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (FrontierMode.Now != Mode.Where) From = null;
            if (net == null || shore == null || ChainForm.Now == null || ChainGpu.Now == null) return;
            bool here = ChainRoot.Shown > 0.97f && FrontierMode.Now == Mode.Why && !ChainScene.Before && !Passage.HoldsTree;
            ChainNet.Node picked = ChainState.Picked;
            int zone = -1;
            bool stop = false, mine = false, waits = false;
            if (here && Stops && !ChainState.Returning)
            {
                zone = ChainState.Shock.Stopped[0].Zone;
                stop = true;
            }
            else if (here && Takes(picked)) zone = picked.Zone;

            if (zone >= 0)
            {
                // the view the camera was last sent to, not where a viewer has turned it since: the slab stays where it is in the world
                CameraPose pose = rig.Home;
                var now = (zone, stop ? -1 : picked.Index, ChainRoot.Version, ScreenLayout.Version, net.Now, stop, pose.Target, pose.Distance);
                // not for the view one comes from; and one of a crown from close by has no ground to lay it under: it stays where it was
                waits = ChainForm.Now.Busy || !stop && ChainView.Due;
                if (!laid.Equals(now) && !waits && (stop || !ChainView.Near))
                {
                    laid = now;
                    float line = ChainRoot.OnScreen(Vector3.zero, pose).y;
                    placed = Fits(line, stop);
                    if (placed)
                    {
                        // the coasts are cut when they are first asked for: the words need the middle of the land
                        if (!slab) Build();
                        Lay(pose, line, Year, stop);
                        Laid++;
                        Hang(zone, stop);
                        // out of sight it goes there at once
                        if (there <= 0.05f) (origin, east, north, up) = (toOrigin, toEast, toNorth, toUp);
                    }
                }

                // the chain is that of the picked one, never that of the one before
                mine = laid.zone == zone && laid.stop == stop && laid.node == (stop ? -1 : picked.Index);
                if (placed && mine) (Zone, Stopped) = (zone, stop);
                if (!mine) hangs.Clear();
            }

            // for another firm of the same land the slab stays, and the new chain comes down to it
            bool want = zone >= 0 && placed && Zone == zone && (mine || waits);
            there = Mathf.MoveTowards(there, want ? 1 : 0, GraphTime.Delta / Rises);
            if (there <= 0)
            {
                Zone = -1;
                if (slab && slab.enabled) slab.enabled = links.enabled = false;
                Land = default;
                return;
            }

            float glide = 1 - Mathf.Exp(-9 * GraphTime.Delta);
            origin = Vector3.Lerp(origin, toOrigin, glide);
            east = Vector3.Lerp(east, toEast, glide);
            north = Vector3.Lerp(north, toNorth, glide);
            up = Vector3.Lerp(up, toUp, glide);
            float eased = Mathf.SmoothStep(0, 1, there);
            for (int i = 0; i < land.Tiles.Count; i++)
                tiles[i].w = Mathf.MoveTowards(tiles[i].w, land.Tiles[i].Zone == Zone ? Stopped ? 0.55f : 1 : 0, 3 * GraphTime.Delta);

            int main = TileOf(Zone);
            if (main >= 0)
            {
                Vector2 m = new Vector2(tiles[main].x, tiles[main].y) + middle[main] * tiles[main].z;
                Land = ChainRoot.ToWorld(On(m, Thick * Raised));
                LandHalf = Mathf.Min(half[main].x, 1.4f) * tiles[main].z * toEast.magnitude;
            }

            Draw(eased);
        }

        /// <summary>Who hangs on the land: the picked firm, or of the firms that stand still with their land the largest that have their name on the Tree.</summary>
        void Hang(int zone, bool stop)
        {
            List<int> were = new List<int>(hangs);
            hangs.Clear();
            if (!stop) hangs.Add(ChainState.Picked.Index);
            else
            {
                foreach (ChainNet.Node n in ChainState.Shock.Stopped)
                {
                    if (n.kind == "company" && n.Here && ChainState.Story.Named.Contains(n)) hangs.Add(n.Index);
                }

                hangs.Sort((a, b) => net.Nodes[b].Size.CompareTo(net.Nodes[a].Size));
                if (hangs.Count > Roots) hangs.RemoveRange(Roots, hangs.Count - Roots);
            }

            bool same = were.Count == hangs.Count;
            for (int i = 0; same && i < were.Count; i++) same = were[i] == hangs[i];
            if (!same) System.Array.Clear(grown, 0, grown.Length);
        }

        void Draw(float eased)
        {
            slab.enabled = true;
            Material m = slab.sharedMaterial;
            m.SetVectorArray(TileId, tiles);
            m.SetVector(PlateId, plate);
            m.SetVector(OId, origin);
            m.SetVector(RId, east);
            m.SetVector(NId, north);
            m.SetVector(UId, up);
            m.SetVector(StoneId, new Vector4(Thick, Deep, eased, Raised));
            // round the land that is told of a pool of its light lies on the slab, so a small land is seen
            int lit = Zone >= 0 ? TileOf(Zone) : -1;
            if (lit >= 0)
            {
                Vector2 about = new Vector2(tiles[lit].x, tiles[lit].y) + middle[lit] * tiles[lit].z;
                m.SetVector(GlowId, new Vector4(about.x, about.y, Mathf.Max(0.75f, 1.3f * Mathf.Max(half[lit].x, half[lit].y) * tiles[lit].z), Stopped ? 0.4f * tiles[lit].w : tiles[lit].w));
                // a broad land has light enough: it is not to outshine the Tree
                float broad = 4 * half[lit].x * half[lit].y * tiles[lit].z * tiles[lit].z;
                m.SetFloat(BroadId, Mathf.Lerp(1, 0.55f, Mathf.InverseLerp(0.3f, 4, broad)));
            }

            ChainGpu gpu = ChainGpu.Now;
            float grounds = ChainForm.Now.Ground;
            for (int i = 0; i < Roots; i++)
            {
                look[i] = Vector4.zero;
                if (i >= hangs.Count || Zone < 0) continue;
                int node = hangs[i];
                if (TileOf(Zone) < 0) continue;
                // it grows down from the crown when the land is there
                grown[i] = Mathf.MoveTowards(grown[i], there > 0.3f ? 1 : 0, GraphTime.Delta / Rises);
                Vector3 from = gpu.At[node] - new Vector3(0, 0.75f * gpu.Tall[node], 0);
                Vector3 to = Foot(i, false);
                (Vector3 one, Vector3 two) = Bent(from, to);
                (p0[i], p1[i], p2[i], p3[i]) = (from, one, two, to);
                look[i] = new Vector4(Mathf.SmoothStep(0, 1, grown[i]), Stopped ? 0.85f : 1, Stopped ? 0.015f : 0, grounds);
            }

            links.enabled = hangs.Count > 0;
            Material chain = links.sharedMaterial;
            chain.SetVector(StoneId, new Vector4(Thick, Deep, eased, Plates));
            chain.SetVectorArray(P0Id, p0);
            chain.SetVectorArray(P1Id, p1);
            chain.SetVectorArray(P2Id, p2);
            chain.SetVectorArray(P3Id, p3);
            chain.SetVectorArray(LookId, look);
        }

        // ---- the meshes, made when they are first asked for

        sealed class Pieces
        {
            public readonly List<Vector3> At = new List<Vector3>();
            public readonly List<Vector4> Of = new List<Vector4>();
            public readonly List<Vector3> Corner = new List<Vector3>(), Turns = new List<Vector3>();
            public readonly List<int> Index = new List<int>();

            public void Triangle(Vector3 a, Vector3 b, Vector3 c, float tile, float wall, float chance, Vector3 turns)
            {
                Vector3[] p = { a, b, c }, k = { Vector3.right, Vector3.up, Vector3.forward };
                for (int i = 0; i < 3; i++)
                {
                    Index.Add(At.Count);
                    At.Add(p[i]);
                    Of.Add(new Vector4(tile, wall, chance, 0));
                    Corner.Add(k[i]);
                    Turns.Add(turns);
                }
            }

            /// <summary>The walls of an outline and its top, cut into triangles with its own sides lit.</summary>
            public void Cut(List<Vector2> outline, List<int> ears, float tile, System.Random chance)
            {
                // the facets of one piece differ a little, the pieces more
                float own = (float)chance.NextDouble();
                for (int i = 0; i < outline.Count; i++)
                {
                    Vector2 a = outline[i], b = outline[(i + 1) % outline.Count];
                    Vector3 at = new Vector3(a.x, a.y, 1), bt = new Vector3(b.x, b.y, 1), ab = new Vector3(a.x, a.y, 0), bb = new Vector3(b.x, b.y, 0);
                    float c = (float)chance.NextDouble();
                    Triangle(at, bt, ab, tile, 1, c, new Vector3(0, 0, 1));
                    Triangle(bt, bb, ab, tile, 1, c, Vector3.zero);
                }

                int n = outline.Count;
                bool Side(int i, int j) => (i + 1) % n == j || (j + 1) % n == i;
                for (int i = 0; i + 2 < ears.Count; i += 3)
                {
                    int a = ears[i], b = ears[i + 1], c = ears[i + 2];
                    Vector3 P(int k) => new Vector3(outline[k].x, outline[k].y, 1);
                    Triangle(P(a), P(b), P(c), tile, 0, own + 0.12f * (float)chance.NextDouble(), new Vector3(Side(b, c) ? 1 : 0, Side(c, a) ? 1 : 0, Side(a, b) ? 1 : 0));
                }
            }

            public Mesh Make(string name)
            {
                Mesh m = new Mesh { name = name, indexFormat = IndexFormat.UInt32 };
                m.SetVertices(At);
                m.SetUVs(0, Of);
                m.SetUVs(1, Corner);
                m.SetUVs(2, Turns);
                m.SetIndices(Index, MeshTopology.Triangles, 0, false);
                m.bounds = ChainGpu.Stage;
                return m;
            }
        }

        void Build()
        {
            Pieces p = new Pieces();
            System.Random chance = new System.Random(29);
            List<Vector2> octagon = new List<Vector2>
            {
                new Vector2(-0.92f, -1), new Vector2(0.92f, -1), new Vector2(1, -0.84f), new Vector2(1, 0.84f), new Vector2(0.92f, 1), new Vector2(-0.92f, 1), new Vector2(-1, 0.84f), new Vector2(-1, -0.84f)
            };
            p.Cut(octagon, Ears(octagon), -1, chance);
            middle = new Vector2[land.Tiles.Count];
            half = new Vector2[land.Tiles.Count];
            float[] largest = new float[land.Tiles.Count];
            List<Vector2> loop = new List<Vector2>();
            foreach (Shoreline.Loop l in shore.Loops)
            {
                loop.Clear();
                for (int i = 0; i < l.Count; i++) loop.Add(shore.Points[l.Start + i]);
                float area = Area(loop);
                // the land lies to the left of the way its outline runs: the others are lakes
                if (area <= 0) continue;
                List<Vector2> cut = Simplify(loop, Straight);
                if (cut.Count < 3 || area < 0.05f && area < largest[l.Tile]) continue;
                p.Cut(cut, Ears(cut), l.Tile, chance);
                if (area <= largest[l.Tile]) continue;
                largest[l.Tile] = area;
                Vector2 low = cut[0], high = cut[0];
                foreach (Vector2 v in cut) (low, high) = (Vector2.Min(low, v), Vector2.Max(high, v));
                middle[l.Tile] = 0.5f * (low + high);
                half[l.Tile] = 0.5f * (high - low);
            }

            slab = AddMesh("Lands", p.Make("Chain lands"), new Material(Shader.Find("Why/ChLand")) { name = "Chain lands" });
            List<Vector3> at = new List<Vector3>();
            List<Vector4> of = new List<Vector4>();
            List<int> index = new List<int>();
            int[] faces = { 0, 1, 3, 0, 3, 2, 4, 6, 7, 4, 7, 5, 0, 4, 5, 0, 5, 1, 2, 3, 7, 2, 7, 6, 0, 2, 6, 0, 6, 4, 1, 5, 7, 1, 7, 3 };
            for (int r = 0; r < Roots; r++)
            {
                for (int k = 0; k < Plates; k++)
                {
                    int first = at.Count;
                    for (int c = 0; c < 8; c++)
                    {
                        at.Add(new Vector3(k, 0, 0));
                        of.Add(new Vector4(r, (c & 1) * 2 - 1, (c >> 1 & 1) * 2 - 1, (c >> 2 & 1) * 2 - 1));
                    }

                    foreach (int f in faces) index.Add(first + f);
                }
            }

            Mesh chainMesh = new Mesh { name = "Chain to the land", indexFormat = IndexFormat.UInt32 };
            chainMesh.SetVertices(at);
            chainMesh.SetUVs(0, of);
            chainMesh.SetIndices(index, MeshTopology.Triangles, 0, false);
            chainMesh.bounds = ChainGpu.Stage;
            Material link = new Material(Shader.Find("Why/ChLand")) { name = "Chain to the land", renderQueue = (int)RenderQueue.Geometry + 22 };
            link.EnableKeyword("CH_LINK");
            links = AddMesh("Chain to the land", chainMesh, link);
        }

        static float Area(List<Vector2> loop)
        {
            float a = 0;
            for (int i = 0; i < loop.Count; i++)
            {
                Vector2 p = loop[i], q = loop[(i + 1) % loop.Count];
                a += p.x * q.y - q.x * p.y;
            }

            return 0.5f * a;
        }

        /// <summary>A closed outline in straight pieces that leave it by no more than so much (Douglas and Peucker, from its two furthest points).</summary>
        public static List<Vector2> Simplify(List<Vector2> loop, float by)
        {
            int n = loop.Count, far = 0;
            for (int i = 1; i < n; i++)
                if ((loop[i] - loop[0]).sqrMagnitude > (loop[far] - loop[0]).sqrMagnitude) far = i;
            bool[] keep = new bool[n];
            keep[0] = keep[far] = true;

            void Split(int from, int to)
            {
                Vector2 a = loop[from % n], b = loop[to % n], way = b - a;
                float length = way.magnitude, most = by;
                int at = -1;
                for (int i = from + 1; i < to; i++)
                {
                    Vector2 q = loop[i % n] - a;
                    float off = length < 1e-6f ? q.magnitude : Mathf.Abs(way.x * q.y - way.y * q.x) / length;
                    if (off <= most) continue;
                    most = off;
                    at = i;
                }

                if (at < 0) return;
                keep[at % n] = true;
                Split(from, at);
                Split(at, to);
            }

            Split(0, far);
            Split(far, n);
            List<Vector2> cut = new List<Vector2>();
            for (int i = 0; i < n; i++)
                if (keep[i]) cut.Add(loop[i]);
            return cut;
        }

        /// <summary>A simple outline that runs against the clock, cut into triangles: three corners each, by their place in it.</summary>
        public static List<int> Ears(List<Vector2> outline)
        {
            List<int> left = new List<int>(), tri = new List<int>();
            for (int i = 0; i < outline.Count; i++) left.Add(i);
            float Turn(Vector2 a, Vector2 b, Vector2 c) => (b.x - a.x) * (c.y - a.y) - (b.y - a.y) * (c.x - a.x);
            int guard = outline.Count * outline.Count;
            for (int i = 0; left.Count > 3 && guard-- > 0; i++)
            {
                int n = left.Count, a = left[i % n], b = left[(i + 1) % n], c = left[(i + 2) % n];
                Vector2 pa = outline[a], pb = outline[b], pc = outline[c];
                if (Turn(pa, pb, pc) <= 0) continue;
                bool ear = true;
                for (int k = 0; ear && k < n; k++)
                {
                    int o = left[k];
                    if (o == a || o == b || o == c) continue;
                    Vector2 p = outline[o];
                    ear = !(Turn(pa, pb, p) >= 0 && Turn(pb, pc, p) >= 0 && Turn(pc, pa, p) >= 0);
                }

                if (!ear) continue;
                tri.Add(a);
                tri.Add(b);
                tri.Add(c);
                left.RemoveAt((i + 1) % n);
                i = -1;
            }

            if (left.Count == 3) tri.AddRange(left);
            return tri;
        }

        void OnDestroy()
        {
            foreach (MeshRenderer r in new[] { slab, links })
            {
                if (!r) continue;
                Destroy(r.GetComponent<MeshFilter>().sharedMesh);
                Destroy(r.sharedMaterial);
            }

            if (Now == this) Now = null;
        }
    }
}
