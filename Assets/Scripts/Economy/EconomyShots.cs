using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;
using Why.Director;
using Why.Economy.Land;
using Why.Frontier;

namespace Why.Economy
{
    /// <summary>
    /// Smoke-test frames of the economy from a list (<c>look.py shots LIST --scene economy</c>):
    /// <c>-smokeonly none -smokescene economy -smokeextra economy-shots -ecshots FILE</c>. A line is a name and words,
    /// <c>name view=mind wait=2</c>. <c>view=ID</c> goes there; a line without it stays. <c>tour=16</c> shows that stop of
    /// the tour, its card complete (<c>tour=0</c> leaves it). <c>group=7</c> or <c>group=next</c> picks a group of
    /// households, <c>person=12</c> a simulated person, <c>fear=.3</c> and <c>reason=.3</c> change the picked group's
    /// scenario, <c>regime=cn</c> sets the hills on that government (<c>none</c>: all in turn). <c>turn=20 tilt=10 closer=.5</c> move the camera from the view's pose. <c>mouse=x,y</c> and
    /// <c>press=x,y</c> (shares of the screen), <c>wait=</c>, <c>film=12,.5</c> (so many pictures, that far apart),
    /// <c>cue=1:group=next</c> (at that second of the film), <c>cost=0</c> (no measuring of the frame), <c>bare=1</c> (no words).
    /// </summary>
    [GraphScenes(GraphScene.Economy)]
    public sealed class EconomyShots : GraphModule
    {
        public override int Order => 900;

        const float FilmRate = 30;

        public override void Init(GraphRoot root)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-ecshots");
            if (i < 0 || i + 1 >= args.Length || !File.Exists(args[i + 1])) return;
            FrontierHands.Wake();
            SmokeChecks.RegisterSequence("economy-shots", Run(root, File.ReadAllLines(args[i + 1])));
        }

