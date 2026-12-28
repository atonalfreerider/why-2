using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using Why.UI;

namespace Why.Frontier
{
    /// <summary>
    /// The things on the frontier that can be pointed at. A layer adds a spot for each; the pointer finds the nearest one
    /// under it, else the person on the ground close up, else the land.
    /// </summary>
    public static class FrontierPicks
    {
        internal sealed class Spot
        {
            public Pick Pick;
            public float RadiusPx, From, To;
            public Func<bool> When;
            public Mode Mode;
        }

        static readonly Dictionary<object, List<Spot>> groups = new Dictionary<object, List<Spot>>();

        /// <summary>What the pointer is over, or null.</summary>
        public static Pick Hovered { get; internal set; }

        /// <summary>While this is set only what it has added can be pointed at: the rest of the picture has stepped back.</summary>
        internal static object Only;

        /// <summary>
        /// Adds something to point at: it reacts within <paramref name="radiusPx"/> pixels while the camera's distance is
        /// between <paramref name="from"/> and <paramref name="to"/>, <paramref name="when"/> (if given) holds and the present is
        /// seen in <paramref name="mode"/>.
        /// </summary>
        public static void Add(object owner, Pick pick, float radiusPx = 14, float from = 0, float to = float.PositiveInfinity, Func<bool> when = null, Mode mode = Mode.Where)
        {
            if (!groups.TryGetValue(owner, out List<Spot> spots)) groups[owner] = spots = new List<Spot>();
            spots.Add(new Spot { Pick = pick, RadiusPx = radiusPx, From = from, To = to, When = when, Mode = mode });
        }

        public static void Clear(object owner) => groups.Remove(owner);

        internal static void Reset()
        {
            groups.Clear();
            Hovered = null;
            Only = null;
            FrontierSearchables.Reset();
        }

        /// <summary>The spot nearest a point of the screen, within its radius, or null.</summary>
        internal static Pick Near(Camera cam, Vector2 screen)
        {
            float d = FrontierRoot.Distance, best = 1;
            Pick found = null;
            foreach (List<Spot> spots in groups.Values)
            {
                if (Only != null && (!groups.TryGetValue(Only, out List<Spot> its) || its != spots)) continue;
                foreach (Spot s in spots)
                {
                    if (s.Mode != FrontierMode.Now || d < s.From || d >= s.To || s.When != null && !s.When()) continue;
                    Vector3 p = cam.WorldToScreenPoint(s.Pick.World);
                    if (p.z <= 0) continue;
                    float radius = s.RadiusPx * LabelSystem.UiScale;
                    if (s.Pick.Reach != null) radius = Mathf.Max(radius, s.Pick.Reach() * FrontierRoot.PixelsAtOne / p.z);
                    float off = ((Vector2)p - screen).magnitude / radius;
                    if (off >= best) continue;
                    best = off;
                    found = s.Pick;
                }
            }

            return found;
        }

        /// <summary>The same thing as another mode knows it, by its id (<see cref="Pick.Id"/>), or null.</summary>
        internal static Pick Twin(Pick pick, Mode mode)
        {
            if (pick?.Id == null) return null;
            foreach (List<Spot> spots in groups.Values)
            {
                foreach (Spot s in spots)
                {
                    if (s.Mode == mode && s.Pick.Id == pick.Id) return s.Pick;
                }
            }

            if (mode != Mode.Where) return null;
            foreach (Func<IEnumerable<Pick>> all in FrontierSearchables.Lists.Values)
            {
                foreach (Pick p in all())
                {
                    if (p.Id == pick.Id && p.Stand == null) return p;
                }
            }

            return null;
        }
    }

    /// <summary>
    /// What can be looked up by name. A part registers a list of its own, under the word a viewer would use for it
    /// ("company", "owner", "famous", "city"); the search box asks for the lists when it opens.
    /// </summary>
    public static class FrontierSearchables
    {
        static readonly Dictionary<string, Func<IEnumerable<Pick>>> lists = new Dictionary<string, Func<IEnumerable<Pick>>>();

