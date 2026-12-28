using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using Why.Frontier;

namespace Why.Personal
{
    /// <summary>
    /// Pictures of "Your life" from a list, the made-up person's only (<see cref="PersonalProfile.Pictured"/>):
    /// <c>python3 Tools/look/look.py shots LIST --scene personal</c>. A line is a name and words, as in <see cref="FrontierShots"/>:
    /// <c>name view=narrow year=2 wait=2</c>. Here <c>view=ways|narrow|came|before</c>, <c>yaw= pitch= dist=</c> (from where the picture
    /// stands), <c>closer=.5</c>, <c>wait=</c>, <c>after=</c> (seconds of the pictures' own clock), <c>film=pictures,seconds between</c>,
    /// <c>mouse= press= twice= scroll= key= type=</c> (<see cref="FrontierHands"/>), <c>then=</c>, <c>cost=0</c>, <c>bare=1</c> (no words on the
    /// screen), <c>told=bare</c> (a life of which little is told); every other word
    /// belongs to a picture that told it (<see cref="FrontierShots.Setting"/>).
    /// </summary>
    [GraphScenes(GraphScene.Personal)]
    public sealed class LifeShots : GraphModule
    {
        const float FilmRate = 30;

        public override int Order => 900;

        public override void Init(GraphRoot root)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-lifeshots");
            if (i < 0 || i + 1 >= args.Length || !File.Exists(args[i + 1])) return;
            FrontierHands.Wake();
            SmokeChecks.RegisterSequence("life-shots", Run(root, File.ReadAllLines(args[i + 1])));
        }

        static float Number(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        static IEnumerator Run(GraphRoot root, string[] lines)
        {
            yield return new WaitForSecondsRealtime(1);
            foreach (string line in lines)
            {
                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0 || parts[0].StartsWith("#", StringComparison.Ordinal)) continue;
                float wait = 0.9f, then = -1, after = 0;
                string film = null;
                bool cost = true;
                var hands = new List<(string What, string Value)>();
                var camera = new List<(string What, float Value)>();
                foreach (string p in parts)
                {
                    int e = p.IndexOf('=');
                    if (e < 0) continue;
                    string key = p.Substring(0, e), v = p.Substring(e + 1);
                    switch (key)
                    {
                        case "view": LifeDesk.Open((LifePicture)Enum.Parse(typeof(LifePicture), v, true), 0); break;
                        case "yaw":
                        case "pitch":
                        case "dist":
                        case "closer": camera.Add((key, Number(v))); break;
                        case "wait": wait = Number(v); break;
                        case "after": after = Number(v); break;
                        case "then": then = Number(v); break;
                        case "cost": cost = Number(v) > 0; break;
                        case "film": film = v; break;
                        case "bare":
                            foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsInactive.Include))
                            {
                                if (c.isRootCanvas) c.enabled = Number(v) <= 0;
                            }

                            break;
                        case "mouse":
                        case "press":
                        case "twice":
                        case "scroll":
                        case "key":
                        case "type": hands.Add((key, v)); break;
                        default:
                            if (!FrontierShots.Do(key, v)) Debug.LogError($"[Why] life shots: '{parts[0]}' has a word nobody knows, '{key}'");
                            break;
                    }
                }

                if (camera.Count > 0)
                {
                    CameraPose pose = root.Rig.Pose;
                    foreach ((string what, float value) in camera)
                    {
                        if (what == "yaw") pose.Yaw = value;
                        else if (what == "pitch") pose.Pitch = value;
                        else if (what == "dist") pose.Distance = value;
                        else pose.Distance *= value;
                    }

                    root.Rig.SetPose(pose);
                }

                yield return new WaitForSecondsRealtime(wait);
                foreach ((string what, string value) in hands) yield return FrontierHands.Do(what, value);
                if (hands.Count > 0 || then > 0) yield return new WaitForSecondsRealtime(then >= 0 ? then : 1.2f);
                if (after > 0 || film != null) Time.captureDeltaTime = 1 / FilmRate;
                for (float t = 0; t < after; t += Time.captureDeltaTime) yield return null;
                if (film != null)
                {
                    string[] f = film.Split(',');
                    int n = (int)Number(f[0]), every = Mathf.Max(2, Mathf.RoundToInt(Number(f[1]) * FilmRate));
                    for (int i = 0; i < n; i++)
                    {
                        yield return SmokeChecks.Shot($"fr-{parts[0]}-{i:00}"); // two frames long
                        for (int k = 2; k < every; k++) yield return null;
                    }

                    Time.captureDeltaTime = 0;
                    continue;
                }

                Time.captureDeltaTime = 0;
                if (cost)
                {
                    int sync = QualitySettings.vSyncCount, rate = Application.targetFrameRate, frames = 0;
                    QualitySettings.vSyncCount = 0;
                    Application.targetFrameRate = -1;
                    yield return null;
                    float from = Time.realtimeSinceStartup;
                    for (; Time.realtimeSinceStartup - from < 0.5f; frames++) yield return null;
                    Debug.Log($"[Why] frontier shots: '{parts[0]}' {(Time.realtimeSinceStartup - from) * 1000 / Mathf.Max(1, frames):0.0} ms a frame");
                    QualitySettings.vSyncCount = sync;
                    Application.targetFrameRate = rate;
                }

                yield return SmokeChecks.Shot("fr-" + parts[0]);
            }
        }
    }
}
