using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using UnityEngine;
using Why.Causes;
using Why.Director;
using Why.Laws;
using Why.Life;
using Debug = UnityEngine.Debug;

namespace Why.Matter
{
    /// <summary>
    /// What our own matter once was: everything there is, the galaxy, the cloud that fell in, the Sun, the Earth, a village, one of us. Each floats as an icon at
    /// mid distance over the fan of the blades, above the blade of its own size or close to it (<see cref="SpaceChain"/> finds the places), and from each a thin
    /// line leads to the inner curve, to the moment our own matter was that (<see cref="SpaceLeads"/>). The size drawn is for the eye; the size written under the
    /// name and the moment the line leads to are measured. On the curve itself, small and at their true times, lie the cloud the Sun came from, the disc with the
    /// Sun in its middle, and the first Earth: there one sees what our own matter became.
    /// </summary>
    public sealed class MatterBodiesLayer : GraphLayer
    {
        public override int Order => 8;
        public override IEnumerable<string> RequiredTexts => new[] { MatterLayer.DataPath };

        /// <summary>From the largest size to the smallest; after them what lies on our own line, and what rides along.</summary>
        enum Look
        {
            Sky,
            Web,
            Galaxy,
            Nebula,
            Planets,
            Rocky,
            Sun,
            Earth,
            YoungEarth,
            Village,
            You,

            /// <summary>On our own line, small: the cloud, the disc, the Sun, and the Earth just formed, where Theia strikes it.</summary>
            FirstCloud,
            FirstDisc,
            FirstSun,
            FirstEarth,
            Moon
        }

        /// <summary>A body in a view: its radius in pixels at 1080p from the view's own camera, how far that camera looks down on its
        /// plane (degrees; 90 from straight above its pole) and how it leans to the side.</summary>
        readonly struct Spot
        {
            public readonly string View;
            public readonly Look Look;
            public readonly float Px, Above, Roll;

            public Spot(string view, Look look, float px, float above, float roll = 0)
            {
                View = view;
                Look = look;
                Px = px;
                Above = above;
                Roll = roll;
            }
        }

        static readonly Spot[] Spots =
        {
            new Spot("overview", Look.Sky, 34, 40),
            new Spot("overview", Look.Web, 36, 40, 14),
            new Spot("overview", Look.Galaxy, 38, 32, 20),
            new Spot("overview", Look.Nebula, 30, 32, -6),
            new Spot("overview", Look.Rocky, 30, 33),
            new Spot("overview", Look.Sun, 24, 20),
            new Spot("overview", Look.Earth, 24, 22, 16),
            new Spot("overview", Look.Village, 27, 38),
            new Spot("overview", Look.You, 27, 10),
            new Spot("overview", Look.Moon, 6, 14),
            new Spot("overview", Look.FirstDisc, 19, 38, -6),
            new Spot("overview", Look.FirstSun, 7, 20),

            new Spot("cosmos", Look.Sky, 62, 42),
            new Spot("cosmos", Look.Web, 62, 40, -6),
            new Spot("cosmos", Look.Galaxy, 66, 32, 12),
            new Spot("cosmos", Look.Nebula, 52, 32, -6),
            new Spot("cosmos", Look.Rocky, 48, 33),
            new Spot("cosmos", Look.Sun, 36, 20),
            new Spot("cosmos", Look.YoungEarth, 34, 22, 16),
            new Spot("cosmos", Look.FirstDisc, 32, 36, -6),
            new Spot("cosmos", Look.FirstSun, 11, 20),
            new Spot("cosmos", Look.FirstEarth, 8, 22, 16),

            new Spot("stars", Look.Nebula, 80, 32, -6),
            new Spot("stars", Look.Planets, 62, 33),
            new Spot("stars", Look.Rocky, 66, 33),
            new Spot("stars", Look.Sun, 54, 20),
            new Spot("stars", Look.YoungEarth, 50, 22, 16),
            new Spot("stars", Look.Moon, 13, 14),
            new Spot("stars", Look.FirstCloud, 46, 28, -6),
            new Spot("stars", Look.FirstDisc, 40, 28),
            new Spot("stars", Look.FirstSun, 20, 20),
            new Spot("stars", Look.FirstEarth, 20, 22, 16),

            new Spot("earth", Look.Rocky, 74, 33),
            new Spot("earth", Look.Sun, 62, 20),
            new Spot("earth", Look.YoungEarth, 78, 22, 16),
            new Spot("earth", Look.Moon, 27, 12),
            new Spot("earth", Look.FirstCloud, 34, 28, -6),
            new Spot("earth", Look.FirstSun, 15, 20),
            new Spot("earth", Look.FirstEarth, 20, 22, 16)
        };

        /// <summary>What a view leaves its icons of the screen as it is: worked out from where the view's own camera sees our line, its names and the river of people, and
        /// from where the title, the key and the drawing of the rules stand.</summary>
        SpaceChain.Room RoomOf(string view, in WarpState warp, in CameraPose pose)
        {
            (int wide, int high) = Picture;
            bool tall = ScreenLayout.IsPortrait;
            float unit = UiFactory.CanvasScale, px = LabelSystem.UiScale;
            SpaceChain.Room room = new SpaceChain.Room { Wide = wide, High = high, Ui = px };
            WarpState w = warp;
            CameraPose p = pose;
            Vector2 See(float u, float y = GraphStyle.MatterY) => SpaceChain.Project(GraphWarp.ToWorld(u, y, 0, w), p, wide, high);

            // the title and the buttons
            room.Clear.Add(tall ? new Rect(0, high - TallTitle * unit, wide, TallTitle * unit) : new Rect(0, high - Title.y * unit, Title.x * unit, Title.y * unit));
            if (!tall) room.Clear.Add(Rect.MinMaxRect(wide - Buttons.x * unit, high - Buttons.y * unit, wide, high));
            if (view == "overview")
            {
                room.Keep = tall ? room.Part(0.03f, 0.30f, 0.97f, 0.9f) : room.Part(0.03f, 0.36f, 0.96f, 0.95f);
                // the clock's face is empty but for its few names, and the river of people has the right side
                Vector2[] face = new Vector2[48];
                for (int i = 0; i < face.Length; i++) face[i] = See(Mathf.Lerp(1, DeepTime.NowArc, i / (face.Length - 1f)));
                room.Areas.Add(face);
                Vector2 bang = See(1);
                room.Words.Add(new Rect(bang.x + (MatterLayer.BesideTheBang.x - 4) * px, bang.y + (MatterLayer.BesideTheBang.y - 12) * px, 84 * px, 24 * px));
                Vector3 foot = GraphWarp.ToWorld(GraphWarp.BasePath.HandoffArc, 0, 0, warp), outward = GraphWarp.NormalAt(GraphWarp.BasePath.HandoffArc, warp),
                    down = (GraphWarp.ToWorld(DeepTime.NowArc, 0, 0, warp) - foot).normalized;
                Vector2[] river = new Vector2[River.Length];
                for (int i = 0; i < river.Length; i++) river[i] = SpaceChain.Project(foot + down * River[i].x + outward * River[i].y, p, wide, high);
                room.Areas.Add(river);
            }
            else
            {
                room.Keep = tall ? room.Part(0.01f, view == "cosmos" ? 0.185f : 0.2f, 0.99f, 0.91f) : room.Part(0.02f, 0.14f, 0.98f, 0.93f);
                if (view == "cosmos" && !tall)
                {
                    // the ladder of the first moments beside the Big Bang
                    Vector2 bang = See(1);
                    room.Clear.Add(Rect.MinMaxRect(bang.x - Ladder.x * px, bang.y + 22 * px, bang.x - 6 * px, bang.y + Ladder.y * px));
                }

                // on a tall screen the names of our line's moments stand to the right of it, where the icons are, off what lies on it
                List<Rect> names = new List<Rect>();
                if (CausesLayer.Current != null) CausesLayer.Current.NamesIn(warp, pose, wide, high, r => OnLineCovers(r, view, w, p, wide, high), names);
                foreach (Rect name in names) room.Words.Add(new Rect(name.x - Aside * px, name.y - Aside * px, name.width + 2 * Aside * px, name.height + 2 * Aside * px));
                if (view == "earth" && LifeNames.Begins is Vector3 begins)
                {
                    Vector2 at = SpaceChain.Project(GraphWarp.ToWorld(begins.x, begins.y, begins.z, warp), p, wide, high) + (Vector3)LifeNames.BesideTheBeginning * px;
                    room.Words.Add(new Rect(at.x - 4 * px, at.y - 11 * px, 98 * px, 22 * px));
                }
            }

            RootsLayer.Keeps(ViewPresets.Get(view), warp, pose, room.Clear, room.Ways);
            ImpactorLayer.Falls(view, warp, pose, wide, high, room.Ways);
            if (view == "overview") room.Clear.Add(CausePanel.StartRoom(warp, pose));
            // how the blades are to be read
            Rect sentence = SpaceNames.Room(view, SpaceLaw.For(view, warp), warp, pose, wide, high);
            if (sentence.width > 0) room.Clear.Add(sentence);
            return room;
        }