        public static IReadOnlyDictionary<string, Func<IEnumerable<Pick>>> Lists => lists;

        /// <summary>Call from Upload. The most important things come first in a list.</summary>
        public static void Register(string kind, Func<IEnumerable<Pick>> all) => lists[kind] = all;

        internal static void Reset() => lists.Clear();
    }

    /// <summary>
    /// The pointer on the frontier: what it is over (<see cref="FrontierPicks.Hovered"/>), a click picks it
    /// (<see cref="FrontierState.Picked"/>), a double click goes there, a click on the sea or Escape lets go. Seen from the
    /// clock the lands are a door: a click on them opens the present.
    /// </summary>
    public sealed class FrontierPointer : GraphModule
    {
        public override int Order => 70;

        /// <summary>Closer than this (camera distance) single people can be picked.</summary>
        public const float PeopleFrom = 0.012f;

        /// <summary>
        /// Whatever lies under the pointer says nothing: after a press or a flight until the pointer has moved, for what came to lie under
        /// it was not pointed at, and where the words of a panel stand. A click still picks it.
        /// </summary>
        internal static bool Mute { get; private set; }

        /// <summary>The camera has flown or a button was pressed, and the pointer has not moved since.</summary>
        bool carried;

        GraphRoot root;
        float lastClick = -1;
        Pick lastPick;
        Vector2 pressed, rested;
        /// <summary>The button went down in the picture; and a law's card stood open then: a click beside it only closes the card.</summary>
        bool down, beside;

        public override void Init(GraphRoot graphRoot) => root = graphRoot;

        void Update()
        {
            if (root == null || !root.IsLoaded || !FrontierRoot.Ready || FrontierRoot.Open < 0.6f || (FrontierRoot.Here ? FrontierMode.Shown(FrontierMode.Now) : FrontierRoot.Presence) < 0.6f || root.TourActive)
            {
                FrontierPicks.Hovered = null;
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !HudKit.TypingInField() && !ChainScene.Leave()) FrontierState.Picked = null;
            // the row of all years reads the pointer itself; and while the Tree is still away for it there is nothing to point at
            if (ChainScene.Now == Scene.Years || ChainRoot.Aside)
            {
                down = false;
                return;
            }

            Mouse mouse = Mouse.current;
            if (mouse == null || CameraRig.InputLocked)
            {
                FrontierPicks.Hovered = null;
                return;
            }

            Vector2 at = mouse.position.ReadValue();
            if (root.Rig.Flying || mouse.leftButton.isPressed || mouse.leftButton.wasPressedThisFrame || mouse.leftButton.wasReleasedThisFrame) (carried, rested) = (true, at);
            else if (carried && (at - rested).sqrMagnitude > 16) carried = false;
            Mute = carried || root.Labels.UnderHud(new Rect(at, Vector2.one));
            bool overUi = HudKit.PointerOverUi();
            FrontierPicks.Hovered = !FrontierRoot.Here || overUi || mouse.rightButton.isPressed ? null : Under(at);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                down = !overUi;
                pressed = at;
                beside = Why.Laws.LawCard.Current != null && Why.Laws.LawCard.Current.Open;
            }

            if (!mouse.leftButton.wasReleasedThisFrame || !down) return;
            down = false;
            if (overUi || (at - pressed).magnitude > 6f * LabelSystem.UiScale || root.Labels.Hovered != null && root.Labels.Hovered.OnClick != null) return;
            if (!FrontierRoot.Here)
            {
                if (root.Labels.Hovered != null || !(Under(at) is Pick land)) return;
                if (FrontierMode.Now == Mode.Where) FrontierState.Picked = land;
                else root.Focus(FrontierRoot.View, 3f);
                return;
            }

            Pick pick = FrontierPicks.Hovered;
            if (pick == null && beside) return;
            if (pick == null && ChainScene.Now != Scene.Law && ChainScene.Leave()) return;
            bool twice = Time.unscaledTime - lastClick < 0.4f && pick != null && lastPick != null && pick.Kind == lastPick.Kind;
            lastClick = Time.unscaledTime;
            lastPick = pick;
            if (pick?.Clicked != null)
            {
                pick.Clicked();
                return;
            }