        static float N(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        static DirectorMode Director(GraphRoot root) => root.Modules.OfType<DirectorMode>().FirstOrDefault();

        /// <summary>A word that needs no waiting of its own; false when it is not one.</summary>
        static bool Set(GraphRoot root, string key, string v)
        {
            switch (key)
            {
                case "group":
                    int n = LandService.Current?.Players?.Players?.Length ?? 1;
                    int g = v == "none" ? -1 : v == "next" ? (Mathf.Max(-1, EconomyState.SelectedPlayer) + 1) % n : (int)N(v);
                    EconomyState.SetSelection(g, -1, -1);
                    return true;
                case "person":
                    EconomyState.SetPerson(v == "none" ? -1 : (int)N(v));
                    return true;
                case "regime":
                    Model.Regimes.Regime[] all = Model.Regimes.Get()?.All;
                    Layers.HillRegimeLayer.Pinned = all == null ? -1 : Array.FindIndex(all, r => r.Id == v);
                    return true;
                case "bare":
                    FrontierShots.Bare(root, N(v) > 0);
                    return true;
                case "cleanhud":
                    FrontierShots.SetCleanHud(root, N(v) > 0);
                    return true;
                case "cleanlabels":
                    LabelSystem.SetCleanDemo(N(v) > 0);
                    return true;
                case "glow":
                    LabelSystem.SetCueGlow(v);
                    return true;
                case "fear":
                case "reason":
                    var program = Model.PlayerMindProgram.Active;
                    if (program == null) return true;
                    int at = Mathf.Clamp(Layers.HillMindLayer.Group(LandService.Current), 0, program.Players.Length - 1);
                    var p = program.Players[at];
                    if (key == "fear") p.Fear = Mathf.Clamp01(p.Fear + N(v));
                    else p.Reason = Mathf.Clamp01(p.Reason + N(v));
                    program.Changed();
                    return true;
                case "mouse":
                case "press":
                case "key":
                    root.StartCoroutine(FrontierHands.Do(key, v));
                    return true;
                case "view":
                    root.Focus(v, 1.2f);
                    return true;
                default:
                    return false;
            }
        }

        static IEnumerator Run(GraphRoot root, string[] lines)
        {
            yield return new WaitForSecondsRealtime(1.5f);
            foreach (string line in lines)
            {
                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0 || parts[0].StartsWith("#", StringComparison.Ordinal)) continue;
                string name = parts[0], film = null, view = null;
                float wait = 1.5f, turn = 0, tilt = 0, closer = 1;
                int tour = -1;
                bool cost = true;
                var cues = new List<(float At, string What, string Value)>();
                var words = new List<(string, string)>();
                foreach (string p in parts.Skip(1))
                {
                    int e = p.IndexOf('=');
                    if (e < 0) continue;
                    string key = p.Substring(0, e), v = p.Substring(e + 1);
                    switch (key)
                    {
                        case "view": view = v; break;
                        case "wait": wait = N(v); break;
                        case "turn": turn = N(v); break;
                        case "tilt": tilt = N(v); break;
                        case "closer": closer = N(v); break;
                        case "tour": tour = (int)N(v); break;
                        case "cost": cost = N(v) > 0; break;
                        case "film": film = v; break;
                        case "cue":
                            int colon = v.IndexOf(':'), equals = v.IndexOf('=');
                            cues.Add((N(v.Substring(0, colon)), v.Substring(colon + 1, equals - colon - 1), v.Substring(equals + 1)));
                            break;
                        default: words.Add((key, v)); break;
                    }
                }

                DirectorMode director = Director(root);
                if (tour == 0 && director != null) director.ExitTour();
                if (view != null)
                {
                    // from the overview, as the smoke test's views: no view inherits the state of the one before
                    if (director != null && director.TourRunning) director.ExitTour();
                    root.Focus("overview", 0.3f);
                    yield return new WaitForSecondsRealtime(0.6f);
                    root.Focus(view, 0.3f);
                    yield return new WaitForSecondsRealtime(0.5f);
                }

                if (tour > 0 && director != null)
                {
                    director.PlayFrom(tour - 1);
                    director.PlayPause();
                    yield return new WaitForSecondsRealtime(2.8f);
                    director.CompleteTyping();
                }

                foreach ((string key, string v) in words)
                {
                    if (!Set(root, key, v)) Debug.LogError($"[Why] economy shots: '{name}' has a word nobody knows, '{key}'");
                    if (key == "mouse" || key == "press" || key == "key") yield return new WaitForSecondsRealtime(0.3f);
                }

                yield return new WaitForSecondsRealtime(wait);
                if (turn != 0 || tilt != 0 || closer != 1)
                {
                    CameraPose pose = root.Rig.Pose;
                    pose.Yaw += turn;
                    pose.Pitch += tilt;
                    pose.Distance *= closer;
                    root.Rig.SetPose(pose);
                    yield return new WaitForSecondsRealtime(0.5f);
                }

                if (film != null)
                {
                    string[] f = film.Split(',');
                    float rate = f.Length > 2 ? N(f[2]) : FilmRate;
                    Time.captureDeltaTime = 1 / rate;
                    int count = (int)N(f[0]), every = Mathf.Max(3, Mathf.RoundToInt(N(f[1]) * rate));
                    cues.Sort((a, b) => a.At.CompareTo(b.At));
                    for (int i = 0, next = 0; i < count; i++)
                    {
                        for (; next < cues.Count && cues[next].At <= i * every / rate + 1e-3f; next++)
                        {
                            if (!Set(root, cues[next].What, cues[next].Value)) Debug.LogError($"[Why] economy shots: '{name}' cues a word nobody knows");
                        }

                        yield return SmokeChecks.Shot($"fr-{name}-{i:00}"); // two frames long
                        for (int k = 2; k < every; k++) yield return null;
                    }

                    Time.captureDeltaTime = 0;
                    continue;
                }

                if (cost)
                {
                    // what a frame costs here, over half a second without waiting for the display, and how the heap grows meanwhile
                    int sync = QualitySettings.vSyncCount, target = Application.targetFrameRate;
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                    yield return null;
                    float from = Time.realtimeSinceStartup;
                    long heap = GC.GetTotalMemory(false);
                    int collections = GC.CollectionCount(0), frames = 0;
                    while (Time.realtimeSinceStartup - from < 0.5f)
                    {
                        frames++;
                        yield return null;
                    }

                    Debug.Log($"[Why] economy shots: '{name}' {(Time.realtimeSinceStartup - from) * 1000 / Mathf.Max(1, frames):0.0} ms a frame; heap {(GC.GetTotalMemory(false) - heap) / 1024.0 / Mathf.Max(1, frames):0.00} KB a frame over {frames} frames, {GC.CollectionCount(0) - collections} collections");
                    QualitySettings.vSyncCount = sync;
                    Application.targetFrameRate = target;
                }

                yield return SmokeChecks.Shot("fr-" + name);
                SmokeChecks.Check("fr-" + name, root.CurrentPreset);
            }
        }
    }
}
