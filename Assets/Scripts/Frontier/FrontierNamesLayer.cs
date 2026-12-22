using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using TMPro;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// The words on the land: the names of the lands, its cities as the camera comes closer, and the amounts on the contour
    /// lines and on the waterline. While the sea is raised each land also says how many of its adults own more.
    /// </summary>
    public sealed class FrontierNamesLayer : GraphLayer
    {
        public override int Order => 60;

        // ---------------------------------------------------------------- the lands

        /// <summary>Where a land's name stands: a place of a tile, clear of its peaks, over them, or beside the land on the sea.</summary>
        readonly struct Spot
        {
            public readonly string Zone, Tile;
            public readonly float U, V, X, Y, Size, Steps;
            public readonly TextAlignmentOptions Align;

            /// <summary>The side it is read from: the south, as the whole world is (1), any other (-1), or every side (0).</summary>
            public readonly int Side;

            /// <summary>A name with a height (steps) hovers there; without one it lies on the ground.</summary>
            public Spot(string zone, string tile, float u, float v, float size, TextAlignmentOptions align = TextAlignmentOptions.Center, float x = 0, float y = 0, float steps = float.NaN, int side = 0)
            {
                Zone = zone;
                Tile = tile;
                U = u;
                V = v;
                Size = size;
                Align = align;
                X = x;
                Y = y;
                Steps = steps;
                Side = side;
            }
        }

        /// <summary>
        /// The biggest and most asked-for lands first; no two names touch in the view of the whole world. A name that hovers
        /// behind its land there would hang over the next one from any other side: it has a second place on the ground.
        /// </summary>
        static readonly Spot[] Spots =
        {
            new Spot("USA", "USA", 0.210f, -0.285f, 25), new Spot("EU27", "EU27", -0.060f, -0.594f, 25), new Spot("CHN", "CHN", 0.060f, -0.410f, 25),
            new Spot("IND", "IND", -0.453f, 0.100f, 25), new Spot("AFR", "AFR", 0.237f, 0.089f, 25),
            new Spot("LAC", "LAC.south", -0.286f, 0.668f, 17), new Spot("SEA", "SEA", -0.588f, -0.465f, 17), new Spot("BRA", "BRA", -0.164f, 0.113f, 17),
            new Spot("RUS", "RUS", -0.128f, -0.203f, 17), new Spot("JPN", "JPN", 0.194f, -0.199f, 17, TextAlignmentOptions.Left, 9),
            new Spot("GBR", "GBR", -0.253f, -0.047f, 17, TextAlignmentOptions.Right, -9), new Spot("MEA", "MEA", 0.067f, 0.545f, 17),
            new Spot("MEX", "MEX", -0.069f, -0.290f, 17, TextAlignmentOptions.Center, 0, -20), new Spot("SAS", "SAS.west", -0.058f, -0.245f, 17, TextAlignmentOptions.Center, 0, 4),
            new Spot("CAN", "CAN", 0.150f, 0.020f, 16, TextAlignmentOptions.Center, 0, 10, 4.7f, 1), new Spot("KOR", "KOR", 0.089f, -0.044f, 16, TextAlignmentOptions.Left, 9),
            new Spot("OCE", "OCE", 0.130f, -0.201f, 16, TextAlignmentOptions.Center, 0, -30), new Spot("SAU", "SAU", -0.092f, -0.149f, 15, TextAlignmentOptions.Center, 10),
            new Spot("REU", "REU.east", -0.010f, 0.020f, 15, TextAlignmentOptions.Center, 0, 16, 3.8f, 1), new Spot("TWN", "TWN", 0.003f, -0.201f, 15, TextAlignmentOptions.Center, 0, -14),
            new Spot("CAN", "CAN", 0.150f, 0.020f, 16, side: -1), new Spot("REU", "REU.turkey", 0, 0, 15, side: -1)
        };

        /// <summary>The first few carry the world alone from very far, and spell out "own more".</summary>
        const int Great = 5;

        const float GreatPx = 20;

        /// <summary>
        /// Where a name may step to, in turn, from the ruler, a panel, a greater name or the screen's edge (pixels): the great
        /// ones along their wide lands, the others hardly, and a little lower where a narrow screen crowds them.
        /// </summary>
        static readonly Vector2[] Aside = { new Vector2(34, 0), new Vector2(-34, 0), new Vector2(68, 0), new Vector2(-68, 0), new Vector2(92, 0) },
            AsideLess = { new Vector2(22, 0), new Vector2(-22, 0), new Vector2(0, -16), new Vector2(22, -16), new Vector2(-22, -16) };

        /// <summary>The number under a name, in the water's colour.</summary>
        const string Number = "<color=#BDE4FF>";

        sealed class Land
        {
            public Spot Spot;
            public int Zone;
            public LabelSpec Name;

            /// <summary>Its name as it is set, and in two lines for a tall screen.</summary>
            public string Called, Stacked;

            public int Said;
            public bool Great, Long, Tall;

            /// <summary>False while another land stands in front of its place, as it was when the camera and the land last stood like that.</summary>
            public bool Clear = true;

            public int Asked = -1;
        }

        // ---------------------------------------------------------------- the cities

        sealed class Town
        {
            public FrontierLand.City City;
            public Pick Pick;

            /// <summary>The summit its name stands on (u, v).</summary>
            public Vector2 Top;

            public LabelSpec Label;
            public Vector2 Screen;
            public bool Sees, On;

            /// <summary>False while nearer ground hides its summit, as it was when the camera and the land last stood like that.</summary>
            public bool Clear = true;

            public int Asked = -1;
        }

        const int MostTowns = 12;

        /// <summary>Distances between which cities have names: from a land's width down to the streets.</summary>
        const float TownsFrom = 0.03f, TownsTo = 5.2f;

        FrontierLand land;
        readonly List<Land> lands = new List<Land>();
        readonly List<Town> towns = new List<Town>();
        readonly List<Rect> room = new List<Rect>();
        LabelSystem labels;
        int turn;
        float light = 1;

        /// <summary>True while the camera looks north, more or less.</summary>
        bool south = true;

        public override void Prepare(GraphContext ctx) => land = ctx.Shared<FrontierLand>(FrontierLand.SharedKey);

        public override void Upload(GraphContext ctx)
        {
            if (land == null || !FrontierRoot.Ready) return;
            labels = ctx.Labels;
            for (int i = 0; i < Spots.Length; i++) AddLand(Spots[i], i);
            foreach (FrontierLand.City c in land.Cities.OrderByDescending(c => c.weight)) AddTown(c);
            FrontierLabels.Publish(this);
            AddLines();
            AddShades();
            FrontierCards.Register("city", CityCard);
            FrontierCards.Register("zone", Lens.People, LandCard);
        }

        int TileOf(string id)
        {
            for (int i = 0; i < land.Tiles.Count; i++)
            {
                if (land.Tiles[i].id == id) return i;
            }

            return 0;
        }

        void AddLand(Spot s, int rank)
        {
            int zone = land.ZoneOf(s.Zone), tile = TileOf(s.Tile);
            FrontierLand.ZoneFacts z = land.Zones[zone];
            string called = z.name.Length > 18 ? z.name.Replace(" to ", " to\n").Replace(" and ", " and\n") : z.name;
            // role labels end at 22 px: the great names are set larger inside theirs
            bool great = rank < Great;
            Pick pick = new Pick { Kind = "zone", Name = z.name, Zone = zone, Tile = tile, U = s.U, V = s.V, Data = z };
            const string open = "<size=125%><cspace=0.03em>", close = "</cspace></size>";
            Land l = new Land { Spot = s, Zone = zone, Great = great, Called = great ? open + z.name + close : called, Stacked = great ? open + z.name.Replace(' ', '\n') + close : called };
            l.Name = new LabelSpec
            {
                Text = l.Called, Role = LabelRole.Name, SizePx = great ? GreatPx : s.Size, Priority = 40 - rank, Align = s.Align,
                Fallbacks = new Vector2[great ? Aside.Length : AsideLess.Length], OnClick = () => FrontierState.Picked = pick
            };
            Stand(l, 0);
            FrontierLabels.Add(this, l.Name, tile, s.U, s.V, s.Steps, 0, Mathf.Clamp(0.55f * land.Tiles[tile].half, 0.24f, 0.75f), great ? 40 : 17, () => l.Clear && (s.Side == 0 || s.Side > 0 == south));
            lands.Add(l);
        }

        /// <summary>Puts a name on its place, so much higher or lower, with the places beside it that it may step to.</summary>
        static void Stand(Land l, float down)
        {
            Vector2 at = new Vector2(l.Spot.X, l.Spot.Y + (l.Spot.Y > 0 ? down : -down));
            l.Name.PixelOffset = at;
            Vector2[] beside = l.Name.Fallbacks, steps = l.Great ? Aside : AsideLess;
            for (int k = 0; k < beside.Length; k++) beside[k] = at + steps[k];
        }

        void AddTown(FrontierLand.City c)
        {
            Vector2 top = Summit(c);
            foreach (Town t in towns)
            {
                // two cities the map holds as one mountain: the greater one names it
                if (t.City.tile == c.tile && (t.Top - top).sqrMagnitude < 0.03f * 0.03f) return;
            }

            Town town = new Town { City = c, Top = top };
            town.Pick = new Pick { Kind = "city", Name = c.name, Zone = land.ZoneOf(c.zone), Tile = c.tile, U = top.x, V = top.y, Data = c };
            town.Label = new LabelSpec
            {
                Text = "<b>" + c.name + "</b>", Role = LabelRole.Name, SizePx = 14, Priority = 14 + 4 * c.weight, Align = TextAlignmentOptions.Center,
                PixelOffset = new Vector2(0, 17), Color = new Color(1f, 0.97f, 0.90f), OnClick = () => FrontierState.Picked = town.Pick
            };
            FrontierLabels.Add(this, town.Label, c.tile, top.x, top.y, float.NaN, 0, TownsFrom, TownsTo, () => town.On);
            FrontierPicks.Add(this, town.Pick, 16, TownsFrom, TownsTo, () => town.On);
            towns.Add(town);
        }

        static readonly Dictionary<(int tile, float u, float v), Vector2> summits = new Dictionary<(int tile, float u, float v), Vector2>();

        /// <summary>A city's place in the data lies among its people; its name stands on the mountain beside it. Looked for once per city.</summary>
        internal static Vector2 Summit(FrontierLand.City c)
        {
            if (summits.TryGetValue((c.tile, c.u, c.v), out Vector2 best)) return best;
            const float reach = 0.06f, step = 0.005f;
            FrontierLand land = FrontierRoot.Land;
            best = new Vector2(c.u, c.v);
            float most = float.NegativeInfinity;
            for (float y = -reach; y <= reach; y += step)
            {
                for (float x = -reach; x <= reach; x += step)
                {
                    float off = Mathf.Sqrt(x * x + y * y);
                    if (off > reach) continue;
                    Vector2 r = land.Rank(c.tile, land.Scaled(c.tile, c.u + x, c.v + y), false);
                    if (r.y < 0.004f || r.x - 12 * off <= most) continue;
                    most = r.x - 12 * off;
                    best = new Vector2(c.u + x, c.v + y);
                }
            }

            return summits[(c.tile, c.u, c.v)] = best;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (labels == null) return;
            if (FrontierRoot.Presence <= 0)
            {
                Leave();
                return;
            }

            float d = FrontierRoot.Distance;
            south = Mathf.Abs(Mathf.DeltaAngle(rig.Pose.Yaw, 0)) < (south ? 65 : 55);
            FrontierState.Ease(ref light, Own, 0.62f);
            SeaShares.Ask(FrontierLaw.Dollars(FrontierRoot.Sea));
            NameLands(d);
            Uncover(rig, d);
            FindTowns(rig, d);
            Lines(rig, d);
            Shades(rig);
        }

        /// <summary>The lands may go within one long frame: nothing of theirs stays behind in the air.</summary>
        void Leave()
        {
            ClearLines();
            Hide(here);
            if (!shades.enabled) return;
            shades.enabled = false;
            foreach (Dark d in darks) d.Shown = 0;
        }

        /// <summary>True under the lens these names belong to; under the others they leave the land to what is asked there.</summary>
        static bool Own => FrontierState.Lens == Lens.People;

        // ---------------------------------------------------------------- a calm shade under every word

        /// <summary>Words that can stand on the land at once.</summary>
        const int MostWords = 48;

        /// <summary>The dark under one label: how dark, how far it has come up, and its box beside the label's point.</summary>
        sealed class Dark
        {
            public LabelSpec Label;
            public float Most, Shown;
            public bool Stands;
            public Rect Letters;
            public Vector4 Box;
        }

        static readonly int WordId = Shader.PropertyToID("_FrWord"), BoxId = Shader.PropertyToID("_FrWordBox");

        readonly Vector4[] word = new Vector4[MostWords], box = new Vector4[MostWords];
        readonly List<Dark> darks = new List<Dark>();
        readonly Dictionary<LabelSpec, Dark> darkOf = new Dictionary<LabelSpec, Dark>();
        readonly List<(LabelSpec spec, Rect letters, float em)> standing = new List<(LabelSpec, Rect, float)>(160);
        MeshRenderer shades;

        void AddShades()
        {
            foreach (Land l in lands) Shade(l.Name, 0.80f);
            foreach (Town t in towns) Shade(t.Label, 0.92f);
            foreach (Line l in lines) Shade(l.Label, 0.86f);
            foreach (Line l in shores) Shade(l.Label, 0.86f);
            Shade(here.Label, 0.92f);

            Vector3[] at = new Vector3[4 * MostWords];
            Vector2[] corner = new Vector2[4 * MostWords];
            int[] ix = new int[6 * MostWords];
            for (int i = 0; i < MostWords; i++)
            {
                for (int k = 0; k < 4; k++)
                {
                    at[4 * i + k] = new Vector3(i, 0, 0);
                    corner[4 * i + k] = new Vector2(k == 0 || k == 3 ? -1 : 1, k < 2 ? -1 : 1);
                }

                int a = 4 * i, n = 6 * i;
                ix[n] = a;
                ix[n + 1] = a + 1;
                ix[n + 2] = a + 2;
                ix[n + 3] = a;
                ix[n + 4] = a + 2;
                ix[n + 5] = a + 3;
            }

            Mesh m = new Mesh { name = "FrontierShades", vertices = at, uv = corner, triangles = ix, bounds = new Bounds(new Vector3(0.4f, 0.6f, 0.1f), new Vector3(16, 6, 9)) };
            shades = AddMesh("Shades", m, new Material(Shader.Find("Why/FrRuler")) { name = "FrontierShades", renderQueue = 3900 });
            shades.transform.SetParent(FrontierRoot.Transform, false);
            shades.sortingOrder = 9;   // over the land and its lights, right under the labels
        }

        void Shade(LabelSpec label, float most)
        {
            Dark d = new Dark { Label = label, Most = most };
            darks.Add(d);
            darkOf[label] = d;
        }

        /// <summary>Lays a shade under each word that stands on the screen, where the label system put it.</summary>
        void Shades(CameraRig rig)
        {
            foreach (Dark d in darks) d.Stands = false;
            standing.Clear();
            labels.Shown(standing);
            Camera cam = rig.Cam;
            float ui = LabelSystem.UiScale, w = 2f / cam.pixelWidth, h = 2f / cam.pixelHeight;
            foreach ((LabelSpec spec, Rect letters, float em) in standing)
            {
                if (!darkOf.TryGetValue(spec, out Dark d) || spec.Hidden) continue;
                Vector3 p = cam.WorldToScreenPoint(spec.Data);
                if (p.z <= 0) continue;
                d.Stands = true;
                d.Letters = letters;
                d.Box = new Vector4((0.5f * letters.width + 24 * ui) * w, (0.5f * letters.height + 14 * ui) * h, (letters.center.x - p.x) * w, (letters.center.y - p.y) * h);
            }

            int words = 0;
            float step = 5 * GraphTime.Delta;
            foreach (Dark d in darks)
            {
                d.Shown = Mathf.MoveTowards(d.Shown, d.Stands ? 1 : 0, step);
                if (d.Shown <= 0 || words >= MostWords) continue;
                Vector3 p = FrontierRoot.ToFrontier(d.Label.Data);
                word[words] = new Vector4(p.x, p.y, p.z, d.Most * d.Shown * d.Label.Color.a);
                box[words++] = d.Box;
            }

            shades.enabled = words > 0;
            if (words == 0) return;
            for (int i = words; i < MostWords; i++) word[i].w = 0;
            // global, as the land's own: what a material's arrays hold is not sent again once it has been drawn
            Shader.SetGlobalVectorArray(WordId, word);
            Shader.SetGlobalVectorArray(BoxId, box);
        }

        /// <summary>New numbers a frame at most, and the land whose turn comes first: laying out a text is the dearest thing here.</summary>
        const int NewNumbers = 3;

        int next;

        /// <summary>The frame of the last new number.</summary>
        int told = -9;

        void NameLands(float d)
        {
            // from very far the names grow smaller with the lands; a tall screen has room for the great ones only
            bool tall = ScreenLayout.IsPortrait;
            float far = Mathf.InverseLerp(11, 24, d), least = tall ? 17 : 13;
            Color c = Color.white;
            c.a = light * Mathf.Lerp(1, 0.8f, far);
            for (int i = 0; i < lands.Count; i++)
            {
                LabelSpec name = lands[i].Name;
                name.Color = i < Great ? c : new Color(0.90f, 0.92f, 0.96f, c.a);
                if (i < Great) name.SizePx = Mathf.Lerp(GreatPx, least, far);
            }

            bool raised = FrontierRoot.Sea > 0.03f && FrontierRuler.Across < 15, whole = d < 6;
            int left = NewNumbers;
            for (int k = 0; k < lands.Count && left > 0; k++)
            {
                int i = (next + k) % lands.Count;
                Land l = lands[i];
                bool words = i < Great || whole;
                int key = raised ? Key(l.Zone) : 0;
                if (key == l.Said && tall == l.Tall && (words == l.Long || key == 0)) continue;
                if (--left == 0) next = (i + 1) % lands.Count;
                l.Said = key;
                l.Long = words;
                l.Tall = tall;
                told = Time.frameCount;
                string called = tall ? l.Stacked : l.Called;
                labels.SetText(l.Name, key == 0 ? called : called + (i < Great ? "\n<size=90%>" : "\n<size=94%>") + Number + Say(key, l.Zone, words));
                // the name keeps its place: the number comes in under it, or lifts a name that stands over its land
                Stand(l, key == 0 ? 0 : 0.5f * LineEm * (i < Great ? 0.90f : 0.94f) * l.Name.SizePx);
            }
        }

        const float LineEm = 1.15f;

        /// <summary>What a land's number says, as one number: the percentage, or how many hundred a rarer one stands for.</summary>
        static int Key(int zone)
        {
            float s = SeaShares.Share[zone];
            if (s >= 0.0095f) return (Mathf.RoundToInt(100 * s) + 1) * (SeaShares.Measured ? 1 : -1);
            double n = SeaShares.Count[zone];
            return n < 0.5 ? 1_000_000_000 : 1000 + Mathf.RoundToInt((float)(200 * Math.Log10(n)));
        }

        static readonly string[] few = new string[204];

        static string Say(int key, int zone, bool words)
        {
            int share = Math.Abs(key) - 1;
            if (share <= 100)
            {
                int slot = share + (words ? 102 : 0);
                if (key > 0) return few[slot] ??= share + (words ? "% own more" : "%");
                return "≈" + share + (words ? "% own more" : "%");
            }

            double n = SeaShares.Count[zone];
            if (n < 0.5) return "nobody";
            return n < 45 ? SeaShares.Rounded(n) + (words ? " own more" : "") : n < 5e4 ? "≈" + SeaShares.Rounded(n) + " people" : "1 in " + SeaShares.Rounded(1 / Math.Max(SeaShares.Share[zone], 1e-12f));
        }

        // ---------------------------------------------------------------- what is in sight

        /// <summary>A land a frame: near the ground its name waits while it lies behind another land, or far beyond what the viewer looks at.</summary>
        void Uncover(CameraRig rig, float d)
        {
            if (d > 4)
            {
                foreach (Land l in lands) l.Clear = true;
                return;
            }

            Land one = lands[Time.frameCount % lands.Count];
            int stand = rig.Version + FrontierRoot.Version;
            if (one.Asked == stand) return;
            one.Asked = stand;
            Vector3 eye = FrontierRoot.ToFrontier(rig.Cam.transform.position), at = FrontierRoot.ToFrontier(one.Name.Data);
            one.Clear = (at - eye).magnitude < Reach(d) && !Behind(eye, at, Spare(one.Clear), one.Zone);
        }

        /// <summary>How far the names of lands and of cities are read from the camera: what lies far beyond the scale it looks at is a rim of the world, not a place.</summary>
        static float Reach(float d) => 4.5f * d + 0.6f;

        static float TownReach(float d) => 1.6f * d + 0.5f;

        /// <summary>No ground is higher, in steps.</summary>
        const float Highest = 5.5f;

        /// <summary>
        /// True where nearer ground hides a point from the eye (both in the lands' own space): looked up along the line of
        /// sight. The ground may rise so many pixels over that line, or must stay as many below it. Ground of
        /// <paramref name="zone"/> does not count (-1: all does).
        /// </summary>
        bool Behind(Vector3 eye, Vector3 at, float spare, int zone)
        {
            Vector3 way = at - eye;
            float d = FrontierRoot.Distance, far = way.magnitude, step = FrontierLaw.StepHeight * land.Lift, slack = spare * LabelSystem.UiScale / FrontierRoot.PixelsAtOne;
            way /= Mathf.Max(far, 1e-6f);
            // from where the line comes down among the mountains, to the point's own slope: that is no other mountain
            float s = 0.15f * d, end = far - Mathf.Min(0.05f, 0.1f * far), top = Highest * step, fine = Mathf.Max(0.006f, 0.01f * d), coarse = 0.04f + 0.01f * d;
            if (eye.y > top) s = way.y < -1e-5f ? Mathf.Max(s, (top - eye.y) / way.y) : end;
            for (int k = 0; k < 140 && s < end; k++)
            {
                Vector3 p = eye + s * way;
                float stride = coarse;
                int tile = land.TileAt(new Vector2(p.x, p.z), out Vector2 m, out _);
                if (tile >= 0 && land.Tiles[tile].Zone != zone)
                {
                    // the ground without its fine relief is quick to ask; the relief counts only where the two are close
                    float over = Rise(tile, m, false) * step - p.y - slack * s;
                    if (over > 0.25f * step || over > -0.25f * step && Rise(tile, m, true) * step > p.y + slack * s) return true;
                    // short strides where the ground comes near: a ridge is thin
                    stride = Mathf.Clamp(-0.4f * over, fine, coarse);
                }

                s += stride;
            }

            return false;
        }

        /// <summary>What a point is granted: one that was in sight stays so a little longer than it takes to come.</summary>
        static float Spare(bool was) => was ? 14 : 5;

        /// <summary>True where the ground at a place is in sight and nearer slopes leave room for an amount there (<paramref name="ends"/>: how far they may rise into its two ends, in pixels).</summary>
        bool Stands(CameraRig rig, Vector3 eye, Vector3 at, float spare, float ends)
        {
            const float half = 26;
            Vector3 aside = FrontierRoot.Transform.InverseTransformDirection(rig.Cam.transform.right) * (half * LabelSystem.UiScale / FrontierRoot.PixelsAtOne * (at - eye).magnitude);
            return !Behind(eye, at, spare, -1) && !Behind(eye, at - aside, ends, -1) && !Behind(eye, at + aside, ends, -1);
        }

        float Rise(int tile, Vector2 m, bool relief) => FrontierLaw.Shown(land.StepsDrawn(land.Tiles[tile].Zone, FrontierLaw.GroundRank(land.Rank(tile, m, relief).x)));

        // ---------------------------------------------------------------- cities

        /// <summary>A few cities a frame are looked up on the screen; after each round the weightiest that have room get their names.</summary>
        void FindTowns(CameraRig rig, float d)
        {
            if (d >= TownsTo * 1.1f || d < TownsFrom * 0.8f)
            {
                NamesRoom();
                Hide(here);
                return;
            }

            Ride(here);

            Camera cam = rig.Cam;
            float w = cam.pixelWidth, h = cam.pixelHeight, ui = LabelSystem.UiScale;
            Vector3 eye = FrontierRoot.ToFrontier(cam.transform.position);
            int stand = rig.Version + FrontierRoot.Version, looks = 0;
            for (int k = 0; k < 14 && looks < 2; k++)
            {
                Town t = towns[turn];
                Vector3 top = FrontierRoot.WorldGround(t.City.tile, t.Top.x, t.Top.y), p = cam.WorldToScreenPoint(top);
                t.Screen = p;
                // on the screen, and not under the sentence in its corner
                t.Sees = p.z > 0 && p.z < TownReach(d) && p.x > 40 * ui && p.x < w - 40 * ui && p.y > 70 * ui && p.y < h - 60 * ui && (p.x > 620 * ui || p.y < h - 150 * ui);
                if (t.Sees && t.Asked != stand)
                {
                    t.Asked = stand;
                    t.Clear = !Behind(eye, FrontierRoot.ToFrontier(top), Spare(t.Clear), -1);
                    looks++;
                }

                t.Sees &= t.Clear;
                if (++turn < towns.Count) continue;
                turn = 0;
                NamesRoom();
                NameHere(rig, eye, d, ui);
                ChooseTowns(d, ui);
                return;
            }
        }

        /// <summary>The room the lands' names take on the screen, as they were last laid out.</summary>
        void NamesRoom()
        {
            room.Clear();
            // the lands' shades come first
            for (int i = 0; i < lands.Count; i++)
            {
                Rect r = darks[i].Letters;
                if (darks[i].Stands) room.Add(new Rect(r.x - 4, r.y - 4, r.width + 8, r.height + 8));
            }
        }

        /// <summary>How near to its people or its summit a city is where the viewer is, and the greatest distance from which that is asked.</summary>
        const float Around = 0.1f, HereTo = 0.6f;

        readonly Line here = new Line();

        /// <summary>The city <see cref="here"/> names.</summary>
        Town at;

        /// <summary>
        /// Close to a city its summit may stand out of the picture, and a neighbour's name alone would speak for the place: then
        /// its own name comes down the slope, to the first ground in sight on the way from the summit to where the viewer looks.
        /// </summary>
        void NameHere(CameraRig rig, Vector3 eye, float d, float ui)
        {
            Town near = null;
            Vector2 place = default;
            if (Own && d > TownsFrom && d < HereTo && FrontierRoot.True < 0.02f)
            {
                Vector3 foot = Vector3.Lerp(eye, FrontierRoot.Focus, FrontierRuler.InSight);
                int tile = land.TileAt(new Vector2(foot.x, foot.z), out place, out _);
                if (tile >= 0) place /= land.Grow(tile);
                float best = Around * Around;
                foreach (Town t in towns)
                {
                    if (t.City.tile != tile) continue;
                    float off = Mathf.Min((t.Top - place).sqrMagnitude, (new Vector2(t.City.u, t.City.v) - place).sqrMagnitude);
                    if (off >= best) continue;
                    best = off;
                    near = t;
                }
            }

            if (near == null || near.Sees)
            {
                Hide(here);
                return;
            }

            // where it stood before, if that is still a good place, else down from the summit
            bool found = false;
            here.Tile = near.City.tile;
            for (int k = near == at && here.On ? 0 : 1; k <= 16 && !found; k++)
            {
                if (k > 0) here.At = Vector2.Lerp(near.Top, place, k / 16f);
                here.Steps = land.StepsDrawn(land.Tiles[here.Tile].Zone, FrontierLaw.GroundRank(land.Rank(here.Tile, land.Scaled(here.Tile, here.At.x, here.At.y)).x));
                Pin(here);
                found = Look(rig, here) && Mathf.Abs(here.Place.x) < Mathf.Min(560, 0.5f * rig.Cam.pixelWidth / ui - 110) && here.Place.y > LowEdge && here.Place.y < 320 &&
                        !Behind(eye, FrontierRoot.ToFrontier(here.Label.Data), Spare(k == 0), -1);
            }

            if (!found)
            {
                Hide(here);
                return;
            }

            if (!here.On) labels.MarkDirty();
            here.On = true;
            here.Label.Hidden = false;
            Vector2 p = new Vector2(0.5f * rig.Cam.pixelWidth, 0.5f * rig.Cam.pixelHeight) + here.Place * ui;
            float wide = (4.2f * near.City.name.Length + 5) * ui;
            room.Add(Rect.MinMaxRect(p.x - wide, p.y - 12 * ui, p.x + wide, p.y + 12 * ui));
            if (at == near) return;
            at = near;
            labels.SetText(here.Label, near.Label.Text);
        }

        void ChooseTowns(float d, float ui)
        {
            // the greatest first, more of them the closer the camera is
            float near = Mathf.InverseLerp(Mathf.Log(TownsTo), Mathf.Log(1.4f), Mathf.Log(d)), least = Mathf.Lerp(0.97f, 0.3f, near);
            int most = Mathf.RoundToInt(Mathf.Lerp(5, MostTowns, near) * (Own ? 1 : 0.5f)), n = 0;
            foreach (Town t in towns)
            {
                t.On = false;
                t.Label.Color.a = light;
            }

            for (int pass = 0; pass < 2 && n < most; pass++)
            {
                foreach (Town t in towns)
                {
                    // the capital of every land in sight before the second city of any
                    bool first = t.City.weight >= 0.95f;
                    if (n >= most || !t.Sees || t.On || first != (pass == 0) || t.City.weight < least) continue;
                    float wide = (4.2f * t.City.name.Length + 5) * ui;
                    Rect r = Rect.MinMaxRect(t.Screen.x - wide, t.Screen.y + 6 * ui, t.Screen.x + wide, t.Screen.y + 29 * ui);
                    if (Taken(r)) continue;
                    room.Add(r);
                    t.On = true;
                    n++;
                }
            }
        }

        bool Taken(Rect r)
        {
            foreach (Rect o in room)
            {
                if (o.Overlaps(r)) return true;
            }

            return false;
        }

        // ---------------------------------------------------------------- amounts on the lines

        /// <summary>
        /// The ground in sight, sampled in columns away from the viewer: spread evenly over the screen as level ground at the
        /// focus's height would lie on it, and in a few wide steps on toward the viewer below its edge, where a rise close by
        /// stands in the picture and hides the focus.
        /// </summary>
        const int Columns = 13, Rows = 64, NearRows = 14;

        /// <summary>From column to column, and from the screen's middle to the first row, to the first on the screen and to the last (pixels at 1080p).</summary>
        const float ColumnPx = 66, FirstRow = -1300, LowRow = -440, LastRow = 400;

        /// <summary>No row lies further from the focus than so many times its distance from the camera.</summary>
        const float Beyond = 2.5f;

        /// <summary>Distances between which the contour lines have names, and the most of them at once.</summary>
        const float LinesFrom = 0.01f, LinesTo = 3f;

        const int MostLines = 5;

        sealed class Line
        {
            public LabelSpec Label;

            /// <summary>The height it stands at, and the contour line it names (steps).</summary>
            public float Steps, Of;

            public int Tile;

            /// <summary>Its place on the tile, and on the screen when it was last chosen (pixels at 1080p from the middle).</summary>
            public Vector2 At, Place;

            public bool On;
            public float Off;
            public double Dollars;
        }

        /// <summary>How far apart the ground's finer lines stand once the eye sees them well, and where they begin to show (pixels at 1080p).</summary>
        const float Apart = 28, Faint = 20;

        readonly object lineOwner = new object();
        readonly Line[] lines = new Line[10];
        readonly Line[] shores = new Line[3];
        readonly float[] heights = new float[Columns * Rows];

        /// <summary>Where each place stands on the screen (pixels at 1080p from its middle), and how far up it the ground in front of it reaches.</summary>
        readonly Vector2[] spots = new Vector2[Columns * Rows];

        /// <summary>The places of the grid where a word was looked for and found hidden.</summary>
        readonly bool[] shut = new bool[Columns * Rows];

        readonly float[] crests = new float[Columns * Rows];
        readonly Vector2[] places = new Vector2[Columns * Rows];
        readonly int[] tiles = new int[Columns * Rows];

        /// <summary>The slopes and the heights in sight, and how much of the screen each of them fills.</summary>
        readonly float[] slopes = new float[Columns * Rows], slopeRoom = new float[Columns * Rows], levels = new float[Columns * Rows], levelRoom = new float[Columns * Rows];

        readonly float[] shoreColumn = { -1, -1, -1 };

        int sampled = Columns * Rows;
        bool mapped, drawn, named;
        Vector3 mappedFocus;
        float mappedDistance, mappedYaw, mappedPitch, mappedYear, mappedSea = -1, mappedGoal = -1;

        /// <summary>How many steps lie between two named lines, and where the water and the goal stood when they were chosen.</summary>
        float every = 1, namedSea = -1, namedGoal = -1;

        /// <summary>How tall a step must stand on the screen where a line is named, so that the ground draws that line there.</summary>
        float tallest;

        /// <summary>When to look for names once more, because too few were free.</summary>
        float again = float.MaxValue;
        Vector2 gridAhead, gridRight;

        /// <summary>The camera's pitch as the grid was laid, how far the eye is from the screen in its pixels, and the last row's place on it.</summary>
        float gridSin, gridCos, gridEye, gridTop;

        void AddLines()
        {
            List<LabelSpec> specs = new List<LabelSpec>();
            for (int i = 0; i < lines.Length; i++)
            {
                Line l = lines[i] = new Line();
                l.Label = new LabelSpec
                {
                    Text = "$0", Role = LabelRole.Value, SizePx = 14, Priority = 9, Align = TextAlignmentOptions.Center, Fixed = true, Hidden = true, OnTop = true,
                    Color = GraphStyle.Text, OnClick = () => FrontierState.Sea = FrontierLaw.Money(l.Dollars)
                };
                specs.Add(l.Label);
            }

            for (int i = 0; i < shores.Length; i++)
            {
                shores[i] = new Line
                {
                    Label = new LabelSpec
                    {
                        Text = "$0", Role = LabelRole.Name, SizePx = 16, Priority = 19.5f, Align = TextAlignmentOptions.Center, Fixed = true, Hidden = true, OnTop = true,
                        Color = i < 2 ? new Color(0.78f, 0.92f, 1f) : Color.white
                    }
                };
                specs.Add(shores[i].Label);
            }

            here.Label = new LabelSpec
            {
                Text = "a city", Role = LabelRole.Name, SizePx = 14, Priority = 19, Align = TextAlignmentOptions.Center, Fixed = true, Hidden = true, OnTop = true,
                Color = new Color(1f, 0.97f, 0.90f), OnClick = () => FrontierState.Picked = at?.Pick
            };
            specs.Add(here.Label);
            labels.Replace(lineOwner, specs);
        }

        void Lines(CameraRig rig, float d)
        {
            float sea = FrontierRoot.Sea, goal = FrontierRoot.Goal;
            // where the ground is loose, in years that have not happened, it has no lines to name
            bool contours = Own && d < LinesTo && d > LinesFrom && FrontierRoot.True < 0.02f && FrontierGroundLayer.Loose < 0.6f, shore = FrontierRuler.Across < 14 && d > 0.004f && (sea > 0.04f || goal > 0.04f) && FrontierRoot.True < 0.02f;
            if (FrontierRoot.Presence < 0.6f || !contours && !shore)
            {
                ClearLines();
                return;
            }

            drawn = true;
            // wanted again, with the camera where it was: look anew
            if (contours && !named) mapped = false;
            named = contours;
            CameraPose pose = rig.Pose;
            Vector3 focus = FrontierRoot.Focus;
            float world = d / FrontierRoot.PixelsAtOne * LabelSystem.UiScale;
            bool moved = !mapped || (focus - mappedFocus).magnitude > 40 * world || Mathf.Abs(Mathf.Log(d / mappedDistance)) > 0.08f ||
                         Mathf.Abs(Mathf.DeltaAngle(pose.Yaw, mappedYaw)) > 5 || Mathf.Abs(pose.Pitch - mappedPitch) > 4 || Mathf.Abs(FrontierRoot.Year - mappedYear) > 0.6f;
            if (moved && sampled >= heights.Length)
            {
                mapped = true;
                mappedFocus = focus;
                mappedDistance = d;
                mappedYaw = pose.Yaw;
                mappedPitch = pose.Pitch;
                mappedYear = FrontierRoot.Year;
                float yaw = pose.Yaw * Mathf.Deg2Rad, pitch = pose.Pitch * Mathf.Deg2Rad;
                gridAhead = new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw));
                gridRight = new Vector2(gridAhead.y, -gridAhead.x);
                gridSin = Mathf.Sin(pitch);
                gridCos = Mathf.Cos(pitch);
                gridEye = FrontierRoot.PixelsAtOne / LabelSystem.UiScale;
                gridTop = Mathf.Min(LastRow, gridEye * Beyond * gridSin / (1 + Beyond * gridCos));
                sampled = 0;
            }

            bool fresh = false;
            if (sampled < heights.Length)
            {
                int end = Mathf.Min(heights.Length, sampled + 56);
                for (; sampled < end; sampled++) heights[sampled] = StepsAt(Level(sampled / Rows, sampled % Rows), out tiles[sampled], out places[sampled]);

                fresh = sampled >= heights.Length;
                if (fresh)
                {
                    Array.Clear(shut, 0, shut.Length);
                    Project(rig);
                }
            }

            if (sampled >= heights.Length)
            {
                // something else is picked: its ring may stand on an amount
                if (!ReferenceEquals(ringed, FrontierState.Picked)) again = 0;

                // again when the names have taken the room of their new numbers
                if (fresh || Mathf.Abs(sea - mappedSea) > 1e-4f || Mathf.Abs(goal - mappedGoal) > 1e-4f || Time.frameCount - told == 3)
                {
                    mappedSea = sea;
                    mappedGoal = goal;
                    Shore(rig, 0, shore ? sea : 0, 0);
                    Shore(rig, 1, shore && d > 0.4f ? sea : 0, 340);
                    Shore(rig, 2, shore ? goal : 0, 0);
                    foreach (Line l in lines)
                    {
                        if (l.On && AtShore(l.Steps)) Hide(l);
                    }
                }

                // chosen again where the water comes to rest: the lines it left have their names back
                bool rests = Mathf.Abs(FrontierState.Sea - sea) < 2e-3f && Mathf.Abs(FrontierState.Goal - goal) < 2e-3f;
                if (fresh || !contours || rests && (Mathf.Abs(sea - namedSea) > 0.02f || Mathf.Abs(goal - namedGoal) > 0.02f) || GraphTime.Now > again)
                {
                    again = float.MaxValue;
                    namedSea = sea;
                    namedGoal = goal;
                    NameLines(rig, contours);
                }
            }

            foreach (Line l in lines) Ride(l);
            foreach (Line l in shores)
            {
                Ride(l);
                if (l == shores[2]) Tell(l, goal, FrontierState.Goal);
                else Tell(l, sea, FrontierState.Sea);
            }
        }

        /// <summary>Has the water's amount say what the ring says, on its way and at rest.</summary>
        void Tell(Line l, float stands, float asked)
        {
            if (!l.On) return;
            double dollars = FrontierRuler.Dollars(Mathf.Abs(asked - stands) < 1e-3f ? asked : stands);
            if (Math.Abs(l.Dollars - dollars) < 1e-9 * dollars) return;
            l.Dollars = dollars;
            labels.SetText(l.Label, FrontierRuler.Say(dollars));
        }

        /// <summary>Takes every amount off the land.</summary>
        void ClearLines()
        {
            if (!drawn) return;
            foreach (Line l in lines) Hide(l);
            foreach (Line l in shores) Hide(l);
            drawn = mapped = named = false;
            sampled = heights.Length;
        }

        /// <summary>The point of the plane that a column and a row of the grid stand for.</summary>
        Vector2 Level(int column, int row)
        {
            float y = row < NearRows ? Mathf.Lerp(FirstRow, LowRow, (float)row / NearRows) : Mathf.Lerp(LowRow, gridTop, (float)(row - NearRows) / (Rows - 1 - NearRows));
            float ahead = y * mappedDistance / Mathf.Max(gridEye * gridSin - y * gridCos, 1);
            float aside = (column - 0.5f * (Columns - 1)) * ColumnPx * (mappedDistance + ahead * gridCos) / gridEye;
            return new Vector2(mappedFocus.x, mappedFocus.z) + gridRight * aside + gridAhead * ahead;
        }

        /// <summary>Stands the sampled places on the screen. Close to a steep slope its upper parts are far nearer to the eye than the focus is.</summary>
        void Project(CameraRig rig)
        {
            Camera cam = rig.Cam;
            Matrix4x4 eye = cam.projectionMatrix * cam.worldToCameraMatrix * FrontierRoot.Transform.localToWorldMatrix;
            float w = 0.5f * cam.pixelWidth / LabelSystem.UiScale, h = 0.5f * cam.pixelHeight / LabelSystem.UiScale;
            for (int i = 0; i < heights.Length; i++)
            {
                Vector2 at = new Vector2(0, -1e5f);
                if (tiles[i] >= 0)
                {
                    Vector3 p = land.PointAt(tiles[i], places[i], heights[i]);
                    Vector4 q = eye * new Vector4(p.x, p.y, p.z, 1);
                    if (q.w > 1e-6f) at = new Vector2(q.x / q.w * w, q.y / q.w * h);
                }

                spots[i] = at;
                crests[i] = i % Rows == 0 ? at.y : Mathf.Max(crests[i - 1], at.y);
            }
        }

        float StepsAt(Vector2 p, out int tile, out Vector2 m)
        {
            tile = land.TileAt(p, out m, out _);
            return tile < 0 ? -1 : land.StepsDrawn(land.Tiles[tile].Zone, FrontierLaw.GroundRank(land.Rank(tile, m).x));
        }

        /// <summary>True under the water, and where its shore or the goal's names the height itself.</summary>
        bool AtShore(float level)
        {
            float near = Mathf.Min(0.6f * every, 0.12f);
            return FrontierRoot.Sea > 0.04f && level < FrontierRoot.Sea + near || FrontierRoot.Goal > 0.04f && Mathf.Abs(level - FrontierRoot.Goal) < near;
        }

        void Hide(Line l)
        {
            if (l.On)
            {
                l.Off = GraphTime.Now;
                labels.MarkDirty();
            }

            l.On = false;
            l.Label.Hidden = true;
        }

        /// <summary>Keeps a shown amount on its place while the land breathes with the zoom and the years.</summary>
        void Ride(Line l)
        {
            if (l.On) Pin(l);
        }

        void Pin(Line l)
        {
            Vector3 at = FrontierRoot.ToWorld(land.PointAt(l.Tile, l.At * land.Grow(l.Tile), l.Steps));
            if ((at - l.Label.Data).sqrMagnitude < 1e-14f) return;
            l.Label.Data = at;
            labels.MarkDirty();
        }

        /// <summary>
        /// Looks through the sampled ground for a place on a height: between two steps of a column that lie on either side of
        /// it, in sight of the camera, where the line runs across the view. The nearest to the focus wins; a place kept from
        /// before (its column <paramref name="keep"/>) wins over a slightly nearer one. It stands <paramref name="apart"/> to
        /// either side of <paramref name="from"/> (pixels from the middle); <paramref name="among"/> keeps it in order with the
        /// contour names shown. The grid is coarse: the best place is looked for on the ground itself, and the next one if a
        /// nearer slope hides the word there after all.
        /// </summary>
        bool Crossing(CameraRig rig, float level, float from, float apart, float keep, bool among, out int found, out float part)
        {
            Vector3 eye = FrontierRoot.ToFrontier(rig.Cam.transform.position);
            for (int look = 0; look < 4; look++)
            {
                if (!Nearest(rig, level, from, apart, keep, among, out found, out part)) return false;
                part = Refined(found, part, level);
                Vector3 at = land.PointAt(tiles[found], Vector2.Lerp(places[found], places[found + 1], part), level);
                // the water is as high on every slope: a neighbour's edge in the word says nothing wrong
                if (among ? Stands(rig, eye, at, Spare(false), -6) : !Behind(eye, at, Spare(false), -1)) return true;
                shut[found] = true;
            }

            found = -1;
            part = 0;
            return false;
        }

        bool Nearest(CameraRig rig, float level, float from, float apart, float keep, bool among, out int found, out float part)
        {
            found = -1;
            part = 0;
            Line beside = among ? Next(level) : null;
            float best = among ? 560 : 800, edge = 0.5f * rig.Cam.pixelWidth / LabelSystem.UiScale - 60;
            for (int c = 0; c < Columns; c++)
            {
                for (int r = 0; r + 1 < Rows; r++)
                {
                    int i = c * Rows + r;
                    float a = heights[i], b = heights[i + 1];
                    if (tiles[i] < 0 || tiles[i] != tiles[i + 1] || shut[i] || a < level == b < level) continue;
                    if (among && Mathf.Abs(spots[i + 1].y - spots[i].y) < tallest * Mathf.Abs(b - a)) continue;
                    float t = Mathf.InverseLerp(a, b, level);
                    Vector2 p = Vector2.Lerp(spots[i], spots[i + 1], t);
                    // what stands nearer to the viewer hides what lies behind it
                    if (p.y < LowEdge || p.y > HighEdge || Mathf.Abs(p.x) > edge || Mathf.Abs(p.x - from) < apart || crests[i] > p.y + 6) continue;
                    if (AtRing(p.x, p.y) || InRoom(rig, p.x, p.y, among ? 34 : 62) || among && Clashes(level, p.x, p.y)) continue;
                    // facing the viewer rather than on the far slope, off the very middle, nearer rather than farther, and where the
                    // line goes on in sight to either side of the word
                    int sides = (Goes(c - 1, r, level, p.y) ? 1 : 0) + (Goes(c + 1, r, level, p.y) ? 1 : 0);
                    float cost = 0.55f * Mathf.Abs(p.x) + (p.y > 0 ? 1.1f : 0.8f) * Mathf.Abs(p.y) + (Mathf.Abs(p.x) < 80 && Mathf.Abs(p.y) < 40 ? 120 : 0) + (sides == 2 ? 0 : sides == 1 ? 110 : 220) + (b < a ? 60 : 0) -
                                 (Mathf.Abs(c - keep) < 0.5f ? 90 : 0) + (beside != null ? 0.4f * Mathf.Abs(p.x - beside.Place.x) : 0);
                    // a word with an end on a nearer mountain would name that one, and one with both ends there does
                    bool west = c > 0 && Covered(i - Rows, r, p.y), east = c + 1 < Columns && Covered(i + Rows, r, p.y);
                    if (west && east) continue;
                    if (west || east) cost += 280;
                    if (cost >= best) continue;
                    best = cost;
                    found = i;
                    part = t;
                }
            }

            return found >= 0;
        }

        /// <summary>The name that stands on the line next to a height: amounts read best as a ladder on one slope.</summary>
        Line Next(float level)
        {
            Line next = null;
            foreach (Line l in lines)
            {
                if (l.On && (next == null || Mathf.Abs(l.Of - level) < Mathf.Abs(next.Of - level))) next = l;
            }

            return next;
        }

        /// <summary>True when a line goes on through the next column, in sight and about as high on the screen as here.</summary>
        bool Goes(int column, int row, float level, float y)
        {
            if (column < 0 || column >= Columns) return false;
            for (int r = Mathf.Max(0, row - 7), end = Mathf.Min(Rows - 2, row + 7); r <= end; r++)
            {
                int i = column * Rows + r;
                float a = heights[i], b = heights[i + 1];
                if (tiles[i] < 0 || tiles[i] != tiles[i + 1] || a < level == b < level) continue;
                float there = Mathf.Lerp(spots[i].y, spots[i + 1].y, Mathf.InverseLerp(a, b, level));
                if (Mathf.Abs(there - y) < 42 && crests[i] <= there + 6) return true;
            }

            return false;
        }

        /// <summary>True where ground some way nearer to the viewer hides a word so far up the screen.</summary>
        bool Covered(int i, int row, float y) => row >= Near && crests[i - Near] > y + 4;

        const int Near = 3;

        /// <summary>True on top of another line's name, beside it, or where a smaller amount would stand over a greater one not far off.</summary>
        bool Clashes(float level, float x, float y)
        {
            foreach (Line l in lines)
            {
                if (!l.On) continue;
                float dx = Mathf.Abs(l.Place.x - x), dy = y - l.Place.y;
                if (dx < 90 && Mathf.Abs(dy) < 30 || dx < 260 && Mathf.Abs(dy) < 18 || dx < 420 && (level - l.Of) * dy < 0) return true;
            }

            return ByShore(x, y);
        }

        /// <summary>Where the ring round the picked thing stands (pixels at 1080p from the middle of the screen); far off when there is none.</summary>
        Vector2 ring = Nowhere;

        static readonly Vector2 Nowhere = new Vector2(1e5f, 1e5f);

        /// <summary>What <see cref="ring"/> goes round.</summary>
        Pick ringed;

        void FindRing(CameraRig rig)
        {
            ringed = FrontierState.Picked;
            ring = Nowhere;
            if (ringed == null || ringed.Tile < 0) return;
            Vector3 s = rig.Cam.WorldToScreenPoint(ringed.World);
            if (s.z > 0) ring = new Vector2(s.x - 0.5f * rig.Cam.pixelWidth, s.y - 0.5f * rig.Cam.pixelHeight) / LabelSystem.UiScale;
        }

        /// <summary>True where the ring round the picked thing would stand on an amount.</summary>
        bool AtRing(float x, float y) => Mathf.Abs(ring.x - x) < 52 && Mathf.Abs(ring.y - y) < 26;

        /// <summary>True on top of the water's or the goal's amount, or beside it.</summary>
        bool ByShore(float x, float y)
        {
            foreach (Line l in shores)
            {
                float dx = Mathf.Abs(l.Place.x - x), dy = Mathf.Abs(l.Place.y - y);
                if (l.On && (dx < 110 && dy < 28 || dx < 220 && dy < 18)) return true;
            }

            return false;
        }

        /// <summary>The heights on the screen between which amounts stand, in pixels at 1080p from its middle: clear of the bars.</summary>
        const float LowEdge = -400, HighEdge = 390;

        /// <summary>How tall a step stands, in pixels at 1080p, where the ground begins to draw a line: whole steps always, a tenth or a hundredth once they part.</summary>
        static float Tall(float of)
        {
            float part = 1;
            while (part > 2e-4f && Mathf.Abs(of / part - Mathf.Round(of / part)) > 0.02f) part *= 0.1f;
            return part > 0.5f ? 0 : Faint / part;
        }

        /// <summary>True while the ground still draws the line at a shown amount.</summary>
        bool Drawn(Line l)
        {
            float need = 0.7f * Tall(l.Of), best = 50, tall = need;
            for (int i = 0; need > 0 && i + 1 < heights.Length; i++)
            {
                if (i % Rows == Rows - 1 || tiles[i] != l.Tile || tiles[i + 1] != l.Tile || heights[i] < l.Steps == heights[i + 1] < l.Steps) continue;
                float away = Mathf.Abs(spots[i].x - l.Place.x) + Mathf.Abs(0.5f * (spots[i].y + spots[i + 1].y) - l.Place.y);
                if (away >= best) continue;
                best = away;
                tall = Mathf.Abs(spots[i + 1].y - spots[i].y) / Mathf.Max(1e-6f, Mathf.Abs(heights[i + 1] - heights[i]));
            }

            return tall >= need;
        }

        /// <summary>How tall a step stands on the screen at the focus, in pixels at 1080p.</summary>
        float StepPx(CameraRig rig) =>
            FrontierRoot.PixelsAtOne / (FrontierRoot.Distance * LabelSystem.UiScale) * FrontierLaw.StepHeight * land.Lift * Mathf.Cos(rig.Pose.Pitch * Mathf.Deg2Rad);

        /// <summary>True where a name stands already, or so near on either side; a place of the sampled ground, in pixels from the focus.</summary>
        bool InRoom(CameraRig rig, float x, float y, float side)
        {
            Camera cam = rig.Cam;
            float ui = LabelSystem.UiScale;
            Vector2 p = new Vector2(0.5f * cam.pixelWidth + x * ui, 0.5f * cam.pixelHeight + y * ui);
            foreach (Rect r in room)
            {
                if (p.x > r.xMin - side * ui && p.x < r.xMax + side * ui && p.y > r.yMin - 18 * ui && p.y < r.yMax + 18 * ui) return true;
            }

            return false;
        }

        /// <summary>How far between two samples the ground itself reaches a height.</summary>
        float Refined(int i, float part, float level)
        {
            Vector2 a = places[i], b = places[i + 1];
            int tile = tiles[i];
            bool rising = heights[i] < level;
            float lo = 0, hi = 1, t = part;
            for (int k = 0; k < 7; k++)
            {
                float h = land.StepsDrawn(land.Tiles[tile].Zone, FrontierLaw.GroundRank(land.Rank(tile, Vector2.Lerp(a, b, t)).x));
                if (h < level == rising) lo = t;
                else hi = t;
                t = 0.5f * (lo + hi);
            }

            return t;
        }

        /// <summary>Puts an amount on a crossing.</summary>
        void Set(Line l, int i, float part, float level)
        {
            l.Tile = tiles[i];
            l.At = Vector2.Lerp(places[i], places[i + 1], part) / land.Grow(l.Tile);
            l.Steps = level;
            l.On = true;
            l.Label.Hidden = false;
            labels.MarkDirty();
        }

        void Shore(CameraRig rig, int n, float level, float apart)
        {
            Line l = shores[n];
            // the second amount keeps its distance from the first
            float from = apart > 0 && shores[0].On ? shores[0].Place.x : 0;
            if (level < 0.04f || !Crossing(rig, level, from, apart, shoreColumn[n], false, out int i, out float part))
            {
                Hide(l);
                shoreColumn[n] = -1;
                return;
            }

            shoreColumn[n] = i / Rows;
            Set(l, i, part, level);
            Pin(l);
            Look(rig, l);
        }

        /// <summary>Reads where a line's name stands on the screen; false behind the camera.</summary>
        static bool Look(CameraRig rig, Line l)
        {
            Vector3 s = rig.Cam.WorldToScreenPoint(l.Label.Data);
            l.Place = new Vector2(s.x - 0.5f * rig.Cam.pixelWidth, s.y - 0.5f * rig.Cam.pixelHeight) / LabelSystem.UiScale;
            return s.z > 0;
        }

        void NameLines(CameraRig rig, bool wanted)
        {
            float now = GraphTime.Now;
            FindRing(rig);
            if (!wanted)
            {
                foreach (Line l in lines) Hide(l);
                return;
            }

            // how steep the ground in sight stands on the screen decides which lines are far enough apart to be named, and the
            // height that fills the middle of the picture is where the names begin
            float low = 99, high = -99;
            int n = 0, m = 0;
            for (int i = 0; i + 1 < heights.Length; i++)
            {
                if (i % Rows == Rows - 1 || tiles[i] < 0 || tiles[i + 1] < 0 || heights[i] < 0 || heights[i + 1] < 0) continue;
                float x = Mathf.Abs(spots[i].x), y = Mathf.Abs(spots[i].y);
                if (x > 700 || y > 480 || crests[i] > spots[i].y + 6) continue;
                float fills = Mathf.Abs(spots[i + 1].y - spots[i].y);
                slopes[n] = Mathf.Abs(heights[i + 1] - heights[i]) / Mathf.Max(1, fills);
                slopeRoom[n++] = Mathf.Min(fills, 200);
                low = Mathf.Min(low, Mathf.Min(heights[i], heights[i + 1]));
                high = Mathf.Max(high, Mathf.Max(heights[i], heights[i + 1]));
                if (x > 300 || y > 240) continue;
                levels[m] = 0.5f * (heights[i] + heights[i + 1]);
                levelRoom[m++] = Mathf.Min(fills, 200);
            }

            float before = every;
            every = 1;
            if (n > 0)
            {
                // the ground draws whole steps, and their tenths, hundredths and so on once those stand apart (FrGround.shader)
                float tall = 1 / Mathf.Max(Middle(slopes, slopeRoom, n), 1e-6f);
                for (float part = 0.1f; part > 1e-4f && part * tall >= Apart; part *= 0.1f) every = part;
                if (every < 1 && every * tall < 1.6f * Apart) every *= 2;
            }

            if (FrontierRoot.Distance > 1) high = Mathf.Min(high, 3.5f);
            int first = Mathf.Max(1, Mathf.CeilToInt(low / every)), last = Mathf.FloorToInt(high / every);
            int centre = Mathf.RoundToInt((m > 0 ? Middle(levels, levelRoom, m) : 0.5f * (low + high)) / every);
            float perStep = StepPx(rig);
            Vector3 eye = FrontierRoot.ToFrontier(rig.Cam.transform.position);
            int kept = 0;
            foreach (Line l in lines)
            {
                if (!l.On) continue;
                // one that still stands well stays where it is, unless the picture is about other heights by now
                float at = l.Of / every;
                bool stays = kept < MostLines && Look(rig, l) && !AtShore(l.Steps) && Mathf.Abs(at - Mathf.Round(at)) < 0.02f && Mathf.Abs(at - centre) < 6.5f && before < 2.5f * every && every < 2.5f * before;
                if (stays && Mathf.Abs(l.Place.x) < 520 && l.Place.y > LowEdge && l.Place.y < HighEdge && !ByShore(l.Place.x, l.Place.y) && !AtRing(l.Place.x, l.Place.y) && Drawn(l) &&
                    Stands(rig, eye, FrontierRoot.ToFrontier(l.Label.Data), Spare(true), 4)) kept++;
                else Hide(l);
            }

            for (int k = 0; k < 24 && kept < MostLines; k++)
            {
                // from the height in the middle of the picture outward, up and down in turn
                int at = centre + ((k & 1) == 0 ? k / 2 : -(k + 1) / 2);
                if (at < first || at > last) continue;
                float of = at * every, level = of;
                double dollars = FrontierLaw.Dollars(of);
                if (Mathf.Abs(of - Mathf.Round(of)) < 0.01f * every)
                {
                    // a whole step bears the round amount's name: at that amount's own height while the two are one to the eye,
                    // and on the line itself close up, where they are a hundredth apart at most ($99,000 is $100,000 here)
                    double even = Math.Pow(10, Mathf.RoundToInt(of) + 3);
                    bool one = Mathf.Abs(FrontierLaw.Money(even) - of) * perStep < 9;
                    if (one || of > 1.5f && every > 0.009f) dollars = even;
                    if (one) level = FrontierLaw.Money(even);
                }

                bool there = AtShore(level);
                foreach (Line l in lines) there |= l.On && Mathf.Abs(l.Of - of) < 0.02f * every;
                if (there) continue;
                tallest = Tall(of);
                if (!Crossing(rig, level, 0, 0, -1, true, out int i, out float part)) continue;
                Line free = null;
                foreach (Line l in lines)
                {
                    if (!l.On && now - l.Off > 0.4f) free = l;
                }

                if (free == null)
                {
                    // on a fast flight all of them are still fading out: look again once they have
                    again = now + 0.2f;
                    break;
                }

                Set(free, i, part, level);
                Ride(free);
                free.On = false;
                if (!Look(rig, free) || Clashes(level, free.Place.x, free.Place.y))
                {
                    free.Label.Hidden = true;
                    continue;
                }

                free.On = true;
                free.Of = of;
                free.Dollars = dollars;
                int digits = every > 0.09f ? 2 : every > 0.009f ? 3 : 4;
                labels.SetText(free.Label, FrontierRuler.Say(dollars, digits));
                // the lights of gold ground are brighter than those of blue: a lighter word on a darker shade
                float gold = Mathf.InverseLerp(2.5f, 3, level);
                free.Label.Color = Color.Lerp(new Color(0.84f, 0.90f, 1f), new Color(1f, 0.97f, 0.90f), gold);
                darkOf[free.Label].Most = Mathf.Lerp(0.86f, 0.95f, gold);
                kept++;
            }

            labels.MarkDirty();
        }

        /// <summary>The value in the middle of the first <paramref name="n"/>, each counted by its share.</summary>
        static float Middle(float[] values, float[] shares, int n)
        {
            Array.Sort(values, shares, 0, n);
            float all = 0, sum = 0;
            for (int i = 0; i < n; i++) all += shares[i];
            for (int i = 0; i < n; i++)
            {
                sum += shares[i];
                if (2 * sum >= all) return values[i];
            }

            return n > 0 ? values[n - 1] : 0;
        }

        // ---------------------------------------------------------------- cards

        /// <summary>"1.1 billion", "24 million", "350,000".</summary>
        static string People(double n)
        {
            CultureInfo c = CultureInfo.InvariantCulture;
            if (n >= 1e9) return (n / 1e9).ToString("0.#", c) + " billion";
            if (n >= 1e6) return (n / 1e6).ToString(n >= 1e7 ? "0" : "0.#", c) + " million";
            return Math.Round(n / 1000).ToString("N0", c) + ",000";
        }

        Card LandCard(Pick pick)
        {
            if (pick.Zone < 0) return null;
            FrontierLand.ZoneFacts z = land.Zones[pick.Zone];
            float year = FrontierRoot.Year;
            bool measured = Mathf.Abs(year - FrontierLand.BaseYear) < 0.5f;
            string about = measured ? "" : "≈";
            double grown = land.Income(z.Index, year), middle = z.median * grown, mean = z.mean * grown;
            Card card = new Card
            {
                Title = z.name, Subtitle = about + People(1000 * land.Population(z.Index, year)) + " people",
                Text = "The average is " + (mean / middle).ToString("0.#", CultureInfo.InvariantCulture) + " times what the middle adult owns: the few at the top pull it up.",
                Source = measured ? "Wealth: WID.world, 2025. Billionaires: Forbes, March 2026." : "Assumed: fortunes grow with income per person; the shares stay as in 2025.",
                Accent = FrontierLaw.People
            };
            card.Row("The middle adult owns", about + FrontierRuler.Say(middle, 2));
            card.Row("The average", about + FrontierRuler.Say(mean, 2));
            card.Row("The richest hundredth holds", Mathf.RoundToInt(z.top1) + "%", z.top1 / 100, FrontierLaw.Capital);
            card.Row(measured ? "Billionaires" : "Billionaires in 2026", ((int)z.billionaires).ToString("N0", CultureInfo.InvariantCulture), float.NaN, FrontierLaw.Capital);
            int tile = pick.Tile >= 0 ? pick.Tile : z.Tiles[0];
            foreach (Spot s in Spots)
            {
                if (s.Zone == z.id && pick.Tile < 0) tile = TileOf(s.Tile);
            }

            float half = land.Tiles[tile].half * land.Grow(tile);
            if (FrontierRoot.Distance > 1.6f * half)
            {
                Vector2 c = land.Centre(tile);
                card.Button("Go closer", () => Approach(new Vector3(c.x, 0.12f, c.y - 0.1f * half), Nearer(2.4f * half, 1.1f * half), 36));
            }

            return card;
        }

        Card CityCard(Pick pick)
        {
            if (!(pick.Data is FrontierLand.City c)) return null;
            FrontierLand.ZoneFacts z = land.Zones[pick.Zone];
            Vector2 summit = Summit(c);
            float top = FrontierLaw.GroundRank(land.Rank(c.tile, land.Scaled(c.tile, summit.x, summit.y)).x);
            double high = land.Wealth(z.Index, top);
            string about = Mathf.Abs(FrontierRoot.Year - FrontierLand.BaseYear) < 0.5f ? "" : "≈";
            Card card = new Card
            {
                Title = c.name, Subtitle = z.name,
                Text = "The land climbs here to " + about + FrontierRuler.Say(high, 2) + ": 1 in " + SeaShares.Rounded(Math.Pow(10, top)) + " adults of " + Within(z.name) + " owns more.",
                Source = "Height: the land's wealth curve (WID.world, 2025), laid where its nights are brightest. Fortunes: Forbes, March 2026.",
                Accent = FrontierLaw.Capital
            };
            int seats = 0;
            double held = 0;
            string first = null;
            foreach (FrontierLand.Rich r in land.Summit)
            {
                if (r.seat != c.name) continue;
                first ??= r.name;
                held += r.bn;
                seats++;
            }

            if (seats > 0)
            {
                card.Row("Of the world's 40 richest", seats.ToString(CultureInfo.InvariantCulture), seats / 40f, FrontierLaw.Capital);
                card.Row("They own", FrontierRuler.Say(held * 1e9, 2), float.NaN, FrontierLaw.Capital);
                card.Row("The richest", first, float.NaN, FrontierLaw.Capital);
            }

            card.Row("The middle adult of " + Within(z.name), about + FrontierRuler.Say(z.median * land.Income(z.Index, FrontierRoot.Year), 2));
            if (FrontierRoot.Distance > 0.12f)
            {
                card.Button("Go closer", () =>
                {
                    float to = Nearer(0.4f, 0.08f);
                    Approach(Settled(land.Point(c.tile, land.Scaled(c.tile, summit.x, summit.y)), to), to, 28);
                });
            }

            return card;
        }

        /// <summary>How close the next press of "Go closer" comes: the first distance, then the second, then half as far each time.</summary>
        static float Nearer(float first, float second)
        {
            float d = FrontierRoot.Distance;
            return d > 1.3f * first ? first : d > 1.3f * second ? second : Mathf.Max(0.5f * d, 0.003f);
        }

        /// <summary>
        /// A place on the ground where it will stand once the camera is that close. The land settles as one comes nearer
        /// (FrontierRoot.Tick), so a flight to where it stands now would end in the air above it, among the companies.
        /// </summary>
        Vector3 Settled(Vector3 at, float distance)
        {
            float close = Mathf.InverseLerp(Mathf.Log(0.3f), Mathf.Log(8f), Mathf.Log(distance));
            at.y *= Mathf.Lerp(0.34f, 1.3f, Mathf.Pow(close, 2.6f)) / Mathf.Max(land.Lift, 1e-3f);
            return at;
        }

        /// <summary>Flies to a place of the frontier and keeps the direction one looks in.</summary>
        static void Approach(Vector3 at, float distance, float pitch)
        {
            CameraRig rig = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            if (rig == null) return;
            CameraPose pose = rig.Pose;
            pose.Target = FrontierRoot.ToWorld(at);
            pose.Distance = distance;
            pose.Pitch = pitch;
            rig.FlyTo(pose, 1.8f);
        }

        /// <summary>"the United States", "India".</summary>
        static string Within(string name) => name == "United States" || name == "European Union" || name == "Middle East" ? "the " + name : name;
    }
}