        /// <summary>So far the icons and their lines keep off the names beside our line (px at 1080p): a little farther than <see cref="Covers"/> asks for, so that each name finds
        /// free the place that was kept for it.</summary>
        const float Aside = 6;

        /// <summary>Whether something that lies on our own line in a view meets a part of its picture (pixels from the bottom left).</summary>
        bool OnLineCovers(Rect r, string view, in WarpState warp, in CameraPose pose, float wide, float high)
        {
            float scale = Standing.Narrow * high / 1080f, px = LabelSystem.UiScale;
            foreach (Body body in bodies)
            {
                Spot spot = OnLine(body.Look) ? Array.Find(Spots, s => s.View == view && s.Look == body.Look) : default;
                if (spot.Px <= 0) continue;
                Vector2 at = SpaceChain.Project(GraphWarp.ToWorld(LiesAt(body, view), GraphStyle.MatterY, 0, warp), pose, wide, high);
                if (Meets(r, at, Oval(body.Look, spot, spot.Px * scale, px))) return true;
            }

            return false;
        }

        /// <summary>The room of a body on the screen: half its breadth and half its height (pixels), with a little air.</summary>
        static Vector2 Oval(Look look, Spot spot, float radius, float px)
        {
            radius = radius * Edge(look) + 4 * px;
            return new Vector2(radius, Mathf.Max(Flat(look) ? radius * Mathf.Sin(spot.Above * Mathf.Deg2Rad) : radius, 8 * px));
        }

        /// <summary>Whether a box and an oval meet.</summary>
        static bool Meets(Rect r, Vector2 middle, Vector2 half)
        {
            Vector2 off = new Vector2(Mathf.Max(r.xMin - middle.x, 0, middle.x - r.xMax) / half.x, Mathf.Max(r.yMin - middle.y, 0, middle.y - r.yMax) / half.y);
            return off.sqrMagnitude < 1;
        }

        /// <summary>What the title and its two lines take of the screen (canvas units), what the buttons beside it take, and how far down the head of a tall screen reaches.</summary>
        static readonly Vector2 Title = new Vector2(560, 104), Buttons = new Vector2(370, 64);
        const float TallTitle = 104;

        /// <summary>The ladder of the first moments: how far it reaches to the left of the Big Bang and over it (px at 1080p).</summary>
        static readonly Vector2 Ladder = new Vector2(268, 226);

        /// <summary>The outline of the river of people in "Everything": how far down the branch from where that begins, and how far out (world units).</summary>
        static readonly Vector2[] River = { new Vector2(-1, 0), new Vector2(-1.05f, 2.2f), new Vector2(2.15f, 3.45f), new Vector2(5.3f, 3.9f), new Vector2(7.4f, 5.9f), new Vector2(8, 0) };

        /// <summary>Lies on our own line, at its own time, instead of floating over the fan.</summary>
        static bool OnLine(Look look) => look is Look.FirstCloud or Look.FirstDisc or Look.FirstSun or Look.FirstEarth;

        /// <summary>
        /// When our own matter was that (years ago), where the data says it: the start of the item, the Holocene for a village (matter.json has no date for the first
        /// village; the source of that epoch says that its steady climate made farming, and so villages, possible), the first people for one of us.
        /// </summary>
        static double WasYa(Look look, MatterBand band, List<MatterEpoch> epochs)
        {
            switch (look)
            {
                case Look.Rocky or Look.FirstDisc: return EpochYa(epochs, "solar_system_forms", 4.568e9);
                case Look.Village: return EpochYa(epochs, "holocene", 11_700);
                case Look.You: return SpaceLaw.PeopleYa;
                case Look.FirstEarth: return EpochYa(epochs, "earth_accretion", SpaceLaw.EarthYa);
                case Look.Sky: return MatterLayout.AgeYears;
                default: return band != null ? band.Item.StartYa : SpaceLaw.EarthYa;
            }
        }

        /// <summary>At which moment (years ago) a view shows our own matter as that: there a body on our own line lies, and the line of an icon ends. When it was that, or began to be
        /// (<see cref="WasYa"/>); but where the whole curve is in the picture the first Sun stands in the middle of its disc, and in Early Earth both Earths belong where
        /// Theia strikes.</summary>
        static double MomentYa(Look look, string view, Func<Look, double> was) => look switch
        {
            Look.FirstSun when view is "overview" or "cosmos" => was(Look.FirstDisc),
            Look.FirstEarth or Look.YoungEarth when view == "earth" => StruckYa,
            _ => was(look)
        };

        float LiesAt(Body body, string view) => DeepTime.Arc(MomentYa(body.Look, view, look => (bodies.Find(b => b.Look == look) ?? body).BornYa));

        /// <summary>In Early Earth the first Earth stands where Theia is about to strike it, a little before the Moon came of that.</summary>
        public const double StruckYa = 4.508e9;

        /// <summary>Which icons a view shows, by the key of the thing, and at which arc the line of each ends.</summary>
        public static IEnumerable<(string view, string thing, float u)> Ends(MatterFile file)
        {
            MatterLayout layout = MatterLayout.Build(file);
            foreach (Spot spot in Spots)
            {
                if (OnLine(spot.Look) || spot.Look == Look.Moon) continue;
                double ya = MomentYa(spot.Look, spot.View, look => WasYa(look, ItemOf(look) is string item ? layout.Find(item) : null, file.Epochs));
                yield return (spot.View, BladeOf(spot.Look) ?? BetweenOf(spot.Look), DeepTime.Arc(ya));
            }
        }

        static double EpochYa(List<MatterEpoch> epochs, string id, double otherwise)
        {
            foreach (MatterEpoch epoch in epochs)
                if (epoch.Id == id) return epoch.Ya;
            return otherwise;
        }

        /// <summary>How near the pointer has to come to the line of an icon, and the least radius a body on our own line answers with (px at 1080p).</summary>
        const float LeadPx = 7, LeastPx = 9;

        /// <summary>The icon a look falls on first, if any, or else the one whose line runs under the pointer.</summary>
        public static bool Under(CameraRig rig, Vector2 pointer, out SpaceShell thing)
        {
            thing = null;
            if (current == null || rig == null || rig.Cam == null) return false;
            Camera cam = rig.Cam;
            Ray look = cam.ScreenPointToRay(pointer);
            float nearest = float.MaxValue;
            Body found = null;
            foreach (Body body in current.bodies)
            {
                if (!body.Now.HasValue || body.Alpha < 0.5f) continue;
                Vector3 middle = body.Place.position;
                bool flat = Flat(body.Look);
                Vector3 across = flat ? body.Turn * Vector3.up : look.direction;
                float lean = Vector3.Dot(look.direction, across);
                if (Mathf.Abs(lean) < 1e-3f) continue;
                float far = Vector3.Dot(middle - look.origin, across) / lean, reach = Mathf.Max(body.Drawn, (OnLine(body.Look) ? LeastPx * LabelSystem.UiScale : 0) / Mathf.Max(rig.PixelsPerUnit(middle), 1e-3f));
                // (of those that lie in one another on our own line the smallest is meant)
                bool inside = found != null && OnLine(body.Look) && OnLine(found.Look), before = inside ? body.Drawn < found.Drawn : far < nearest;
                if (far <= 0 || !before || (look.GetPoint(far) - middle).sqrMagnitude > reach * reach) continue;
                nearest = far;
                found = body;
            }

            if (found == null)
            {
                float least = LeadPx * LabelSystem.UiScale;
                foreach (Body body in current.bodies)
                {
                    if (!body.Now.HasValue || !body.Leads || body.Alpha < 0.5f) continue;
                    Vector3 a = cam.WorldToScreenPoint(body.Start), b = cam.WorldToScreenPoint(body.End);
                    if (a.z <= 0 || b.z <= 0) continue;
                    float off = SpaceChain.FromSegment(pointer, a, b);
                    if (off >= least) continue;
                    least = off;
                    found = body;
                }
            }

            thing = found?.Shell;
            return found != null;
        }