            FrontierState.Picked = pick;
            // "Who stays", "What we said", "Six months" and "What holds" are pages: their camera stays where it is
            if (twice && pick.Kind != Why.Laws.StaysLayer.Kind && pick.Kind != Why.Laws.SaidLayer.Kind && !Why.Laws.MonthsLayer.Its(pick) && !Why.Laws.WinsLayer.Its(pick)) FrontierState.FlyTo(pick.World, Mathf.Max(rigClosest, FrontierRoot.Distance * (FrontierMode.Now == Mode.Where ? 0.3f : 0.45f)));
        }

        const float rigClosest = 0.0022f;

        /// <summary>What a point of the screen shows: a spot, a person, a land, or nothing (the sea).</summary>
        public Pick Under(Vector2 screen)
        {
            Camera cam = root.Rig.Cam;
            Pick near = FrontierPicks.Near(cam, screen);
            if (near != null || FrontierMode.Now != Mode.Where && FrontierRoot.Here) return near;
            Vector3? hit = root.Rig.Ground?.Invoke(cam.ScreenPointToRay(screen));
            // a head may stand before the sky or before far ground, so it is looked for first
            if (FrontierRoot.Distance < PeopleFrom && Person(cam, screen, hit) is Pick person) return person;
            if (!hit.HasValue) return null;
            Vector3 p = FrontierRoot.ToFrontier(hit.Value);
            FrontierLand land = FrontierRoot.Land;
            int tile = land.TileAt(new Vector2(p.x, p.z), out Vector2 m, out _);
            return tile < 0 ? null : Zone(tile, m);
        }

        static Pick Zone(int tile, Vector2 m)
        {
            FrontierLand land = FrontierRoot.Land;
            FrontierLand.ZoneFacts z = land.Zones[land.Tiles[tile].Zone];
            float g = land.Grow(tile);
            return new Pick { Kind = "zone", Name = z.name, Zone = z.Index, Tile = tile, U = m.x / g, V = m.y / g, Data = z };
        }

        /// <summary>How many patches to every side of the one under the pointer are tried: a head stands well above its feet, and the camera looks flat.</summary>
        const int Around = 6;

        Pick met;
        (int tile, int x, int y, float year) who;

        /// <summary>The patches already searched round, this frame.</summary>
        readonly (int tile, int x, int y)[] searched = new (int, int, int)[4];

