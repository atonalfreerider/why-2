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

        GraphRoot root;
        float lastClick = -1;
        Pick lastPick;
        Vector2 pressed;
        bool down;

        public override void Init(GraphRoot graphRoot) => root = graphRoot;

        void Update()
        {
            if (root == null || !root.IsLoaded || !FrontierRoot.Ready || FrontierRoot.Open < 0.6f || (FrontierRoot.Here ? FrontierMode.Shown(FrontierMode.Now) : FrontierRoot.Presence) < 0.6f || root.TourActive)
            {
                FrontierPicks.Hovered = null;
                return;
            }

            Keyboard kb = Keyboard.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame && !HudKit.TypingInField() && !HudViews.HasEscape && !ChainScene.Leave()) FrontierState.Picked = null;
            Mouse mouse = Mouse.current;
            if (mouse == null || CameraRig.InputLocked)
            {
                FrontierPicks.Hovered = null;
                return;
            }

            Vector2 at = mouse.position.ReadValue();
            bool overUi = HudKit.PointerOverUi();
            FrontierPicks.Hovered = !FrontierRoot.Here || overUi || mouse.rightButton.isPressed ? null : Under(at);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                down = !overUi;
                pressed = at;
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
            // "Who stays" is a page: its camera stays where it is
            if (twice && pick.Kind != Why.Laws.StaysLayer.Kind) FrontierState.FlyTo(pick.World, Mathf.Max(rigClosest, FrontierRoot.Distance * (FrontierMode.Now == Mode.Where ? 0.3f : 0.45f)));
        }

        const float rigClosest = 0.0022f;

        /// <summary>What a point of the screen shows: a spot, a person, a land, or nothing (the sea).</summary>
        public Pick Under(Vector2 screen)
        {
            Camera cam = root.Rig.Cam;
            Pick near = FrontierPicks.Near(cam, screen);
            if (near != null || FrontierMode.Now != Mode.Where && FrontierRoot.Here) return near;
            Ray ray = cam.ScreenPointToRay(screen);
            Vector3? hit = root.Rig.Ground?.Invoke(ray);
            if (!hit.HasValue) return null;
            Vector3 p = FrontierRoot.ToFrontier(hit.Value);
            FrontierLand land = FrontierRoot.Land;
            int tile = land.TileAt(new Vector2(p.x, p.z), out Vector2 m, out _);
            if (tile < 0) return null;
            if (FrontierRoot.Distance < PeopleFrom) return Person(cam, screen, tile, m) ?? Zone(tile, m);
            return Zone(tile, m);
        }

        static Pick Zone(int tile, Vector2 m)
        {
            FrontierLand land = FrontierRoot.Land;
            FrontierLand.ZoneFacts z = land.Zones[land.Tiles[tile].Zone];
            float g = land.Grow(tile);
            return new Pick { Kind = "zone", Name = z.name, Zone = z.Index, Tile = tile, U = m.x / g, V = m.y / g, Data = z };
        }

        /// <summary>The person whose light is nearest on the screen, among the patches around a place.</summary>
        static Pick Person(Camera cam, Vector2 screen, int tile, Vector2 m)
        {
            FrontierLand land = FrontierRoot.Land;
            FrontierPerson.Cell(land, tile, m, out int cx, out int cy);
            float best = 40f * LabelSystem.UiScale;
            int bx = 0, by = 0;
            bool found = false;
            for (int y = cy - 3; y <= cy + 3; y++)
            {
                for (int x = cx - 3; x <= cx + 3; x++)
                {
                    Vector2 q = FrontierPerson.Place(land, tile, x, y);
                    Vector3 s = cam.WorldToScreenPoint(FrontierRoot.ToWorld(land.PersonAt(tile, q, x, y)));
                    if (s.z <= 0) continue;
                    float d = ((Vector2)s - screen).magnitude;
                    if (d >= best) continue;
                    best = d;
                    bx = x;
                    by = y;
                    found = true;
                }
            }

            return found ? Of(FrontierPerson.At(land, tile, bx, by)) : null;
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