        /// <summary>The thing whose name a label is, or null.</summary>
        public static SpaceShell Named(LabelSpec label)
        {
            if (current == null || label == null) return null;
            foreach (Body body in current.bodies)
                if (body.Name == label) return body.Shell;

            return null;
        }

        /// <summary>The icon of a thing in the open view, or null; for the Moon, which does not wait, the Earth it goes round.</summary>
        static Body IconOf(SpaceShell thing)
        {
            if (current == null) return null;
            foreach (Body body in current.bodies)
                if (body.Shell == thing && body.Now.HasValue && !OnLine(body.Look)) return body.Look == Look.Moon ? current.earth : body;

            return null;
        }

        /// <summary>What the icon of a thing and its name take of the screen (pixels from the lower left); nothing where the view has none.</summary>
        public static Rect OnScreen(CameraRig rig, SpaceShell thing)
        {
            Body body = IconOf(thing);
            if (body == null) return default;
            Vector3 at = rig.Cam.WorldToScreenPoint(body.Place.position);
            float r = body.Drawn * Edge(body.Look) * rig.PixelsPerUnit(body.Place.position);
            Rect icon = new Rect(at.x - r, at.y - r, 2 * r, 2 * r), name = body.Name != null ? GraphRoot.Instance.Labels.Where(body.Name) : default;
            return name.width <= 0 ? icon : Rect.MinMaxRect(Mathf.Min(icon.xMin, name.xMin), Mathf.Min(icon.yMin, name.yMin), Mathf.Max(icon.xMax, name.xMax), Mathf.Max(icon.yMax, name.yMax));
        }

        /// <summary>What belongs in the picture when one comes nearer to a thing: its icon with the room of its name, and the place on our line that it leads to. Returns
        /// the icon's radius; 0 where the view has none.</summary>
        public static float Around(SpaceShell thing, List<Vector3> into)
        {
            Body body = IconOf(thing);
            if (body == null) return 0;
            Transform eye = GraphRoot.Instance.Rig.Cam.transform;
            Vector3 at = body.Place.position;
            float r = 1.6f * body.Drawn;
            into.Add(at + eye.right * r);
            into.Add(at - eye.right * r);
            into.Add(at + eye.up * r);
            into.Add(at - eye.up * r);
            into.Add(body.End);
            return body.Drawn;
        }

        /// <summary>Whether something that lies on our own line in the open view has any of a place of the screen (pixels from the bottom left).</summary>
        public static bool LiesOn(Rect r)
        {
            CameraRig rig = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            if (current == null || rig == null) return false;
            foreach (Body body in current.bodies)
            {
                if (!body.Now.HasValue || !OnLine(body.Look)) continue;
                Vector3 place = GraphWarp.ToWorld(body.Was, GraphStyle.MatterY, 0), at = rig.Cam.WorldToScreenPoint(place);
                if (at.z > 0 && Meets(r, at, Oval(body.Look, body.Now.Value, body.ToRadius * rig.PixelsPerUnit(place), LabelSystem.UiScale))) return true;
            }

            return false;
        }

        /// <summary>Whether an icon of the open view, the way of its moon or the line that leads from it has any of a place of the screen (pixels from the bottom left):
        /// asked by what looks for room beside our own line. Icons count where they are going to stand. For what flies by, only the icons that float over the fan.</summary>
        public static bool Covers(Rect r, bool floating = false)
        {
            Camera cam = GraphRoot.Instance != null && GraphRoot.Instance.Rig != null ? GraphRoot.Instance.Rig.Cam : null;
            if (current == null || cam == null) return false;
            float px = LabelSystem.UiScale;
            foreach (Body body in current.bodies)
            {
                if (!body.Now.HasValue || body.Look == Look.Moon || !body.Leads && (floating || body.Alpha <= 0)) continue;
                Vector3 place = body.Leads ? SpaceChain.At(SpaceLaw.Now, body.To.Size, body.To.S, body.To.High) : GraphWarp.ToWorld(body.Was, GraphStyle.MatterY, 0);
                Vector3 at = cam.WorldToScreenPoint(place);
                if (at.z <= 0) continue;
                Vector2 oval = Oval(body.Look, body.Now.Value, body.ToRadius * GraphRoot.Instance.Rig.PixelsPerUnit(place), px);
                if (Meets(r, at, oval)) return true;
                if (body == current.earth && current.moon?.Now != null)
                {
                    float moon = oval.x * current.moon.Now.Value.Px / body.Now.Value.Px;
                    if (Meets(r, at, new Vector2(MoonWay * oval.x + moon, 0.35f * oval.x + moon))) return true;
                }

                if (!body.Leads || floating) continue;
                Vector3 end = cam.WorldToScreenPoint(GraphWarp.ToWorld(body.Was, GraphStyle.MatterY, 0));
                if (end.z > 0 && SpaceChain.Runs(at, end, r.center, 0.5f * r.size + 3 * px * Vector2.one)) return true;
            }

            return !floating && ImpactorLayer.FallsOver(r);
        }

        /// <summary>Whether the icon of a thing of another size stands in a place of the screen: a number there would be read as its size.</summary>
        public static bool AnotherBeside(Rect r, double size)
        {
            CameraRig rig = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            if (current == null || rig == null || rig.Cam == null) return false;
            foreach (Body body in current.bodies)
            {
                if (!body.Now.HasValue || !body.Leads || body.Shell == null || Math.Abs(body.Shell.Size - size) < 0.5) continue;
                Vector3 place = SpaceChain.At(SpaceLaw.Now, body.To.Size, body.To.S, body.To.High), at = rig.Cam.WorldToScreenPoint(place);
                if (at.z > 0 && Meets(r, at, Oval(body.Look, body.Now.Value, body.ToRadius * rig.PixelsPerUnit(place), LabelSystem.UiScale))) return true;
            }

            return false;
        }

        /// <summary>Grows whenever the icons of a view got their places.</summary>
        public static int Version { get; private set; }

        static MatterBodiesLayer current;
        static string popTarget;

        static bool MatchesPop(Look look)
        {
            if (string.IsNullOrEmpty(popTarget)) return false;
            switch (popTarget)
            {
                case "galaxy":
                case "milkyway":
                case "milky_way": return look == Look.Galaxy;
                case "solar":
                case "solarsystem":
                case "solar_system": return look == Look.Rocky || look == Look.Sun || look == Look.FirstDisc || look == Look.FirstSun || look == Look.Planets;
                case "earth": return look == Look.Earth || look == Look.YoungEarth || look == Look.FirstEarth;
                default: return false;
            }
        }

        void OnDestroy()
        {
            places?.Stop();
            if (current != this) return;
            current = null;
            leads.Destroy();
            FastFlight.Reset();
        }

        /// <summary>The views in which a body stands for an item of the red layer: the item's own name stays away there.</summary>
        public static string[] StandsIn(string item)
        {
            List<string> views = new List<string>();
            foreach (Spot spot in Spots)
                if (ItemOf(spot.Look) == item && !views.Contains(spot.View)) views.Add(spot.View);

            return views.ToArray();
        }

        /// <summary>The blade each body stands on, or null where it lies between two.</summary>
        static string BladeOf(Look look) => look switch
        {
            Look.Sky => "everything",
            Look.Web => "supercluster",
            Look.Galaxy => "milky_way",
            Look.Nebula or Look.FirstCloud => "cloud",
            Look.Rocky => "rocky",
            Look.Sun or Look.FirstSun => "sun",
            Look.Village => "village",
            Look.You => "you",
            _ => null
        };

        /// <summary>The thing of those between the blades that a body is, where it is not on a blade.</summary>
        static string BetweenOf(Look look) => look switch
        {
            Look.Planets or Look.FirstDisc => "solar_system",
            Look.Moon => "moon",
            _ => "earth"
        };

        /// <summary>How wide a body truly is (log10 of the metres): as the data has it, where it has none as said here. It floats over the
        /// blade of this size or close to it.</summary>
        static double SizeOf(Look look, SpaceShell shell, MatterBand band) => look switch
        {
            Look.Moon => SpaceShells.Moon.Size,
            Look.You => SpaceLaw.PersonSize,
            _ => band != null ? band.Size : shell.Size
        };

