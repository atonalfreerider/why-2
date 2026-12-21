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
    /// frontier space. Other packages add settings of their own (<see cref="Setting"/>): a lens, a chosen land, a person.
    /// </summary>
    public sealed class FrontierShots : GraphModule
    {
        public override int Order => 900;

        static readonly Dictionary<string, Action<string>> settings = new Dictionary<string, Action<string>>(StringComparer.Ordinal);

        /// <summary>Adds a setting to the shot list's lines: called with its value whenever a line names it.</summary>
        public static void Setting(string key, Action<string> apply) => settings[key] = apply;

        public override void Init(GraphRoot root)
        {
            string[] args = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(args, "-frshots");
            if (i < 0 || i + 1 >= args.Length || !File.Exists(args[i + 1])) return;
            SmokeChecks.RegisterSequence("frontier-shots", Run(root, File.ReadAllLines(args[i + 1])));
        }

        static float Number(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        static IEnumerator Run(GraphRoot root, string[] lines)
        {
            root.Focus("frontier", 0);
            yield return new WaitForSecondsRealtime(1.6f);
            foreach (string line in lines)
            {
                string[] parts = line.Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 0 || parts[0].StartsWith("#", StringComparison.Ordinal)) continue;
                CameraPose pose = root.Rig.Pose;
                Vector3 at = FrontierRoot.ToFrontier(pose.Target);
                float wait = 0.9f;
                bool ground = false;
                string zone = null;
                foreach (string p in parts)
                {
                    int e = p.IndexOf('=');
                    if (e < 0) continue;
                    string key = p.Substring(0, e), v = p.Substring(e + 1);
                    switch (key)
                    {
                        case "view":
                            root.Focus(v, 0);
                            pose = root.Rig.Pose;
                            at = FrontierRoot.ToFrontier(pose.Target);
                            break;
                        case "x": at.x = Number(v); break;
                        case "y": at.y = Number(v); break;
                        case "z": at.z = Number(v); break;
                        case "city":
                            foreach (FrontierLand.City c in FrontierRoot.Land.Cities)
                            {
                                if (c.name.Replace(" ", "_") != v) continue;
                                at = FrontierRoot.Land.Point(c.tile, FrontierRoot.Land.Scaled(c.tile, c.u, c.v));
                                ground = true;
                            }

                            break;
                        case "zone": zone = v; break;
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
                        case "year": FrontierRoot.WantYear = Number(v); break;
                        case "wait": wait = Number(v); break;
                        default:
                            if (settings.TryGetValue(key, out Action<string> apply)) apply(v);
                            else Debug.LogError($"[Why] frontier shots: '{parts[0]}' has a setting nobody knows, '{key}'");
                            break;
                    }
                }

                if (ground) at.y = FrontierRoot.Land.GroundAt(new Vector2(at.x, at.z));
                pose.Target = FrontierRoot.ToWorld(at);
                root.Rig.SetPose(pose);
                yield return new WaitForSecondsRealtime(wait);
                if (ground)
                {
                    // the ground settles with the camera's distance: stand on it as it is now
                    at.y = FrontierRoot.Land.GroundAt(new Vector2(at.x, at.z));
                    pose.Target = FrontierRoot.ToWorld(at);
                    root.Rig.SetPose(pose);
                    yield return new WaitForSecondsRealtime(0.3f);
                }

                yield return SmokeChecks.Shot("fr-" + parts[0]);
            }
        }
    }
}
