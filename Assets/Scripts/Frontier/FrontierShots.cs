using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace Why.Frontier
{
    /// <summary>
    /// Smoke-test frames of the frontier from a list: <c>-smokeonly none -smokescene why -smokeextra frontier-shots -frshots FILE</c>.
    /// A line is a name and settings, <c>name x=1.2 z=-.4 y=.1 yaw=0 pitch=40 dist=3 year=2040 wait=1.5</c>; x, y, z are in
    /// frontier space. <c>lens=money</c>, <c>sea=10000</c> (dollars) and <c>pick=.5,.5</c> (what a click there would pick) ask
    /// the frontier's state; other packages add settings of their own (<see cref="Setting"/>).
    ///
    /// A line that names no place leaves the camera alone, so lines can follow each other like a viewer's hands do:
    /// <c>mouse= press= twice= scroll= key= type=</c> (<see cref="FrontierHands"/>) act in the order they are written, once the
    /// view has settled; <c>then=2</c> waits after them (1.2 s), <c>say=1</c> logs what the app now thinks, <c>film=8,.25</c>
    /// takes that many frames that far apart instead of one, <c>cue=2.5:year=2035</c> does a thing at that second of the film (any
    /// setting, any act of the hands, <c>view=earth,5</c>: a flight of five seconds to a view, <c>fly=4,yaw:30,dist:2</c>: one to a place), <c>cost=0</c> does not measure the frame's cost,
    /// <c>slow=1</c> logs every frame of this line that took longer than 50 ms and which layer took it, <c>bare=1</c> takes
    /// the picture without a word on it (the pictures of <see cref="UI.HudViews"/>).
    /// </summary>
    public sealed class FrontierShots : GraphModule
    {
        public override int Order => 900;

        // frames a second of a film (film=pictures,seconds between them[,frames a second]): its clock goes on by one of them with every frame, however long that took to draw
        const float FilmRate = 30;

        static readonly Dictionary<string, Action<string>> settings = new Dictionary<string, Action<string>>(StringComparer.Ordinal);

        /// <summary>Adds a setting to the shot list's lines: called with its value whenever a line names it.</summary>
        public static void Setting(string key, Action<string> apply)
        {
            if (settings.TryGetValue(key, out Action<string> other) && other.Method.DeclaringType != apply.Method.DeclaringType)
            {
                Debug.LogWarning($"[Why] frontier shots: two parts listen to the word '{key}'");
            }

            settings[key] = apply;
        }

        /// <summary>A part has told what it does at this word.</summary>
        public static bool Knows(string key) => settings.ContainsKey(key);

        /// <summary>Does what a setting does, by its name: the tour asks the parts for their scenes with the same words as a list of pictures.</summary>
        public static bool Do(string key, string value)
        {
            if (!settings.TryGetValue(key, out Action<string> apply)) return false;
            apply(value);
            return true;
        }

        public override void Init(GraphRoot root)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-frshots");
            if (i < 0 || i + 1 >= args.Length || !File.Exists(args[i + 1])) return;
            FrontierHands.Wake();
            SmokeChecks.RegisterSequence("frontier-shots", Run(root, File.ReadAllLines(args[i + 1])));
        }

        /// <summary>Settings that place the camera; a line with none of them leaves it where it is, or on its way.</summary>
        static readonly string[] places = { "view", "x", "y", "z", "city", "rank", "yaw", "pitch", "dist", "ground" };

        /// <summary>Nothing is written on the screen: a part that switches its own words on and off leaves them off.</summary>
        public static bool Bared { get; private set; }

        /// <summary>All UI chrome canvases are hidden for clean demo shots while 3D labels stay active.</summary>
        public static bool CleanHud { get; private set; }

        /// <summary>Everything written on the screen goes, or comes back.</summary>
        internal static void Bare(GraphRoot root, bool bare)
        {
            Bared = bare;
            foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (c.isRootCanvas) c.enabled = !bare;
            }

            root.Labels.gameObject.SetActive(!bare);
        }

        /// <summary>Hides all UI HUD chrome canvases while keeping 3D world labels (and narration-cued glowing labels) visible.</summary>
        internal static void SetCleanHud(GraphRoot root, bool clean)
        {
            CleanHud = clean;
            Bared = false;
            foreach (Canvas c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Include))
            {
                if (c.isRootCanvas) c.enabled = !clean;
            }

            if (root?.Labels != null) root.Labels.gameObject.SetActive(true);
        }

        static float Number(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        /// <summary>A setting that needs no place: the state's own, or one a part has added.</summary>
        static void Set(string line, string key, string v)
        {
            switch (key)
            {
                case "year": FrontierState.Year = Number(v); break;
                case "lens": FrontierState.Lens = (Lens)Enum.Parse(typeof(Lens), v, true); break;
                case "sea": FrontierState.Sea = FrontierLaw.Money((double)Number(v)); break;   // dollars
                case "goal": FrontierState.Goal = FrontierLaw.Money((double)Number(v)); break; // dollars
                case "true": FrontierState.TrueHeight = Number(v) > 0; break;
                case "loose": FrontierGroundLayer.Loose = Number(v); break;
                case "cleanhud": SetCleanHud(GraphRoot.Instance, Number(v) > 0); break;
                case "cleanlabels": LabelSystem.SetCleanDemo(Number(v) > 0); break;
                case "glow": LabelSystem.SetCueGlow(v); break;
                default:
                    if (settings.TryGetValue(key, out Action<string> apply)) apply(v);
                    else Debug.LogError($"[Why] frontier shots: '{line}' has a setting nobody knows, '{key}'");
                    break;
            }
        }

        /// <summary>One thing that happens while a film runs, the way a viewer would make it happen.</summary>
        static void Cue(GraphRoot root, string line, string what, string v)
        {
            string[] p = v.Split(',');
            switch (what)
            {
                case "view":
                    root.Focus(p[0], p.Length > 1 ? Number(p[1]) : 2);
                    break;
                case "fly":
                    CameraPose pose = root.Rig.Pose;
                    Vector3 at = FrontierRoot.ToFrontier(pose.Target);
                    for (int i = 1; i < p.Length; i++)
                    {
                        string[] kv = p[i].Split(':');
                        float n = Number(kv[1]);
                        switch (kv[0])
                        {
                            case "x": at.x = n; break;
                            case "y": at.y = n; break;
                            case "z": at.z = n; break;
                            case "yaw": pose.Yaw = n; break;
                            case "pitch": pose.Pitch = n; break;
                            case "dist": pose.Distance = n; break;
                            case "closer": pose.Distance *= n; break;
                            case "turn": pose.Yaw += n; break;
                            default: Debug.LogError($"[Why] frontier shots: '{line}' flies by a word nobody knows, '{kv[0]}'"); break;
                        }
                    }

                    pose.Target = FrontierRoot.ToWorld(at);
                    FrontierRoot.Fly(root.Rig, pose, Number(p[0]));
                    break;
                case "mouse":
                case "press":
                case "twice":
                case "scroll":
                case "key":
                case "type":
                    root.StartCoroutine(FrontierHands.Do(what, v));
                    break;
                default:
                    Set(line, what, v);
                    break;
            }
        }

        static IEnumerator Run(GraphRoot root, string[] lines)
        {
            root.Focus("frontier", 0);
            yield return new WaitForSecondsRealtime(1.6f);
            foreach (string line in lines)
            {
                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0 || parts[0].StartsWith("#", StringComparison.Ordinal)) continue;
                bool slow = Array.IndexOf(parts, "slow=1") >= 0;
                if (slow) LayerClock.Start();
                string shoot = Array.Find(parts, p => p.StartsWith("film=", StringComparison.Ordinal));
                if (shoot != null) Time.captureDeltaTime = 1 / (shoot.Split(',') is { Length: > 2 } of ? Number(of[2]) : FilmRate);
                CameraPose pose = root.Rig.Pose;
                Vector3 at = FrontierRoot.ToFrontier(pose.Target);
                float wait = 0.9f;
                FrontierLand.City home = null;
                bool ground = false, placed = false, whole = false, opened = false, say = false, cost = true;
                string zone = null, pick = null, film = null;
                List<(float At, string What, string Value)> cues = new List<(float, string, string)>();
                float then = -1;
                List<(string What, string Value)> hands = new List<(string, string)>();
                foreach (string p in parts)
                {
                    int e = p.IndexOf('=');
                    if (e < 0) continue;
                    string key = p.Substring(0, e), v = p.Substring(e + 1);
                    if (Array.IndexOf(places, key) >= 0)
                    {
                        placed = true;
                        whole = key == "view";
                    }

                    switch (key)
                    {
                        case "mouse":
                        case "press":
                        case "twice":
                        case "scroll":
                        case "key":
                        case "type": hands.Add((key, v)); break;
                        case "then": then = Number(v); break;
                        case "say": say = Number(v) > 0; break;
                        case "cost": cost = Number(v) > 0; break;
                        case "slow": break;                                                            // heard above, before anything of the line happens
                        case "film": film = v; break;
                        case "cue":
                            int colon = v.IndexOf(':'), equals = v.IndexOf('=');
                            cues.Add((Number(v.Substring(0, colon)), v.Substring(colon + 1, equals - colon - 1), v.Substring(equals + 1)));
                            break;
                        case "bare": Bare(root, Number(v) > 0); break;
                        case "cleanhud": SetCleanHud(root, Number(v) > 0); break;
                        case "view":
                            opened = true;
                            root.Focus(v, 0);
                            pose = root.Rig.Pose;
                            FrontierRoot.Pretend(0, pose.Distance); // its middle is that of the whole map, not of lands drawn together round someone
                            at = FrontierRoot.ToFrontier(pose.Target);
                            break;
                        case "x": at.x = Number(v); break;
                        case "y": at.y = Number(v); break;
                        case "z": at.z = Number(v); break;
                        case "city":                                                                   // spaces as underscores: New_York
                            bool known = false;
                            foreach (FrontierLand.City c in FrontierRoot.Land.Cities)
                            {
                                if (c.name.Replace(" ", "_") != v) continue;
                                home = c;
                                at = FrontierRoot.Land.Point(c.tile, FrontierRoot.Land.Scaled(c.tile, c.u, c.v));
                                ground = known = true;
                            }

                            if (!known) Debug.LogError($"[Why] frontier shots: '{parts[0]}' asks for a city nobody knows, '{v}'");
                            break;
                        case "zone":
                            zone = v;
                            if (FrontierRoot.Land.ZoneOf(v) < 0) Debug.LogError($"[Why] frontier shots: '{parts[0]}' asks for a zone nobody knows, '{v}'");
                            break;
                        case "rank":
                            // the middle of the land where people of this rank stand
                            if (FrontierRoot.Land.Find(FrontierRoot.Land.ZoneOf(zone), Number(v), -1, default, out int tile, out Vector2 uv))
                            {
                                at = FrontierRoot.Land.Point(tile, uv * FrontierRoot.Land.Grow(tile));
                                ground = true;
                            }

                            break;
                        case "yaw": pose.Yaw = Number(v); break;
                        case "pitch": pose.Pitch = Number(v); break;
                        case "dist": pose.Distance = Number(v); break;
                        case "ground": ground = true; break;
                        case "wait": wait = Number(v); break;
                        case "pick": pick = v; break;                                                  // across,down in shares of the screen
                        default:
                            Set(parts[0], key, v);
                            break;
                    }
                }

                // the Tree and the river open in their own first view (FrontierMode.Come): the pose of the lands would show them from the wrong place.
                // The mode stays as it is while one is back on the clock, and a view of the clock keeps its own pose.
                if (whole && FrontierMode.Now != Mode.Where && root.CurrentPreset?.Id == GraphRoot.Frontier)
                {
                    placed = whole = false;
                    // the mode was named after the view, in one frame with it: the view still opened for the lands
                    if (!FrontierRoot.Here) FrontierMode.Come(0);
                }

                if (ground) at.y = FrontierRoot.Land.GroundAt(new Vector2(at.x, at.z));
                pose.Target = FrontierRoot.ToWorld(at);
                if (whole) FrontierRoot.Return(root.Rig, pose, 0);  // the view of all lands is no place in one of them, which would move with it in another year
                else if (placed) pose = FrontierRoot.Fly(root.Rig, pose, 0);
                // the lands keep the height of the last view for one more frame, and the rig would lift the eye over them
                yield return null;
                if (placed) root.Rig.SetPose(pose);
                yield return Time.captureDeltaTime > 0 ? (object)new WaitForSeconds(wait) : new WaitForSecondsRealtime(wait);
                if (ground)
                {
                    // in another year the land has another size, and the ground settles with the camera's distance: stand on it as it is now
                    at = home != null ? FrontierRoot.Land.Point(home.tile, FrontierRoot.Land.Scaled(home.tile, home.u, home.v)) : FrontierRoot.ToFrontier(root.Rig.Pose.Target);
                    at.y = FrontierRoot.Land.GroundAt(new Vector2(at.x, at.z));
                    pose.Target = FrontierRoot.ToWorld(at);
                    root.Rig.SetPose(pose);
                    yield return new WaitForSecondsRealtime(0.3f);
                }

                if (pick != null)
                {
                    string[] at2 = pick.Split(',');
                    FrontierPointer pointer = UnityEngine.Object.FindAnyObjectByType<FrontierPointer>();
                    if (pointer != null) FrontierState.Picked = pointer.Under(new Vector2(Number(at2[0]) * Screen.width, (1 - Number(at2[1])) * Screen.height));
                    Debug.Log($"[Why] frontier shots: '{parts[0]}' picked {FrontierState.Picked?.Kind ?? "nothing"} {FrontierState.Picked?.Name}");
                    yield return new WaitForSecondsRealtime(0.8f);
                }

                // what was picked in one view is let go in the next: nothing of it stays lit there, and nothing else dim
                if (opened && Highlighter.HasHighlight && !root.TourActive && UnityEngine.Object.FindAnyObjectByType<Figures.FigureTracker>()?.Following == null)
                    Debug.LogError($"[Why] smoke problem: '{parts[0]}' opens with what was picked in the view before still lit, and all else dim");

                foreach ((string what, string value) in hands) yield return FrontierHands.Do(what, value);
                if (hands.Count > 0 || then > 0) yield return new WaitForSecondsRealtime(then >= 0 ? then : 1.2f);
                if (say)
                {
                    Pick on = FrontierState.Picked;
                    Debug.Log($"[Why] frontier shots: '{parts[0]}' lens {FrontierState.Lens}, picked {on?.Kind ?? "nothing"} {on?.Name}, over {FrontierPicks.Hovered?.Kind ?? "nothing"} " +
                              $"{FrontierPicks.Hovered?.Name}, placing {FrontierState.Placing}, you {(FrontierState.You != null ? "placed" : "not placed")}, year {FrontierState.Year:0.#}, " +
                              $"sea {FrontierLaw.Money(FrontierLaw.Dollars(FrontierState.Sea), 3)}, goal {FrontierLaw.Money(FrontierLaw.Dollars(FrontierState.Goal), 3)}, true height {FrontierState.TrueHeight}, " +
                              $"view {root.CurrentPreset?.Id}, distance {FrontierRoot.Distance:0.####}, has the screen {FrontierRoot.Here}, scene {GraphScene.Current}, tour {root.TourActive}");
                }

                if (film != null)
                {
                    string[] f = film.Split(',');
                    int n = (int)Number(f[0]), every = Mathf.RoundToInt(Number(f[1]) / Time.captureDeltaTime);
                    cues.Sort((a, b) => a.At.CompareTo(b.At));
                    for (int i = 0, next = 0; i < n; i++)
                    {
                        for (; next < cues.Count && cues[next].At <= i * every * Time.captureDeltaTime; next++) Cue(root, parts[0], cues[next].What, cues[next].Value);
                        yield return SmokeChecks.Shot($"fr-{parts[0]}-{i:00}"); // two frames long
                        for (int k = 2; k < every; k++) yield return null;
                    }

                    Time.captureDeltaTime = 0;
                    continue;
                }

                if (!cost)
                {
                    if (slow) Slow(parts[0]);
                    yield return SmokeChecks.Shot("fr-" + parts[0]);
                    continue;
                }

                // what a frame costs here, measured over half a second without waiting for the display
                int sync = QualitySettings.vSyncCount, rate = Application.targetFrameRate;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                yield return null;
                float from = Time.realtimeSinceStartup;
                int frames = 0;
                while (Time.realtimeSinceStartup - from < 0.5f)
                {
                    frames++;
                    yield return null;
                }

                Debug.Log($"[Why] frontier shots: '{parts[0]}' {(Time.realtimeSinceStartup - from) * 1000 / Mathf.Max(1, frames):0.0} ms a frame at distance {FrontierRoot.Distance:0.####}");
                QualitySettings.vSyncCount = sync;
                Application.targetFrameRate = rate;
                if (slow) Slow(parts[0]);
                yield return SmokeChecks.Shot("fr-" + parts[0]);
            }
        }

        static void Slow(string name)
        {
            Debug.Log($"[Why] frontier shots: '{name}' {LayerClock.Report(8)}");
            LayerClock.Stop();
        }
    }
}