        /// <summary>The item of the red layer a body is, or null where the data has none.</summary>
        static string ItemOf(Look look) => look switch
        {
            Look.Sky => "universe",
            Look.Web => "virgo_supercluster",
            Look.Galaxy => "milky_way",
            Look.Nebula or Look.FirstCloud => "solar_nebula",
            Look.Planets or Look.FirstDisc => "other_planets",
            Look.Sun or Look.FirstSun => "sun",
            Look.Moon => "moon",
            Look.Rocky or Look.Village or Look.You => null,
            _ => "earth"
        };

        /// <summary>A thing drawn in one plane, to be looked down on: the others are balls.</summary>
        static bool Flat(Look look) => look is not (Look.Sun or Look.FirstSun or Look.Earth or Look.YoungEarth or Look.FirstEarth or Look.Moon or Look.You);

        /// <summary>How far out its rim lies, in its own radius.</summary>
        static float Edge(Look look) => look switch
        {
            Look.Sky or Look.Web => 1.09f,
            Look.Galaxy or Look.Nebula or Look.Planets => 1.04f,
            Look.Rocky => 1.12f, // the splinters of the belt stand out
            Look.Village => 1.08f,
            Look.Sun => 1.12f,
            Look.You => 1.07f,
            _ => 1.03f
        };

        /// <summary>The size of a body's name, and the radius below which a body goes without one.</summary>
        const float NamePx = 16, NamelessPx = 20;

        /// <summary>The Moon's way round the Earth, in Earth radii (its true distance would be sixty), and a round of it.</summary>
        const float MoonWay = 1.95f, MoonSeconds = 34;
        const double MoonYa = 4.51e9;

        /// <summary>So near the Earth's middle (Earth radii to the side) the Moon goes without its name: behind the Earth, where the name
        /// would run over its face, and before it, where it would come upon the Earth's own.</summary>
        const float HidBehind = 1.5f, HidBefore = 0.6f;

        /// <summary>Turns a second.</summary>
        const float EarthSpin = 1f / 40, SunSpin = 1f / 90, MoonSpin = 1f / 60;

        /// <summary>A body stands this many of its radii before the shells behind it.</summary>
        const float Lift = 1.1f;

        /// <summary>A name lies so far from the eye, in shares of the way to its body: no disc beside it hides a letter.</summary>
        const float Forward = 0.7f;

        /// <summary>An icon that is pointed at, or its line, is drawn so much larger; how fast it takes the light and lets go.</summary>
        const float Pointed = 0.1f, PointSpeed = 6;

        const float Ease = 2.6f, FadeSpeed = 2f;

        /// <summary>On a flight from one view to another, as shares of its time: the old view's bodies go out where they stand, then nothing
        /// of them is there while the picture moves under them, and the new ones come up one after the other, the last as the camera arrives.</summary>
        const float GoneBy = 0.2f, ComesFrom = 0.6f, ComesOver = 0.26f, Grows = 0.14f;

        /// <summary>While the graph grows: a body kindles in the soft light ahead of the growing edge (at this share of its width) and rides out so far behind the
        /// edge of its blade (units of the path); just born it has this share of its size, once the edge has gone so far on.</summary>
        const float Kindles = 0.7f, RidesBehind = 0.15f, Seed = 0.34f, SeedBy = 0.9f;

        sealed class Body
        {
            public Look Look;

            /// <summary>What it is called and, on a blade, which; how wide it truly is; and the band of matter it is (null where the data
            /// has none).</summary>
            public SpaceShell Shell;
            public double Size;
            public MatterBand Band;

            /// <summary>When our own matter was that, or began to be (years ago), and the arc at which the open view shows it as that: there its line ends, and there one
            /// on our line lies. Whether it has a line at all.</summary>
            public double BornYa;
            public float Was;
            public bool Leads;

            /// <summary>Where its line begins (a flat one's on its rim, a round one's in its middle) and ends in the world, and how much it is pointed at (0 to 1).</summary>
            public Vector3 Start, End;
            public float Lit;

            /// <summary>How much of it is there as an icon over the fan, and how much of its line is drawn (0 to 1).</summary>
            public float Floats, Line;

            public int Id;
            public FacetMesh Facets, Finer;

            /// <summary>One of us is a head with the mind in it, as everywhere (Heads/Head.cs); its facets are only the dusk behind.</summary>
            public Head Head;

            /// <summary>Its ball cut coarse (320 facets), and cut fine for where it stands large (1,280).</summary>
            public Mesh Coarse, Fine;
            public MeshFilter Cut;
            public Transform Place, Frame;
            public MeshRenderer Renderer;
            public Material Material;

            /// <summary>Its name in each view that has it (a label keeps the side it is written on), and the one of this view.</summary>
            public readonly Dictionary<string, LabelSpec> Names = new Dictionary<string, LabelSpec>();
            public LabelSpec Name;

            /// <summary>The thing's own anchor, on our line.</summary>
            public Anchor Thing;

            /// <summary>The view's spot (null: not in this view) and its radius in world units there.</summary>
            public Spot? Now;
            public SpaceChain.Place To;
            public float ToRadius;

            /// <summary>At the start of a flight: how much of it was there, where on the screen and how large (pixels, depth); and its place
            /// in the order in which the new view's come up.</summary>
            public float WasThere, WasPx, Turnup;
            public Vector3 From;

            /// <summary>Where it floats now: over the blade of which size, how many e-folds out on it, how high; its radius, that drawn, how much of it there is.</summary>
            public double Over;
            public float S, High, Radius, Drawn, Alpha;
            public Quaternion Turn = Quaternion.identity;
        }

        static readonly int SpinId = Shader.PropertyToID("_Spin"), LightId = Shader.PropertyToID("_Light"),
            AtId = Shader.PropertyToID("_At"), FrontId = Shader.PropertyToID("_WhyReveal"), LiftId = Shader.PropertyToID("_Lift");

        readonly List<Body> bodies = new List<Body>();
        readonly SpaceLeads leads = new SpaceLeads();

        /// <summary>Where the icons of each view float, by look.</summary>
        SpacePlaces places;
        string lastView;
        bool travels;
        float fromDistance;
        readonly ViewNames names = new ViewNames();
        ViewWatch watch;
        MatterLayout layout;
        Body earth, sun, moon;
        DirectorMode director;
        bool moonHid;
        Vector3 eyeRight = Vector3.right;
        Quaternion look = Quaternion.identity;

