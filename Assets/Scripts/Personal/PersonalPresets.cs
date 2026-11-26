using System.Collections.Generic;
using UnityEngine;

namespace Why.Personal
{
    /// <summary>
    /// Camera presets for <c>Assets/Scenes/Personal.unity</c> (<see cref="GraphScene.Personal"/>):
    /// <list type="number">
    /// <item><b>Overview</b> (1): Your life on the causality graph — Matter/Life/Civilization foundation, life timeline, 2026–2027 branches, and Fame Cloud above.</item>
    /// <item><b>Timeline</b> (2): Chronological close-up of life chapters, happiness vs. economic altitude, causal arcs, and calendar telemetry.</item>
    /// <item><b>Mobility &amp; Rivers</b> (3): Your 2026 economic stratum, fear vs. desire forces, and Jev-scored economic rivers flowing into 2027.</item>
    /// <item><b>Fame Cloud</b> (4): Your star relative to the 1,074-person global Instagram fame cloud, 1st/2nd-degree bridges, and Jev's fame-vs-happiness curve.</item>
    /// </list>
    /// </summary>
    public static class PersonalPresets
    {
        public static List<ViewPreset> Build() => new List<ViewPreset>
        {
            Make("overview", "Your Life on the Causality Graph",
                "Matter, life, and human civilization converge into your timeline, economic mobility frontier (2026–2027), and relative fame cloud above.",
                KeyCode.Alpha1, new Vector3(14f, 18f, 0f), 12f, 20f, 108f),
            Make("timeline", "Life Story & Calendar Pulse",
                "Narrated chapters from birth to 2026: gold economic altitude, rose/emerald happiness & autonomy, and calendar activity bars beneath.",
                KeyCode.Alpha2, new Vector3(-6f, 12f, 0f), 4f, 14f, 64f),
            Make("mobility", "Economic Mobility & 2026–2027 Rivers",
                "Your rung on the 5-tier US economic strata, fear vs. desire pulls, Jev-ranked economic rivers, and branching 2026–2027 trajectories.",
                KeyCode.Alpha3, new Vector3(36f, 14f, 2f), -16f, 18f, 66f),
            Make("fame", "Relative Fame & Social Graph",
                "Your position inside the global Instagram fame cloud (1,074 most-followed accounts), real network bridges, and Jev's fame-vs-happiness curve.",
                KeyCode.Alpha4, new Vector3(26f, 46f, 0f), 18f, 14f, 72f),
        };

        public static string ShortTitle(ViewPreset p)
        {
            if (p == null) return "";
            switch (p.Id)
            {
                case "overview": return "Your Life";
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