        /// <summary>
        /// The person whose drawn head is under the pointer, the nearest to the eye where heads cover each other; where it is on
        /// none, the one whose head is nearest. Sized and placed as FrPeople.shader draws them. The ground under the pointer may lie
        /// far behind a head that stands on a ridge, or be the sky: so the ground up to a head and a half lower on the screen is asked
        /// too, and where that is elsewhere, the patches round it are searched as well.
        /// </summary>
        Pick Person(Camera cam, Vector2 screen, Vector3? under)
        {
            FrontierLand land = FrontierRoot.Land;
            int focus = FrontierRoot.FocusTile;
            if (focus < 0) return null;
            float dots = Mathf.Max(1, Mathf.Min(cam.pixelWidth, cam.pixelHeight) / 1080f), t = FlowClock.Wrapped;
            float head = 0.9f * land.Side(focus) * FrontierRoot.PixelsAtOne / FrontierRoot.Distance; // about, in pixels
            Vector2 look = new Vector2(FrontierRoot.Focus.x, FrontierRoot.Focus.z);
            float distance = FrontierRoot.Distance, deep = float.PositiveInfinity, best = 40f * LabelSystem.UiScale;
            Vector3 eye = cam.transform.position;
            (int tile, int x, int y) on = default, by = default;
            bool hit = false, near = false, ashore = false;
            int rounds = 0;
            for (int k = 0; k < searched.Length; k++)
            {
                Vector3? ground = k == 0 ? under : root.Rig.Ground?.Invoke(cam.ScreenPointToRay(screen - new Vector2(0, 0.5f * k * head)));
                if (!ground.HasValue) continue;
                Vector3 p = FrontierRoot.ToFrontier(ground.Value);
                int tile = land.TileAt(new Vector2(p.x, p.z), out Vector2 m, out _);
                if (tile < 0) continue;
                ashore |= k == 0;
                FrontierPerson.Cell(land, tile, m, out int cx, out int cy);
                bool done = false;
                for (int i = 0; i < rounds && !done; i++)
                    done = searched[i].tile == tile && Mathf.Abs(searched[i].x - cx) <= Around / 2 && Mathf.Abs(searched[i].y - cy) <= Around / 2;
                if (done) continue;
                searched[rounds++] = (tile, cx, cy);
                float side = land.Side(tile);
                Vector2 centre = land.Centre(tile);
                for (int y = cy - Around; y <= cy + Around; y++)
                {
                    for (int x = cx - Around; x <= cx + Around; x++)
                    {
                        // the light strolls a little round its place
                        float turn = 2 * Mathf.PI * FrontierLand.Hash(x, y, 7u) + t * (0.12f + 0.25f * FrontierLand.Hash(x, y, 8u));
                        Vector2 q = FrontierPerson.Place(land, tile, x, y) + 0.12f * side * new Vector2(Mathf.Cos(turn), Mathf.Sin(turn));
                        if (land.Rank(tile, q, false).y < 0) continue;              // nobody stands in the sea
                        if (!FrontierPeopleLayer.Shows(x, y)) continue;             // nor is met who is not drawn
                        Vector3 w = FrontierRoot.ToWorld(land.PersonAt(tile, q, x, y));
                        w += (eye - w).normalized * (side * 1.2f);
                        Vector3 s = cam.WorldToScreenPoint(w);
                        if (s.z <= 0) continue;
                        float own = side * FrontierRoot.PixelsAtOne / (dots * Mathf.Sqrt((centre + q - look).sqrMagnitude + distance * distance));
                        float figure = Mathf.Clamp01((own - 8) / 6), tall = 0.84f + 0.26f * FrontierLand.Hash(x, y, 10u);
                        float size = Mathf.Max(1.1f, own * Mathf.Lerp(0.40f, 0.66f * tall, figure)) * dots;
                        // the head's middle over its feet, and half its width and height, in the light's own size (FrPeople, WhyHeadSide)
                        Vector2 off = screen - (Vector2)s;
                        off.y -= 0.72f * size * figure;
                        if (Mathf.Abs(off.x) < size * Mathf.Lerp(1, 0.53f, figure) && Mathf.Abs(off.y) < size * Mathf.Lerp(1, 0.72f, figure) && s.z < deep)
                        {
                            deep = s.z;
                            on = (tile, x, y);
                            hit = true;
                        }

                        float d = off.magnitude;
                        if (d >= best) continue;
                        best = d;
                        by = (tile, x, y);
                        near = true;
                    }
                }
            }

            // a head nearby is meant only where the pointer is on a land; before the sea or the sky it must be on one
            if (!hit && (!near || !ashore)) return null;
            (int tile, int x, int y) found = hit ? on : by;
            (int, int, int, float) one = (found.tile, found.x, found.y, land.Year);
            // the same one as a frame ago is not met anew
            if (met == null || who != one)
            {
                who = one;
                met = Of(FrontierPerson.At(land, one.Item1, one.Item2, one.Item3));
            }

            return met;
        }

        /// <summary>The pick of a person on the ground.</summary>
        public static Pick Of(FrontierPerson p)
        {
            FrontierLand land = FrontierRoot.Land;
            float g = land.Grow(p.Tile);
            Vector3 at = land.PersonAt(p.Tile, new Vector2(p.U, p.V) * g, p.X, p.Y);
            Vector2 c = land.Centre(p.Tile);
            return new Pick
            {
                Kind = "person", Name = p.Who, Zone = p.Zone, Tile = p.Tile, U = (at.x - c.x) / g, V = (at.z - c.y) / g, Data = p,
                Steps = land.Steps(p.Zone, p.Rank)
            };
        }
    }
}