        public override void Prepare(GraphContext ctx)
        {
            Stopwatch sw = Stopwatch.StartNew();
            MatterFile file = MatterFile.Parse(ctx.Text(MatterLayer.DataPath), out _);
            if (file == null) return; // MatterLayer says why
            layout = MatterLayout.Build(file);
            if (layout.IsEmpty) return;

            int facets = 0;
            List<SpaceShell> blades = SpaceShells.All(layout), between = SpaceShells.Between(layout);
            between.Add(SpaceShells.Moon);
            foreach (Look look in (Look[])Enum.GetValues(typeof(Look)))
            {
                string item = ItemOf(look), blade = BladeOf(look);
                SpaceShell shell = blade != null ? blades.Find(x => x.Key == blade) : between.Find(x => x.Key == BetweenOf(look));
                if (shell == null) continue;
                MatterBand band = item != null ? layout.Find(item) : null;
                Body body = new Body
                {
                    Look = look, Shell = shell, Size = SizeOf(look, shell, band), Band = look == Look.Moon ? layout.Find("earth") : band, Leads = !OnLine(look) && look != Look.Moon,
                    Facets = new FacetMesh()
                };
                body.Id = band != null ? band.Id : shell.Id;
                body.BornYa = WasYa(look, band, file.Epochs);
                float id = body.Id;
                switch (look)
                {
                    case Look.Sky: MatterBodies.Sky(body.Facets, id, 8); break;
                    case Look.Web: MatterBodies.Web(body.Facets, id, 24); break;
                    case Look.Galaxy: MatterBodies.Galaxy(body.Facets, id, 7); break;
                    case Look.Nebula: MatterBodies.Nebula(body.Facets, id, 5); break;
                    case Look.Planets: MatterBodies.Planets(body.Facets, id, 12); break;
                    case Look.Rocky: MatterBodies.Rocky(body.Facets, id, 21); break;
                    case Look.Sun:
                        MatterBodies.Sun(body.Facets, id, 3, 2);
                        MatterBodies.Sun(body.Finer = new FacetMesh(), id, 3, 3);
                        break;
                    case Look.Earth:
                        MatterBodies.World(body.Facets, id, WorldFace.Today, 1, 2);
                        MatterBodies.World(body.Finer = new FacetMesh(), id, WorldFace.Today, 1, 3);
                        break;
                    case Look.YoungEarth:
                        MatterBodies.World(body.Facets, id, WorldFace.Young, 2, 2);
                        MatterBodies.World(body.Finer = new FacetMesh(), id, WorldFace.Young, 2, 3);
                        break;
                    case Look.Village: MatterBodies.Village(body.Facets, id, 3); break;
                    case Look.You: MatterBodies.Dusk(body.Facets, id, 9); break;
                    case Look.FirstCloud or Look.FirstDisc or Look.FirstSun or Look.FirstEarth: break; // the same thing once more (Twin)
                    default: MatterBodies.World(body.Facets, id, WorldFace.Moon, 4, 2); break;
                }

                foreach (Spot spot in Spots)
                {
                    if (spot.Look != look || OnLine(look) || spot.Px < NamelessPx) continue;
                    LabelSpec label = new LabelSpec
                    {
                        Text = look == Look.Moon ? shell.Name : SpaceNames.Lines(shell.Name, shell.Width), Fixed = true, Priority = 60, SizePx = NamePx, Color = ViewNames.Bright,
                        Ids = IdRange.Single(body.Id), Hidden = true, Glance = FirstGlance.Rank(shell.Name), OnClick = () => SpacePointer.Pick(shell)
                    };
                    names.Watch(ctx, label);
                    body.Names[spot.View] = label;
                }

                facets += body.Facets.Facets + (body.Finer?.Facets ?? 0);
                bodies.Add(body);
                if (look == Look.Sun) sun = body;
                if (look == Look.Moon) moon = body;
            }

            Debug.Log($"[Why] MatterBodiesLayer.Prepare {sw.ElapsedMilliseconds} ms: {bodies.Count} bodies, {facets} triangles");
        }

        /// <summary>What one on our own line is cut like.</summary>
        static Look Twin(Look look) => look switch
        {
            Look.FirstCloud => Look.Nebula,
            Look.FirstDisc => Look.Planets,
            Look.FirstSun => Look.Sun,
            _ => Look.YoungEarth
        };

        /// <summary>The anchor of the item it is: the Moon stands by the Earth's shell but is a thing of its own.</summary>
        static string ThingOf(Body body) => "matter:" + ItemOf(body.Look);

        public override void Upload(GraphContext ctx)
        {
            foreach (Body body in bodies)
            {
                if (body.Names.Count > 0 && body.Band != null && body.Look != Look.Moon && Anchors.TryGet(ThingOf(body), out Anchor thing)) body.Thing = thing;
                body.Material = FacetMesh.Material(Queue(body.Look, true));
                if (body.Material == null) return;
                Dress(body);
                Bounds bounds = new Bounds(Vector3.zero, Vector3.one * 6);
                body.Coarse = OnLine(body.Look) ? bodies.Find(b => b.Look == Twin(body.Look)).Coarse : body.Facets.ToMesh("Body" + body.Look, bounds);
                body.Fine = body.Finer?.ToMesh("Body" + body.Look + " fine", bounds);
                body.Renderer = AddMesh("Body" + body.Look, body.Coarse, body.Material);
                body.Cut = body.Renderer.GetComponent<MeshFilter>();
                body.Place = body.Renderer.transform;
                body.Frame = new GameObject("Frame" + body.Look).transform;
                body.Frame.SetParent(body.Place.parent, false);
                body.Place.SetParent(body.Frame, false);
                body.Renderer.enabled = false;
                body.Facets = body.Finer = null;
                if (body.Look != Look.You) continue;
                body.Head = new Head(body.Frame.parent, "man", PeoplesData.Blue, Queue(Look.You, true) + 1, "You at the end of the way") { Id = body.Id, Lives = true };
            }

            names.ShadeWith(AddMesh, "NamesOfBodies", GraphMaterials.QueueMatter + 2, MatterBodies.NameShade);
            leads.Build(AddMesh);
            ctx.Labels.Obstacles.Add(InTheWay);
            current = this;
            popTarget = null;
            Frontier.FrontierShots.Setting("popicon", v => popTarget = string.IsNullOrWhiteSpace(v) || v == "none" || v == "0" ? null : v.Trim().ToLowerInvariant());
            places = new SpacePlaces(Views, Search);
            FastFlight.Reset();
        }

        /// <summary>How each body takes the light and moves.</summary>
        static void Dress(Body body)
        {
            Material m = body.Material;
            bool flat = Flat(body.Look);
            m.SetFloat(LiftId, Lift);
            if (body.Look == Look.You) m.SetFloat("_ZWrite", 0);
            // a ball of many small facets shows their edges hardly at all, or it becomes a net
            if (!flat && body.Look != Look.You) m.SetVector("_Edge", new Vector4(1.15f, 0.022f, 0.55f, 0.07f));
            m.SetFloat(SpinId, body.Look switch
            {
                Look.Earth or Look.YoungEarth or Look.FirstEarth => EarthSpin,
                Look.Sun or Look.FirstSun => SunSpin,
                Look.Moon => MoonSpin,
                _ => 0
            });
            // flat things are painted in the order they are made: what lies in a plane would only fight for the depth (what stands up out of it
            // hides what is behind it)
            bool stands = body.Look == Look.Village;
            if (flat && !stands) m.SetFloat("_ZWrite", 0);
            // a light runs outward through the galaxy and the cloud, and down the threads of the web
            m.SetVector("_Run", flat && !stands && body.Look is not (Look.Planets or Look.FirstDisc) ? new Vector4(0.09f, 0.8f, 0, 0.55f) : new Vector4(0, 0, 0, 0));
            if (flat) m.SetFloat("_Self", 0.7f);
            if (body.Look is Look.Sun or Look.FirstSun)
            {
                m.SetFloat("_Self", 0.85f);
                m.SetVector("_Boil", new Vector4(0.34f, 0.28f, 0, 0));
            }

            // lava in the seams of the young Earth
            if (body.Look is Look.YoungEarth or Look.FirstEarth)
            {
                m.SetColor("_Crack", new Color(1.5f, 0.30f, 0.07f));
                m.SetVector("_Run", new Vector4(0.16f, 0.7f, 0, 0.6f));
            }
        }

        /// <summary>Where a ball stands larger than this many pixels across the middle, it is cut four times finer.</summary>
        const float FinePx = 100;

        /// <summary>
        /// Sets a body down as it stands now. A flat screen draws a ball toward its edge as an egg that points away from the middle; there it is drawn as much
        /// narrower, so that it looks as round as in the middle.
        /// </summary>
        static void Set(Body body, Vector3 at, Camera cam)
        {
            Vector3 ahead = cam.transform.forward, sight = (at - cam.transform.position).normalized;
            float straight = Mathf.Clamp(Vector3.Dot(ahead, sight), 0.5f, 1);
            Vector3 off = ahead - sight * straight;
            bool egg = !Xr.XrSession.Active && off.sqrMagnitude > 1e-6f;
            Quaternion frame = egg ? Quaternion.FromToRotation(Vector3.right, off) : Quaternion.identity;
            body.Frame.SetPositionAndRotation(at, frame);
            body.Frame.localScale = new Vector3(egg ? straight : 1, 1, 1);
            body.Place.localRotation = Quaternion.Inverse(frame) * body.Turn;
            body.Place.localScale = Vector3.one * body.Drawn;
        }

        /// <summary>Far to near; the Moon passes behind the Earth and before it. One of us stands where the river of people begins, and
        /// is drawn over it: the smallest of all, and the one that is looked for.</summary>
        static int Queue(Look look, bool front) => look == Look.You ? GraphMaterials.QueueHumans + 60 : GraphMaterials.QueueMatter + 4 + (look switch
        {
            Look.FirstCloud => -1,
            Look.Sky or Look.Web or Look.Galaxy or Look.Nebula or Look.Planets or Look.Rocky or Look.Village or Look.FirstDisc => 0,
            Look.Sun or Look.FirstSun => 1,
            Look.Moon => front ? 4 : 2,
            _ => 3
        });

