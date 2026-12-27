using System.Collections.Generic;
using UnityEngine;

namespace Why.Personal
{
    /// <summary>
    /// The views of <c>Assets/Scenes/Personal.unity</c> (<see cref="GraphScene.Personal"/>). The first three are the pictures round the one
    /// head (<see cref="LifePicture"/>), which say themselves where the camera stands (<see cref="ILifeView.Pose"/>); the fourth is the
    /// earlier drawing of November 2026 with its own four views:
    /// <list type="number">
    /// <item><b>Overview</b>: Your life on the causality graph — Matter/Life/Civilization foundation, life timeline, 2026–2027 branches, and Fame Cloud above.</item>
    /// <item><b>Timeline</b>: Chronological close-up of life chapters, happiness vs. economic altitude, causal arcs, and calendar telemetry.</item>
    /// <item><b>Mobility &amp; Rivers</b>: Your 2026 economic stratum, fear vs. desire forces, and Jev-scored economic rivers flowing into 2027.</item>
    /// <item><b>Fame Cloud</b>: Your star relative to the 1,074-person global Instagram fame cloud, 1st/2nd-degree bridges, and Jev's fame-vs-happiness curve.</item>
    /// </list>
    /// </summary>
    public static class PersonalPresets
    {
        public static List<ViewPreset> Build() => new List<ViewPreset>
        {
            Make("overview", "Your next five years", "", KeyCode.Alpha1, Vector3.zero, 0f, 8f, 60f),
            Make("narrow", "Where it stays narrow", "", KeyCode.Alpha2, Vector3.zero, 0f, 28f, 60f),
            Make("came", "How you came here", "", KeyCode.Alpha3, Vector3.zero, 0f, 8f, 60f),
            Make("before", "Your Life on the Causality Graph",
                "Matter, life, and human civilization converge into your timeline, economic mobility frontier (2026–2027), and relative fame cloud above.",
                KeyCode.Alpha4, new Vector3(14f, 18f, 0f), 12f, 20f, 108f),
            Make("timeline", "Life Story & Calendar Pulse",
                "Narrated chapters from birth to 2026: gold economic altitude, rose/emerald happiness & autonomy, and calendar activity bars beneath.",
                KeyCode.None, new Vector3(-6f, 12f, 0f), 4f, 14f, 64f),
            Make("mobility", "Economic Mobility & 2026–2027 Rivers",
                "Your rung on the 5-tier US economic strata, fear vs. desire pulls, Jev-ranked economic rivers, and branching 2026–2027 trajectories.",
                KeyCode.None, new Vector3(36f, 14f, 2f), -16f, 18f, 66f),
            Make("fame", "Relative Fame & Social Graph",
                "Your position inside the global Instagram fame cloud (1,074 most-followed accounts), real network bridges, and Jev's fame-vs-happiness curve.",
                KeyCode.None, new Vector3(26f, 46f, 0f), 18f, 14f, 72f),
        };

        /// <summary>Which picture a view of the scene belongs to; the earlier drawing has four of them.</summary>
        public static LifePicture PictureOf(ViewPreset p) =>
            p?.Id == "overview" ? LifePicture.Ways : p?.Id == "narrow" ? LifePicture.Narrow : p?.Id == "came" ? LifePicture.Came : LifePicture.Before;

        public static string IdOf(LifePicture which) =>
            which == LifePicture.Ways ? "overview" : which == LifePicture.Narrow ? "narrow" : which == LifePicture.Came ? "came" : "before";

        public static string ShortTitle(ViewPreset p)
        {
            if (p == null) return "";
            switch (p.Id)
            {
                case "overview": return "Ways ahead";
                case "narrow": return "Narrow places";
                case "came": return "How you came here";
                case "before": return "Earlier drawing";
                case "timeline": return "Timeline";
                case "mobility": return "Mobility & Rivers";
                case "fame": return "Fame Cloud";
                default: return p.Title;
            }
        }

        static ViewPreset Make(string id, string title, string subtitle, KeyCode key, Vector3 target, float yaw, float pitch, float distance) =>
            new ViewPreset
            {
                Id = id,
                Title = title,
                Subtitle = subtitle,
                Key = key,
                Polar = true,
                FixedTarget = target,
                FixedYaw = yaw,
                Pitch = pitch,
                Distance = distance,
                PortraitWidth = 60f,
            };
    }
}