        /// <summary>Sets every body on its way to its place in the view, sized for the view's own camera.</summary>
        public override void OnFocus(ViewPreset preset)
        {
            if (layout == null || preset == null) return;
            names.OnFocus(preset);
            SpaceLaw.Head(preset);
            WarpState warp = preset.Warp();
            CameraPose pose = preset.Pose();
            look = Standing.Look(pose);
            string view = ViewNames.Like(preset);
            if (director == null && GraphRoot.Instance != null && GraphRoot.Instance.TourActive)
                foreach (GraphModule module in GraphRoot.Instance.Modules)
                    if (module is DirectorMode found) director = found;
            eyeRight = Quaternion.Euler(0, pose.Yaw, 0) * Vector3.right;
            Body before = earth;
            earth = null;

            Camera cam = GraphRoot.Instance != null && GraphRoot.Instance.Rig != null ? GraphRoot.Instance.Rig.Cam : null;
            // a flight to another view: the old icons go out where they stand, the new ones grow as the camera arrives
            CameraRig flight = GraphRoot.Instance != null ? GraphRoot.Instance.Rig : null;
            travels = lastView != null && view != lastView && preset.Id != "lens" && cam != null && !Xr.XrSession.Active && flight != null && flight.Flying;
            if (travels)
            {
                fromDistance = flight.Pose.Distance;
                foreach (Body body in bodies)
                {
                    body.WasThere = body.Renderer != null ? body.Alpha : 0;
                    if (body.WasThere <= 0) continue;
                    body.From = cam.WorldToScreenPoint(body.Place.position);
                    body.WasPx = body.Drawn * flight.PixelsPerUnit(body.Place.position);
                }
            }

            lastView = view;
            Lay(view, preset, warp, pose);
            earth ??= before; // a view without an Earth: the old one carries the Moon while both go out
        }

        /// <summary>Gives every body of a view its place: over the fan as it was found (none yet: it comes when it is), or on our own line.</summary>
        void Lay(string view, ViewPreset preset, in WarpState warp, in CameraPose pose)
        {
            Vector3 ahead = look * Vector3.forward;
            SpaceChain.Place[] chain = places.Of(view);
            foreach (Body body in bodies)
            {
                body.Now = null;
                body.Was = LiesAt(body, view);
                if (body.Name != null) body.Name.Hidden = true;
                body.Names.TryGetValue(view, out body.Name);
                foreach (Spot spot in Spots)
                {
                    if (spot.View != view || spot.Look != body.Look) continue;
                    if (body.Look == Look.Moon)
                    {
                        body.Now = spot;
                        break;
                    }

                    SpaceChain.Place place = OnLine(body.Look) ? new SpaceChain.Place { Screen = Vector3.forward } : chain != null ? chain[(int)body.Look] : default;
                    if (place.Screen.z <= 0) break;
                    body.Now = spot;
                    body.To = place;
                    Vector3 at = OnLine(body.Look) ? GraphWarp.ToWorld(body.Was, GraphStyle.MatterY, 0, warp)
                        : GraphWarp.OnPath(SpaceLaw.Ahead.Along(place.Size, place.S), SpaceLaw.Ahead.Outward(place.S), GraphStyle.MatterY + place.High, warp);
                    float depth = pose.Distance + Vector3.Dot(at - pose.Target, ahead);
                    body.ToRadius = spot.Px * Standing.Narrow * depth * 2 * Mathf.Tan(CameraRig.FieldOfView * 0.5f * Mathf.Deg2Rad) / 1080f;
                    if (body.Look is Look.Earth or Look.YoungEarth) earth = body;
                    break;
                }
            }

            // the largest first, as they are made
            int stand = 0;
            foreach (Body body in bodies)
                if (body.Now.HasValue && body.Look != Look.Moon && !OnLine(body.Look)) stand++;
            int turn = 0;
            foreach (Body body in bodies)
            {
                if (!body.Now.HasValue) continue;
                body.Turnup = stand > 1 ? Mathf.Min(turn, stand - 1) / (float)(stand - 1) : 0;
                if (body.Look != Look.Moon && !OnLine(body.Look)) turn++;
            }

            if (moon?.Now != null && earth != null) moon.ToRadius = earth.ToRadius * moon.Now.Value.Px / earth.Now.Value.Px;
            Version++;
        }

        /// <summary>The places of the open view have just been found: its icons light up there, or glide there from where they were.</summary>
        void Found()
        {
            ViewPreset preset = GraphRoot.Instance.CurrentPreset;
            Body before = earth;
            earth = null;
            Lay(ViewNames.Like(preset), preset, preset.Warp(), preset.Pose());
            earth ??= before;
        }

        /// <summary>The breadth of a letter of a name, about (px at 1080p).</summary>
        const float LetterPx = 8.5f;

        /// <summary>The views in which icons float.</summary>
        public static readonly string[] Views = { "overview", "cosmos", "stars", "earth" };

        /// <summary>The breadth and height of the picture (pixels).</summary>
        static (int wide, int high) Picture
        {
            get
            {
                Camera cam = GraphRoot.Instance != null && GraphRoot.Instance.Rig != null ? GraphRoot.Instance.Rig.Cam : null;
                return cam != null ? (cam.pixelWidth, cam.pixelHeight) : (Screen.width, Screen.height);
            }
        }

        /// <summary>What the search for the places of a view's icons needs, gathered on the main thread; the search itself runs on another.</summary>
        Func<CancellationToken, SpaceChain.Place[]> Search(string view)
        {
            ViewPreset own = ViewPresets.Get(view);
            float scale = Standing.Narrow * Picture.high / 1080f, letter = 0.5f * LetterPx * LabelSystem.UiScale;
            List<SpaceChain.Body> all = new List<SpaceChain.Body>();
            List<Look> looks = new List<Look>();
            Spot rides = Array.Find(Spots, s => s.View == view && s.Look == Look.Moon);
            foreach (Body body in bodies)
                foreach (Spot spot in Spots)
                {
                    if (spot.View != view || spot.Look != body.Look || !body.Leads) continue;
                    float across = spot.Px * scale;
                    bool mooned = rides.Px > 0 && body.Look is Look.Earth or Look.YoungEarth;
                    all.Add(new SpaceChain.Body
                    {
                        Size = body.Size, ToU = LiesAt(body, view), Radius = across * Edge(body.Look), Height = across * Edge(body.Look) * (Flat(body.Look) ? Mathf.Sin(spot.Above * Mathf.Deg2Rad) : 1),
                        Name = body.Names.ContainsKey(view) && (view != "overview" || FirstGlance.Rank(body.Shell.Name) > 0)
                            ? Mathf.Max(body.Shell.Name.Length, 0.78f * body.Shell.Width.Length) * letter : 0,
                        Ride = mooned ? MoonWay * across : 0, Moon = mooned ? rides.Px * scale : 0,
                        Needed = body.Look is Look.Sky or Look.Galaxy or Look.Sun or Look.Earth or Look.YoungEarth || body.Look == Look.Nebula && view == "stars"
                    });
                    looks.Add(body.Look);
                }

            WarpState warp = own.Warp();
            CameraPose pose = own.Pose();
            SpaceChain.Room room = RoomOf(view, warp, pose);
            SpaceLaw law = SpaceLaw.For(view, warp);
            return stop =>
            {
                SpaceChain.Place[] found = new SpaceChain.Place[all.Count], byLook = new SpaceChain.Place[Enum.GetValues(typeof(Look)).Length];
                SpaceChain.Solve(all, law, warp, pose, room, found, stop);
                for (int i = 0; i < found.Length; i++) byLook[(int)looks[i]] = found[i];
                return byLook;
            };
        }

        /// <summary>While the graph grows (Genesis) an icon comes to be when its time has come and its blade is there, and rides out on that to its place; what lies on
        /// our line lights up there.</summary>
        static void Ride(Body body, float front, float width)
        {
            float was = GraphWarp.BasePath.Sigma(body.Was, (float)DeepTime.YearsAgo(body.Was)), since = front + Kindles * width - was;
            body.Alpha = 0;
            if (body.Leads)
            {
                body.Over = body.To.Size;
                float starts = Mathf.Max(was, (float)SpaceLaw.Now.Comes(body.Over, 0));
                since = front + Kindles * width - starts;
                body.S = Mathf.Clamp((front - RidesBehind - starts) / SpaceSight.Late, 0, body.To.S);
                body.High = body.To.High * body.S / body.To.S;
            }

            if (since <= 0) return;
            body.Radius = body.ToRadius * Mathf.Lerp(Seed * Mathf.SmoothStep(0, 1, since / SeedBy), 1, body.Leads ? body.S / body.To.S : since / SeedBy);
            body.Alpha = 1;
        }

        public override void Tick(GraphContext ctx, CameraRig rig)
        {
            if (layout == null || rig == null || bodies.Count == 0 || bodies[0].Renderer == null) return;
            SpaceLaw.Tick();
            if (watch.Again() is ViewPreset view) OnFocus(view);
            (int wide, int high) = Picture;
            if (places.Tick(new Vector3(wide, high, LabelSystem.UiScale), lastView, GraphTime.Delta) is string found && found == lastView) Found();
            float dt = GraphTime.Delta, k = 1 - Mathf.Exp(-Ease * dt);
            Vector3 eye = Standing.Eye(rig, look), head = look * Vector3.up;
            bool moved = false, grows = GraphReveal.On;
            Vector4 front = grows ? Shader.GetGlobalVector(FrontId) : default;

            // how much of a flight's time is up; while it is under way the icons go out and come up by that
            float share = travels ? rig.FlightShare : 1;
            if (share >= 1 || grows) travels = false;
            bool leaving = travels && share < GoneBy;
            Camera cam = rig.Cam;
            float tan = 2 * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) / Mathf.Max(cam.pixelHeight, 1);
            leads.Begin();
            ticked = Time.frameCount;
            // (in the whole graph the names that its first picture leaves out come with somebody who comes nearer, and the tour does without them)
            bool every = lastView != "overview" || !FirstGlance.Held && !GraphRoot.Instance.TourActive;
            foreach (Body body in bodies)
            {
                // (under the graph of causes, whose great red stones they would be taken for, they go)
                bool here = body.Now.HasValue && (body.Look != Look.Moon || earth != null) && CauseGraph.CgState.Blend < 0.06f, lights = here && body.Alpha <= 0;
                float alpha, grown = 1;
                body.Floats = body.Line = 0;
                if (grows && here)
                {
                    if (body.Look != Look.Moon) Ride(body, front.x, front.y);
                    else body.Alpha = earth.Alpha > 0 && front.x > GraphWarp.BasePath.Sigma(DeepTime.Arc(MoonYa), (float)MoonYa) ? Mathf.MoveTowards(body.Alpha, 1, dt * FadeSpeed) : 0;
                    moved = true;
                    alpha = body.Alpha;
                }
                else if (leaving)
                {
                    alpha = body.WasThere * (1 - Mathf.SmoothStep(0, 1, share / GoneBy));
                    moved = true;
                }
                else if (travels)
                {
                    float from = ComesFrom + ComesOver * body.Turnup;
                    grown = here ? Mathf.SmoothStep(0, 1, (share - from) / Grows) : 0;
                    alpha = Mathf.Clamp01(3 * grown);
                    if (here) Settle(body, body.ToRadius * grown);

                    moved = true;
                }
                else
                {
                    if (lights)
                    {
                        // it lights up where it belongs instead of sliding in from the last view
                        Settle(body, body.ToRadius);
                    }

                    alpha = Mathf.MoveTowards(body.Alpha, here ? 1 : 0, dt * FadeSpeed);
                }

                moved |= alpha != body.Alpha;
                body.Alpha = alpha;
                bool shown = alpha > 0.002f;
                if (body.Renderer.enabled != shown) body.Renderer.enabled = shown;
                if (body.Head != null) body.Head.Shown = shown;
                // (while the graph grows an icon has its name once it has ridden out)
                if (body.Name != null && body.Name.Hidden == (here && !leaving && alpha > 0.5f && names.There && (every || body.Name.Glance > 0) && !(moonHid && body == moon) &&
                    !(grows && body.Leads && body.S < 0.9f * body.To.S) && !Said(body)))
                {
                    body.Name.Hidden = !body.Name.Hidden;
                    moved = true;
                }

                if (!shown) continue;
                if (leaving)
                {
                    // where it stood on the screen, as deep as it lay
                    float depth = body.From.z * rig.Pose.Distance / Mathf.Max(fromDistance, 1e-3f);
                    Vector3 held = cam.ScreenToWorldPoint(new Vector3(body.From.x, body.From.y, depth));
                    body.Drawn = body.WasPx * depth * tan;
                    Set(body, held, cam);
                    body.Material.SetVector(AtId, new Vector4(body.Was, GraphStyle.MatterY, 0, -1));
                    GraphMaterials.SetAlpha(body.Material, alpha);
                    ShowHead(body, cam, alpha);
                    continue;
                }

                if (here && !grows && !travels && body.Look != Look.Moon)
                {
                    float r = Mathf.Abs(body.ToRadius - body.Radius) < 1e-5f * body.ToRadius ? body.ToRadius : Mathf.Lerp(body.Radius, body.ToRadius, k);
                    moved |= r != body.Radius || body.Over != body.To.Size;
                    body.Radius = r;
                    body.Over = Math.Abs(body.To.Size - body.Over) < 1e-4 ? body.To.Size : body.Over + (body.To.Size - body.Over) * k;
                    body.S = Mathf.Lerp(body.S, body.To.S, k);
                    body.High = Mathf.Lerp(body.High, body.To.High, k);
                }

                if (body.Look == Look.Moon) continue;
                body.End = GraphWarp.ToWorld(body.Was, GraphStyle.MatterY, 0);
                Vector3 at = body.Leads ? SpaceChain.At(SpaceLaw.Now, body.Over, body.S, body.High) : body.End;
                bool popped = MatchesPop(body.Look);
                body.Lit = Mathf.MoveTowards(body.Lit, popped || body.Leads && SpacePointer.Over == body.Shell ? 1 : 0, dt * PointSpeed);
                body.Drawn = body.Radius * (1 + (popped ? 0.85f : Pointed) * body.Lit);
                if (popped && body.Name != null && body.Name.Hidden)
                {
                    body.Name.Hidden = false;
                    moved = true;
                }
                if (here) body.Turn = Quaternion.Slerp(body.Turn, Standing.Facing(at - eye, head, body.Now.Value.Above, body.Now.Value.Roll), lights || travels ? 1 : k);
                Set(body, at, rig.Cam);
                if (body.Leads)
                {
                    float edge = body.Drawn * Edge(body.Look);
                    body.Line = alpha * (grows ? Mathf.Clamp01(3 * body.S / body.To.S - 2) : 1);
                    body.Floats = alpha;
                    body.Start = Flat(body.Look) ? at + Vector3.ProjectOnPlane(body.End - at, body.Turn * Vector3.up).normalized * edge : at;
                    leads.Add(body.Start, Flat(body.Look) ? 0 : edge, body.End, body.Line, body.Lit);
                }

                if (body.Fine != null)
                {
                    Mesh cut = body.Drawn * rig.PixelsPerUnit(at) / LabelSystem.UiScale > FinePx ? body.Fine : body.Coarse;
                    if (body.Cut.sharedMesh != cut) body.Cut.sharedMesh = cut;
                }

                // while the graph grows it glows from its own birth on, and cools as it rides out
                // a body a view shows belongs to no moment of the graph: it does not go out where the view's time does
                body.Material.SetVector(AtId, new Vector4(body.Was, GraphStyle.MatterY, 0, here && !grows ? -1 : 0));
                GraphMaterials.SetAlpha(body.Material, alpha);
                ShowHead(body, cam, alpha);
            }

            leads.Show();
            if (!leaving && earth != null && earth.Alpha > 0)
            {
                // daylight from the Sun where it is on the graph, or from the upper left
                Vector3 light = sun != null && sun.Alpha > 0
                    ? sun.Place.position - earth.Place.position + Vector3.up * (0.6f * (sun.Place.position - earth.Place.position).magnitude)
                    : Vector3.up - eyeRight;
                earth.Material.SetVector(LightId, new Vector4(light.x, light.y, light.z, 0.72f));
                if (moon.Alpha > 0)
                {
                    float turn = (float)(FlowClock.Seconds / MoonSeconds % 1.0) * 2 * Mathf.PI;
                    moon.Radius = earth.Radius * (moon.ToRadius / Mathf.Max(earth.ToRadius, 1e-6f));
                    moon.Drawn = earth.Drawn * (moon.ToRadius / Mathf.Max(earth.ToRadius, 1e-6f));
                    if (moon.Now.HasValue) moon.Turn = Standing.Facing(earth.Place.position - eye, head, moon.Now.Value.Above, 0);
                    Vector3 off = moon.Turn * new Vector3(Mathf.Cos(turn), 0, Mathf.Sin(turn)) * (MoonWay * earth.Drawn);
                    Set(moon, earth.Place.position + off, rig.Cam);
                    moon.Material.SetVector(AtId, new Vector4(DeepTime.Arc(MoonYa), GraphStyle.MatterY, 0, moon.Now.HasValue && !grows ? -1 : 0));
                    moon.Material.SetVector(LightId, new Vector4(light.x, light.y, light.z, 0.72f));
                    moon.Material.renderQueue = Queue(Look.Moon, Mathf.Sin(turn) < 0);
                    moonHid = MoonWay * Mathf.Abs(Mathf.Cos(turn)) < (Mathf.Sin(turn) > 0 ? HidBehind : HidBefore);
                    GraphMaterials.SetAlpha(moon.Material, moon.Alpha);
                }
            }

            FastFlight.Tick(ctx, rig);
            Names(ctx, rig, moved);
            names.Tick(ctx, rig);
        }

        /// <summary>Sets a body in its place of the view.</summary>
        static void Settle(Body body, float radius)
        {
            body.Over = body.To.Size;
            body.S = body.To.S;
            body.High = body.To.High;
            body.Radius = radius;
        }

        /// <summary>A head is so many radii of its body high; it looks out of the picture and a little to where it came from, so
        /// that one sees a face and not a skull.</summary>
        const float HeadHigh = 2.15f, HeadTurn = 38;

        void ShowHead(Body body, Camera cam, float alpha)
        {
            Head head = body.Head;
            if (head?.Shape == null) return;
            HeadShape shape = head.Shape;
            Transform eye = cam.transform;
            Vector3 at = body.Frame.position, toward = (eye.position - at).normalized;
            // our own line, where people begin, is what it looks to
            float side = Vector3.Dot(body.End - at, eye.right) >= 0 ? 1 : -1;
            Quaternion facing = Quaternion.LookRotation(Vector3.RotateTowards(toward, side * eye.right, HeadTurn * Mathf.Deg2Rad, 0), eye.up);
            float size = HeadHigh * body.Drawn / Mathf.Max(shape.Top - shape.Foot, 1e-3f);
            Vector3 middle = new Vector3(0, 0.5f * (shape.Top + shape.Foot), 0.5f * (shape.Front + shape.Back));
            head.Root.SetPositionAndRotation(at - facing * middle * size, facing);
            head.Root.localScale = Vector3.one * size;
            // the dusk stays behind it from wherever one looks
            body.Place.localRotation = Quaternion.Inverse(body.Frame.rotation) * Quaternion.LookRotation(at - eye.position, eye.up);
            head.Alpha = alpha * (1 - Mathf.Clamp01(3 * CauseGraph.CgState.Blend));
            head.Bright = 1.15f;
            head.Tick();
        }

        int ticked;

        /// <summary>No name but its own lies on an icon that floats over the fan, or on the line that leads from it; not even its own on that in the whole graph, where a name has other
        /// places (<see cref="Names"/>).</summary>
        void InTheWay(List<Obstacle> into)
        {
            if (Time.frameCount - ticked > 1) return;
            bool whole = lastView == "overview";
            Camera cam = GraphRoot.Instance.Rig.Cam;
            float px = LabelSystem.UiScale;
            foreach (Body body in bodies)
            {
                if (body.Floats < 0.3f || !body.Now.HasValue) continue;
                Vector3 at = cam.WorldToScreenPoint(body.Place.position), start = cam.WorldToScreenPoint(body.Start), end = cam.WorldToScreenPoint(body.End);
                if (at.z <= 0) continue;
                into.Add(new Obstacle { From = at, To = at, Half = 0.8f * Oval(body.Look, body.Now.Value, body.Drawn * GraphRoot.Instance.Rig.PixelsPerUnit(body.Place.position), px), Of = body.Name });
                if (body.Line > 0.3f && start.z > 0 && end.z > 0) into.Add(new Obstacle { From = start, To = end, Half = 2 * px * Vector2.one, Of = whole ? null : body.Name });
            }
        }

        /// <summary>The arrow of the tour says the name of what it points at: the body does not say it again.</summary>
        bool Said(Body body) => director != null && body.Thing != null && director.AttentionTarget == body.Thing;

        /// <summary>The names keep beside their bodies while these and the camera move.</summary>
        void Names(GraphContext ctx, CameraRig rig, bool moved)
        {
            Vector3 head = rig.Cam.transform.up;
            foreach (Body body in bodies)
            {
                if (body.Name == null || body.Name.Hidden || !body.Now.HasValue) continue;
                Vector2 way = default;
                if (body == moon)
                {
                    // the name rides with it round the Earth; a click on it comes to the two of them, for it does not wait
                    if (earth == null) continue;
                    way = (Vector2)(rig.Cam.WorldToScreenPoint(moon.Place.position) - rig.Cam.WorldToScreenPoint(earth.Place.position)) / LabelSystem.UiScale;
                }

                float r = body.Drawn * rig.PixelsPerUnit(body.Place.position) / LabelSystem.UiScale;
                // before every body, at the same place on the screen: no disc beside it hides a letter
                Vector3 data = Vector3.LerpUnclamped(rig.Cam.transform.position, (body == moon ? earth : body).Place.position, Forward);
                moved |= (data - body.Name.Data).sqrMagnitude > 1e-8f;
                body.Name.Data = data;

                // a flat body is as high as it is seen from above
                float s = Vector3.Dot(body.Turn * Vector3.right, head), t = Vector3.Dot(body.Turn * Vector3.forward, head);
                float high = Flat(body.Look) ? r * Edge(body.Look) * Mathf.Sqrt(s * s + t * t) : r * Edge(body.Look);
                float half = r * Edge(body.Look);
                if (body.Head != null) high = (half = 0.5f * HeadHigh * r) + 14;
                // the search found a place for the names of the first picture; one that comes later stands on the side of its icon that its own line does not take
                bool whole = lastView == "overview" && body != moon;
                float toOurs = (rig.Cam.WorldToScreenPoint(body.End).x - rig.Cam.WorldToScreenPoint(body.Place.position).x) / LabelSystem.UiScale, away = toOurs > 0 ? -1 : 1;
                int side = body == moon ? 0 : !whole || body.Name.Glance > 0 ? body.To.Side : away > 0 ? 1 : 2;
                // two lines of a name: the lower hangs under the point the label stands at
                moved |= Standing.Beside(body.Name, side, way + side switch
                {
                    1 => new Vector2(half + 12, 0),
                    2 => new Vector2(-half - 12, 0),
                    3 => new Vector2(0, high + 28),
                    _ => new Vector2(0, -high - 22)
                }, body == moon ? 0 : 1.5f);
                // where that is cut by the edge or taken, it goes under its icon, a little aside, first to where its line does not run, or over it, or to the other side; there under its line or over
                // that, if it does not come as far as ours
                if (!whole)
                {
                    body.Name.Fallbacks = null;
                    continue;
                }

                Vector2[] others = body.Name.Fallbacks ??= new Vector2[5];
                float wide = 0.5f * body.Name.Width, beside = side == 1 ? 1 : side == 2 ? -1 : 0, past = beside == 0 ? -away * (half + 12 + wide) : -beside * (half + 12 + 2 * wide);
                bool free = Mathf.Abs(toOurs) > half + 2 * wide + 50;
                if (Flat(body.Look)) high *= 1.25f; // (far from the middle of the screen one looks at a flat one from farther above)
                others[0] = new Vector2(beside == 0 ? away * wide : 0, -high - 22);
                others[1] = beside == 0 ? new Vector2(-away * wide, -high - 22) : new Vector2(-beside * wide, high + 28);
                others[2] = beside == 0 ? new Vector2(0, high + 28) : free ? new Vector2(past, 0) : others[0];
                others[3] = free ? new Vector2(past, -high - 22) : others[0];
                others[4] = free ? new Vector2(past, high + 28) : others[0];
            }

            if (moved) names.Moved(ctx);
        }
    }
}
